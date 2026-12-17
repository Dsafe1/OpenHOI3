# The Wiki

**Ours**: an encyclopedia of the playthrough, in the game - a main page, a list of every country, and a page for every
war, campaign, battle, commander, politician, unit, ship, province, encirclement and country, written from the
playthrough record (`playthrough.md`) as an encyclopedia's articles are: an infobox, a lead, sections that tell the
story, and a chapter of statistics at the end for the reader who wants the figures. Proposed by this fork on 2026-12-02
for an in-game encyclopedia, named the Wiki (first OpenHOI3Pedia): prose first, an encyclopedia's look at a glance, the figures in a
chapter of their own. English only, by this fork's choice. A page is read in the game, and may be saved from it as a web
page or a picture to share (section 5, *Saving a page*) - at first it was to be read in the game only, with no export,
also this fork's choice; that changed on 2026-12-02 at the user's word ("print a wiki page (share png/pdf)"). The decisions that
depart from the project's rules are proposed, each its own entry in `docs/compatibility.md` (40 to 44), for the project
to keep or drop one by one.

`lib/OpenHOI3.Interface/Wiki/` - what each page says, tested (`tests/.../Interface/WikiTests.cs`): `CWiki` the entry
(a page by its address, search), `CWikiRecord` the record as the pages read it (battles, campaigns, victors, losses by
cause, roads, the events fired and their answers), `CWikiWords` the words, the pages `CWikiMainPage`, `CWikiWarPage`, `CWikiCampaignPage`,
`CWikiBattlesPage`, `CWikiBattlePage`, `CWikiLeaderPage`, `CWikiMinisterPage`, `CWikiUnitPage`, `CWikiShipPage`,
`CWikiProvincePage`, `CWikiPocketPage`, `CWikiCountryPage`, `CWikiCountriesPage`, `CWikiCategoryPage`, `CWikiListPage`,
`CWikiYearPage`, `CWikiEventPage`, `CWikiDisambiguationPage`, the categories' and lists' registry `CWikiCategories`, the lines under a
title `CWikiHatnotes` (tested in `WikiMachineryTests.cs`), and the page's model
(`CWikiPage`, `CWikiSection`, `CWikiBlock`, `CWikiTable`, `CWikiChart`, `CWikiInfoRow`, `CWikiRun`,
`CWikiAddress`, `CWikiCampaign`, `CWikiLosses`, `EWikiKind`); in `Wiki/Maps/` a map's scene and its layers (section
5a). `src/Screens/CWikiWindow.cs` - the window, its parts by subject in the partial files `CWikiWindow*.cs` beside it.
`OpenHOI3.SaveCheck wiki` - any page of a save as plain text (`savecheck.md`). `CWikiHtml` writes a page as a web page
to share, which the menu's *Share* saves (`src/Screens/CWikiExport.cs`, section 5).

## 1. Where it is

- In an **enhanced game** - one that keeps the record - by its folders or by the save it was loaded from
  (`compatibility.md`, entry 43); for a country played and in a game watched with nobody played.
- **Behind the lobby's rule to collect statistics** (from 4 December 2026; `playthrough.md`, section 1): with the rule
  off the game keeps no record and **has no Wiki, by any way in** - `CWiki.Available` is false, so `CSession.MakeWiki`
  makes no window: no top-bar button (the engine adds none, and a mod's declared `topbarbutton_openhoiwiki` is put away,
  `CTopBar.HideWikiButton`, as a row of ours with nothing to do is - not greyed), no Alt and a click (it is the click it
  was, as in a faithful game), no key, no `--screen=wiki`, no page a mod's Lua asks for, and no video (`video.md`). The
  player's notes stay in the save untouched (section 8), to come back once the rule is on again. The rule is the host's,
  in the lobby alone; a save's record is dropped at Play as it is turned off, and begun at the load as it is turned on.
- A **button in the screen's top right corner**, a serif W - a mod's `topbarbutton_openhoiwiki` where its interface
  declares one (in `topbar`, or in its own window `openhoi_topbar`, `topbar.md`, section 15), else one the engine adds (entry 41) - shows and hides it, on the main page or the page last read.
  **The engine's own** (6 December 2026; `CTopBar.DressWikiButton`, `CWikiButtonFace`) stands 10 from the right and 8
  from the top, in the look and size of the game's alert icons - the small square buttons under the top bar
  (`alerts.md`): a frame of `GFX_alerticons` with its picture taken away, and a serif W (EB Garamond, already shipped)
  in the colour of the alerts' pictures. The face is made of the strip's frames that tell - green over red in their
  middle half, the alerts that inform, not the red warnings; all of them where none is green - each pixel the second
  darkest of theirs where there are four or more, else the darkest: the bevel and the ground are the same in each, a
  picture is lighter than the ground and stands elsewhere in each. On the base game's strip that is frames 1, 4, 6, 7,
  12, 15 and 17 (counted from 0), and the face a clean green square. The W's colour is the lightest quarter of those
  frames' pictures' pixels (lighter than 1.3 times their middle's median), averaged - about (190, 233, 158) on the
  base game's strip - and its size 0.62 of the height. The button is one frame's size in the strip's pixels, as an
  icon's is (36 by 32 on the base game's; a strip supplied at another resolution gives its own). Hover and press draw
  the frame through the sprite's effect (`buttonstate.fx`: a tenth added under the mouse, a tenth taken held down), the
  W lightened and darkened by the same tenth. Where the strip cannot be read the button is the old olive square, 44 by
  44, with an amber edge. BlackICE's `alerts.gfx` names the base game's strip. Until then the engine's button was that
  square at all times. The face is made once a session, each pixel's frames ordered by an insertion sort in buffers
  made once (by lightness, the earlier frame first among equals), and `CTopBar` lets go of the decoded strip and the
  face's image. The
  button's tooltip, the engine's own or a mod's declared one alike, tells of the Alt and a click below
  (`WIKI_TOPBAR_TOOLTIP`): "The Wiki: the chronicle of this playthrough. Alt+click a unit, a province, a battle, a
  commander, a flag or a message to open its page." The window is hidden as well by its title bar's cross and by closing
  its last tab, and stepped aside by *Show on map* (section 5).
- **The end-of-game screen** (`endgame.md`, section 3a): a mod's window `openhoi_endscreen_wiki`, declared in its
  `interface/openhoi/` and put into `back_end`, whose button `wiki` opens the window over the screen on the main page;
  its cross closes it back to the screen, the game stopped behind. Nothing declared, nothing added - the engine has no
  button of its own there - and a game with no Wiki puts the declared one in neither. Its tooltip is
  `WIKI_ENDSCREEN_TOOLTIP`. The way in when the player's country is gone, when the chronicle is most wanted.
- **No key.** F9 showed and hid it until 2026-12-03, and Shift+F9 opened the page of what was selected on the map; both
  were taken away, proposed here as nobody needs them, the button and the Alt and a click doing their work (entry 42, struck through).
- **Alt and a left click** on something in the game opens its page, and does nothing else - nothing is selected,
  ordered or pressed, and the map is given nothing (entry 44). One way in, `CSession.OpenWiki`; the address is made from
  what the element clicked holds (`CWikiTargets`), as the click is taken - never while hours run, as every click is held
  until they are collected - and the page by the window when idle.
  - **The map** (`CMapView.WikiClicked`): the battle whose marker is under the pointer, else the unit whose counter is on
    top there - the stack is not stepped - else the province, a sea zone's too.
  - **The screens** mark an element with its page (`CWikiClicks.Mark`); the element under the pointer and each above it
    are asked in turn, the first with a page now answering, so a mark on a row covers what is in it: the unit panel's
    header (the unit; its leader's portrait and button the leader), its parent and child rows, its battle row and a
    fleet's ship rows (the ship); the province view (the province; its owner's and controller's flags the country); the
    top bar's flag; the diplomacy screen's country rows, its chosen country's flag and that country's most feared's;
    the outliner's unit, battle and objective rows; the message log's rows; the combat window (the battle; its leaders'
    portraits and names, its unit and ship rows); the leader window's rows; the order of battle browser's rows (the unit;
    the portrait its leader).
  - **A battle** is opened by the number the record gave it (`CPlaythrough.EngagementOf`), which it has from the end of
    the hour it was first seen in; before that, or in a game whose record is off, its province's page.
  - **A message** opens the battle it tells - its number kept as it was made, or, for one begun, asked of the battle
    while it is still fought (`CMessage.Battle`, `CMessage.Combat`) - else its unit, else its province, else its first
    country. The begun message of a battle that was over before its first hour ended opens the province.
  - **Where Alt was not free, it is not taken.** On the map, while a unit or a building is being placed, the click
    places as it did, and an Alt drag is a drag box (`selection.md`, section 9). An element neither marked nor inside
    one that is - the unit panel's rows of orders and of brigades on land, an event's option - takes the click as
    before; the tooltips' Alt (the wheel over a long one, an event's or a decision's lists whole, `tooltips.md` and
    `scripttext.md`) asks no click. The Wiki's own window keeps its clicks and its Alt with an arrow.
  - **A faithful game takes nothing**: there an Alt and a click is the click it was.
  - **A release is taken only for the press just before it.** Every press clears the mark an Alt and a click left
    (`CSession.WikiClick`), before Alt and the element are asked: where the window opened under the pointer and took the
    release as its own, the mark was left set and swallowed the next plain click's release - a top bar button pressed
    and never let go, the map keeping its press and drawing a selection box (found in review, 2026-12-02). Checked on
    the diplomacy screen of the 1938 save: an Alt and a click on Albania's row held 0.3 s, the Wiki closed, then a plain
    click on the top bar's Production opens production; before the change it stayed on diplomacy; the control, the plain
    click alone, opens it. The run fed the library the scripted pointer, which `--click=` does not (section 5).

## 2. Battles, as an encyclopedia counts them

- **A battle** is the game's engagements of one kind at one place, each begun within a week of the last ending - within
  a month at a city (victory points, or urban ground), whose battles have lulls, for a battle's first ninety days; after
  that a week again, so a front standing still at a city is not one battle of years. A land battle ends where its
  province changed hands between two engagements, the hour of either included: the next fight there is a new battle.
- **One still being fought** has no rows of its end yet - the record writes an engagement's countries, war and leaders
  as it ends - so until then the Wiki takes them from the game (`CPlaythrough.OpenBattles`): its sides, its war, its
  leaders, and what its units have lost so far. It is told in the present ("is being fought ... since"), its result
  "Ongoing"; it counts among its war's battles; the main page's featured battle, news and longest battle are of those
  over.
- **One in its lull is still being fought** (`CWikiRecord.BattleOver`, 4 December 2026): with every engagement ended,
  a battle is over only once no engagement begun now could still join it - its lull past since the last ended (a week;
  a month at a city in its first ninety days), or, on land, its province changed hands since. Until then its result,
  grade, end and news wait, as an engagement there next week would make it the same battle. Before, a battle was over
  the hour its last engagement ended: the vanilla game's Siege of Punakha read "ended in a Bhutanese victory, 13–29
  April 1941" on 1 May, and went on 21 days later. The hour it became over (`CWikiRecord.BattleOverAt`) hangs on the
  record's rows alone, not on the hour it is read at, and is kept with the record, so a battle whose lull passes in
  hours that write no row is over all the same (until 4 December 2026 a cache kept "not over" until the next row).
- **The paper tells a battle in the issue of the week it became over**, not the week its fighting ended, its words
  still giving the day it ended, and "From the fronts" counts the same battles, each by the sides as it ended. An issue of a week gone by so never gains or loses a battle as the game goes on. For a few
  hours on 4 December 2026 a battle was dated by its last engagement and told only once over, so the current issue
  never carried one and a back issue gained it up to a month later: BlackICE's British paper of 26 December 1944 lost
  "Caen Holds" until Caen's lull ran out in January.
- **Its sides are two camps**: those who attacked first, and those they attacked - whichever side the game puts each in
  an engagement, a counter-attack being the defenders attacking.
- **Its length** in days is counted as its dates are given (`CWikiRecord.BattleDays`, by `CWikiRecord.Days`, which an
  encirclement's days and a siege's share): from the day its first
  engagement began to the day its last ended, both counted - "1–9 September" is nine days, a battle within one day one
  - wherever a page says it: the battle's own ("The battle ended on 9 September 1939, after nine days."), its list's
  days, the longest battles' list and the main page's longest battle. One not yet over, still fought or in its lull,
  counts to today, as its dates "18 Nov 1941 – present" do (until 4 December 2026 to its last engagement's end: the
  vanilla game's Bombing of Admiralty Islands read "18 Nov 1941 – present" beside 43 days on 1 January 1942, not 45). Until 2026-12-02 the main page took whole days
  of hours, rounded down, and the rest hours rounded up: the vanilla game to 1940's Second air attack on Mallorca lasted
  30 days on the main page and 31 on its own.
- **Its victor**: on land, the attackers if a country of theirs took the province during it or two days after; while it
  is still being fought, nobody else; once over, on land and elsewhere, the camp that won more of the engagements
  decided; even, the victor of the one that ended last; none decided, none.
- **Its losses**, by what lost them, whatever the battle: men for an army's units (a strength point is a hundred men,
  the game's own rule) - men lost to an air attack too; ships for fleets (`ship_sunk.battle`), with the damage in
  strength where none sank; air strength for wings. An engagement still being fought counts what its units have lost so
  far, the record's open count. A unit refitted and sent in again counts what it lost each time, so a long battle may
  cost a side more men than it ever had there at once; a land battle's note says so (2026-12-04, when BlackICE's game to
  1945 gave single battles of half a million: `playthrough.md`, section 8, *A battle's men lost against the units'
  strength* - nothing counted twice, the Battle of Cattenom 66 stints of 57 units).
- **Its commanders**: the game names a side's highest-ranked leader, a general under an air attack too; a page counts a
  leader only in a battle of his service - a general on land, an admiral at sea, an airman in the air.
  **A battle's commanders are the leaders most involved in it** (`CWikiBattleCommanders`, 7 December 2026): each camp's
  leaders ranked by the stints their units fought over all its engagements - a unit of his in an engagement, once, by
  the `battle_unit` row its leaving or the engagement's end wrote with its leader - in a battle of his service. The
  measure is meant as men involved, but the record keeps no unit's men as it entered or fought (`battle_unit` holds what
  it dealt, took and lost; `battle_day` a side's whole; `unit_month` a unit's at the month's turn alone), so the stints
  are what it gives exactly; nothing of them is shown. Of equals, the one the game named the side's leader in more of
  the engagements (its highest-ranked as each ended, so the rank as it stood then), then the one whose units fought
  first, then the lower id. An engagement still being fought has no rows for the units still in it: there the leader
  the game names a side's now counts one stint, where none of his units has one. "–" only where no unit of the camp had
  a leader in any engagement. Until then a camp's were the side's leaders as the game named them, the most engagements
  first: as the game names the highest-ranked of the units still in an engagement as it ends, a side all of whose units
  had fallen back before had none, and BlackICE's 1952 save's Fifth Defence of Gioia Tauro (`wiki://battle/144924`),
  945 engagements at none of whose ends the game named an Axis leader, read "–" for the Axis though 1,212 of its 1,478
  rows were of a unit with a leader - now Fehn G., Krause and Reischle; the USA's Baer, Joseph Augustus, then Barker and Hickey,
  each of whose divisions fought all 945 too. Over the whole save, 19,234 camps of 53,966 battles that read "–" now name
  a commander and 4,029 name another first; on the base game's 1942 save, 1,693 and 134 of 4,091.
- **Its name** (`CWikiBattleTitles`, 7 December 2026) is its kind and place - "Battle of X" (`BATTLE_OF`), "Air battle
  over X", "Bombing of X" (`BOMBING_OF`), "Air attack on X", "Air attack on shipping in X" - a sea zone with "the"
  ("Battle of the Northern Tyrrhenian Sea", "Air battle over the Gulf of Venice"), but not one whose name begins "The "
  or "Cape " ("Battle of The Narrows", "Battle of Cape Finisterre") - and where the record says more, its **form**
  (`EWikiBattleForm`), the first of these that holds, each a fact of the record, as Wikipedia titles a battle by a
  descriptive word for what happened (WP:NDESC; MOS:MIL, *Events*: "a descriptive geographic term such as "battle of
  X" or "siege of Y""), never by an evocative one:
  - **Liberation of X**: the province passed during the battle or two days after to a country with a core there, from
    one without, and has victory points;
  - **Fall of X**: the attackers took it, and it is a capital - the first declared in play, or, where the record kept
    capitals (`capital_moved`, from 4 December 2026), some country's as the battle began or as it ended
    (`CWikiCapitals.WasCapital`); where the record did not keep them then, one as it ended as far as the record knows, or
    one of the game's now - or holds 10 victory points or more;
  - **Siege of X**: a city assaulted over 14 days or more in three engagements or more, the first camp attacking in
    three of four - its days as its dates give them, as every page counts a battle's ("1–14 March" is 14). Until
    2026-12-02 they were whole days of hours, rounded down, so a battle a page said lasted 14 or 15 days could miss the
    mark: the vanilla game to 1940's Battle of Addis Ababa, 29 March – 12 April 1936, is now its Siege, and the
    vanilla game to 1942 gains the Siege of Sélestat too; BlackICE's game to 1945 has 37 sieges, not 36;
  - **Defence of X**: five engagements or more, the defenders winning four in five of those decided;
  - **Landing at X** (`WIKI_LANDING_AT`): a fleet put a land unit of a country that fought in the battle ashore on
    enemy ground at its province (`unit_carried`, `landing` 1, the carrier a fleet) from a day before its start to the
    end of its third day. Of **either camp**: a force landed on ground its enemy holds but has left empty is attacked
    there, and the game makes it the defender - all four of the base game's 1942 save's landings are so (Salimau,
    Rethymno, Irakleio, Aparri). A record from before `unit_carried` (3 December 2026) has no landings;
  - **Capture of X** (`WIKI_CAPTURE_OF`): the attackers took it, and it is a town - victory points, or urban ground;
  - **Action off X** (`WIKI_ACTION_OFF`, the sea with "the"): a fight at sea of one engagement within a day (its dates
    one day), no capital ship (`capital = yes` in its unit file) sunk in it, and at most **eight ships** in the fleets on
    its `battle_unit` rows as it began, both sides together (`CWikiBattleTitles.ActionShipsMost`) - those ships of the
    fleets' brigades in them at its start (`UnitOfBrigadeAt`), not sunk before. Wikipedia's actions are of a few ships
    (*Action off Lofoten*, four; *Action off Bastia*), its battles of squadrons and fleets (*Battle of the Barents Sea*,
    16; *Battle of Cape Spartivento*, some 30), and a capital ship sunk makes a battle of four (*Battle of the Denmark
    Strait*). Of the one-engagement fights within a day, the base game's 1942 save has 245, 75 of eight ships or fewer
    with no capital ship sunk - most of its fleets carry three capital ships or more, cruisers counted, so a capital ship
    present would bar nearly all; BlackICE's 1952 save 888 and 422.

  The thresholds are judgements on the game's pace - its engagements last days, not weeks; history's never fired.
  **No evocative name** - "Rout at", "Disaster of", "Miracle of", "Black ..." - is a title or an "also known as":
  Wikipedia keeps those as redirects to a descriptive title where sources use them, and the Wiki has no sources
  (research of 7 December 2026: such rules fired thousands of times, or took one side's view). No "Action at X" for a
  land skirmish either: it would retitle 11-29% of land battles, 40% of them with no man lost.

  **A battle's form is judged as it stood** (`CWikiBattleTitles.Form`): while it is fought, as the record stands, an
  engagement still fought ending at the hour and its winner not known; once over (`BattleOverAt`), as it stood that
  hour, for good. An Action is known only then, as an engagement could still join it in its lull. So a page of a past
  day (section 9) gives the title as it stood that day - the record cut there makes it so - and a Fall no longer turns on
  today's capitals (until 7 December 2026 it did, today's capital and today's cores, so a title could change years
  later). Cores are still the game's now: the record keeps none of the past, so a Liberation can change with a core.

  **Battles of one name at one place are told apart as MOS:MIL tells them**: "Multiple battles at the same place in the
  same year should be called "First", "Second", and so forth" (*First Battle of Zurich*, *Second Battle of Zurich*);
  else "the year may be added in parentheses"; "alternatively, the month ... (as in invasion of Tulagi (May 1942))".
  Among the battles of a place whose forms give the same name, in the order they began:
  - one alone: its name, "Battle of Pinerolo";
  - a Battle, a Siege or a Defence (or an air battle, a bombing, an air attack): its year where it is the only one of
    its year, "Battle of Makale (1939)"; several in a year numbered within it, "First Battle of Makale (1940)" - the year
    left out where every one of the name is of one year, "First Battle of Dolo"; a year of more than nine
    (`CWikiBattleTitles.MostNumbered`) told by month and numbered within that, "Third Bombing of Valladolid (December
    1938)"; a month of more than nine by day;
  - a Fall, a Liberation, a Landing, a Capture or an Action, which no encyclopedia numbers: its year where it is the
    only one of its year, else its month, else its day - "Fall of Amsterdam (March 1940)", "Fall of Amsterdam (8 October
    1944)" - and only several on one day numbered. Until 7 December 2026 these were numbered too: the base game's 1942
    save's "First Fall of Amsterdam".

  Every part is a key: `WIKI_TITLE_YEAR` "$NAME$ ($YEAR$)", `WIKI_TITLE_MONTH` "$NAME$ ($MONTH$ $YEAR$)",
  `WIKI_TITLE_DATE` "$NAME$ ($DATE$)", `WIKI_NUMBERED_BATTLE` "$ORDINAL$ $NAME$", and the title's first letter raised
  once the whole is made, so "Second air battle over X" and a translation's "Air battle over X, the Second" alike - until
  7 December 2026 a numbered air battle read "126th air battle over Gulf of Venice", lower case, and without "the".
  Until then battles were numbered through the game: BlackICE's 1952 save had 16,844 titles of the tenth or later, the
  highest the 126th; now none past the Ninth.

  **A name may change after the fact**, as an encyclopedia renames: a battle is "Battle of X" until a second one at X
  gives it its year, the First of its year once another of its year comes, and a "Battle of X" while fought may end a
  Capture. **Every title a battle had is a former name of it** (`CWikiRecord.BattleFormerNames`): its titles worked out
  at each hour one of its place's battles began or changed form, but one another battle of the place has now - a
  redirect reaches it with "(Redirected from Battle of Kharkov)", and search finds it (section 3). Its address does not
  change, nor the notes kept under it. Worked out once a reading of the record, each battle's forms judged at the hours
  the record could change them - an engagement's start and end, its ground changing hands, a landing, its fourteenth
  day, the hour it became over: BlackICE's 1952 save's 53,966 battles in 0.58-1.1 s, where without forms and former names
  0.35-0.48 s (Debug builds, `wiki ... titles`). Rivers have no names anywhere in the install, so there is no "Battle of
  the X river".
- **A war's campaigns** (since 7 December 2026, `CWikiCampaignGrouping`, `CWikiCampaignName`): as an encyclopedia's
  campaign is, "a series of battles forming a distinct part of a larger conflict, within one delimited area", usually
  months and at most about a year. A war's land battles are taken in the order they began - by their first engagement's
  start, then their number - and each joins the campaign of the **nearest** battle that is:
  - of the same **land**: the country that owned its province as the war began (`province_owner`'s first change at or
    after the war's first `war_side` row, its "from"; the owner now where none) and the province's continent
    (`map/continent.txt`) - "FRA/europe" and "FRA/africa" are two lands;
  - **within 600 km** by the game's own measure (`CMapDistance`: four kilometres a pixel between the provinces' centres,
    the short way round the map, rounded down);
  - **fought in the last 60 days**: the furthest end of its engagements begun by then, no later than then;
  - of a campaign **still open**: opened no more than 365 days before, and its land's country not surrendered in the war
    (`surrender`) since it opened.

  Of two as near (whole kilometres), the lower campaign id. A battle near none joins a campaign of its land **opened in
  the last 14 days** within 1,200 km of one of its battles - the first opened, then the lower id - so that an invasion
  opened on several fronts at once is one campaign (Poland 1939, Yugoslavia 1941). Else it opens a campaign of its own,
  whose **id is its number**. The battles are kept in squares of the map 151 pixels a side by land, so that each is set
  only against those of its square and the eight about it, and a root is taken only of a nearer one. **A civil war** -
  both leaders' capitals holding the same of the two leaders' cores (`CWikiCampaignGrouping.SharedCores`; the leaders
  are the first country told joining each side) - has one land of the land either leader owned that holds one of those
  cores, "SPA+SPR"; an invader's claim on its victim's capital, the victim's own core there and none of its on the
  invader's, makes none (BlackICE's Baltic wars of 1940). The cores are the game's as they stand, the record keeping
  none of the past: the base game's Spain is one land on its 1942 save, its Republic's cores gone and Madrid and Burgos
  both the Nationalists' cores alone; while its war is fought, each capital its own side's core alone in the history
  files, it would be two (not checked on a save of 1938), so ids of then may become battles of one campaign after.
  On BlackICE's 1952 save both Spanish capitals, Madrid and Valencia, hold both sides' cores. Every other test is of what was so as the battle began, so **a campaign
  only grows and closes**: the record cut at any hour gives every battle begun by then the campaign the whole record
  gives it (`WikiCampaignGroupingTests`), and a campaign's id never changes meaning. Nothing merges two campaigns after
  the fact: two fronts that meet stay two until one closes.

  **Listed**: a campaign of ten battles or a quarter of its war's land battles; a big war's sideshows are counted and
  not listed, and a small war's fighting is a campaign too. One still being fought is dated from its start, "1 January
  1936 –", and told in the present. **Named** after the fact, as a battle is: "Invasion of X" where X's own land on its
  own continent was fought on and X surrendered in the war from the campaign's opening to 30 days after its last battle
  ended ("Invasion of Poland", "Invasion of the Netherlands"; never for a civil war's land); else after whose land it was
  - the country with most cores among its battles' provinces, a battle a vote, the first by tag of two as many - "Polish
  campaign", where that country's capital is on the land's continent; on another continent, after the smallest region
  of `map/region.txt` (of five provinces or more, the first in the file of two as small, none named as the continent)
  holding three in five of its battles, named as the region map mode names it, "Federated Malaya campaign", else "British
  campaign in Asia" (`WIKI_CAMPAIGN_INVASION`, `WIKI_CAMPAIGN`, `WIKI_CAMPAIGN_REGION`, `WIKI_CAMPAIGN_IN`). **Two of
  one name** are told apart by their years, "French campaign (1944–1945)"; two still alike by the region of the province
  fought over most (else its state, else its name), "Japanese campaign (1938–1939, Rehe)"; then that province too,
  "Soviet campaign (1943–1944, Western Russia, Yelnya)" (`WIKI_CAMPAIGN_APART` "$NAME$ ($WHAT$)"); then (9 December
  2026) by the day each opened, as two at sea are, so that no two of a war share a title: the base game's 1942 save
  (`package/review`) had two "Polish campaign (1941, Western Poland, Plock)" in war 5, now "(…, Plock, 26 Jun 1941)"
  (6876) and "(…, Plock, 3 Nov 1941)" (7520); SaveCheck's `wiki campaigns` "== titles: 0 shared within a war" on it and
  on BlackICE's 1952 save. A name may change as later campaigns arrive or a surrender comes, as a
  battle's does. **Its sides** are the war's: each side led by its country in most of the campaign's battles, each
  country on the side it was on as the battle began, the first by tag of two as many (worked out when its page or map
  first asks). Until 7 December 2026 a campaign was the land battles of one pair of leading enemies - the first country
  of each camp - split only where sixty days passed without a battle between them, so nothing about place split one:
  BlackICE's 1952 "Italian campaign (Gioia Tauro)" (`wiki://campaign/37248`) ran from 1942 to 1949 over 1,781 km, Brittany
  and the Netherlands with Italy; the Soviet front was one campaign of 7,708 battles over nine years.
- **Campaigns at sea** (since 7 December 2026, `CWikiSeaCampaignGrouping`, `CWikiSeaCampaignName`): a war's **battles at
  sea** - naval battles and air attacks on shipping (kinds 1 and 5), fought in a sea zone - are placed after its land
  battles are grouped, which they only read, so **no campaign on land changes**: not its id, its battles on land, its
  listing (still by its land battles) nor any figure of it (`WikiSeaCampaignTests`; SaveCheck's `wiki campaigns` listing
  of both saves the same, line for line, before and after). Taken in the order they began, each first **joins a campaign
  on land** - listed or not - that, as it began:
  - had a battle in a province its sea zone touches (`CProvince.Neighbours`) fought in the last 60 days;
  - was still open, as on land: opened no more than 365 days before, its land's country not surrendered since;
  - had begun **ten battles on land** by then - so it is a listed campaign, and a sideshow swallows no sea fight;
  - was **amphibious** by then: its first battle on an island - a piece of land, provinces touching on land, of fewer
    than 40 provinces (`CWikiSeaCampaignGrouping.LandPieces`, once a record) - or a **landing** (`unit_carried`, landing
    1) come ashore on **its own land** (the province's land key as the grouping on land keys it, owner as the war began
    and continent) from 30 days before it opened to a year after, within 600 km of a battle of it begun by the later of
    the landing and its opening, from that hour.

  Of several, the one whose battle is nearest (whole kilometres), then the lower id. Such a battle is the campaign's
  (`CWikiCampaign.SeaBattles`), kept apart from its battles on land, and in no campaign at sea. This is the
  encyclopedia's Guadalcanal and Crete - the sea fights of an island's or a landing's campaign, in its waters and its
  dates - and not its Baltic or Black Sea, the Eastern Front's sea campaigns of their own: beside a front with no landing
  on its land, nothing joins. **The rest chain into campaigns at sea** as battles on land do, with no land key: each
  joins the campaign at sea of the nearest battle at sea **within 800 km** (sea zones are larger than provinces), fought
  in the last 60 days, of a campaign opened no more than **a year** before; else it opens one, whose id is its number -
  a naval battle's, which no campaign on land has. **Listed**: ten battles, or a quarter of the war's battles at sea that
  joined none on land and **three at least** - a small war's one battle is no campaign. **Convoy raids** (`convoy_raid`)
  are **counted, never grouped**: each in the listed campaign at sea of the nearest battle within 800 km begun by its
  hour and fought in the 60 days before it, the lower id of two as near, and in none where there is none; a raid opens no
  campaign and keeps none open (raids follow trade routes, not fronts: BlackICE's Soviet raiders struck Finnish convoys
  off Libya). The raids left over are told in the war's "War on the convoys" as before. As on land, every test is of what
  was so as the battle began: the record cut at any hour gives each battle at sea begun by then the place the whole
  record gives it (`WikiSeaCampaignTests`). A battle whose engagements are of two wars is placed in each war's grouping
  by its engagements of that war, as on land, and is its first engagement's war's.

  **A campaign's id** (9 December 2026, `CWikiRecord.CampaignId`): the number of the battle that opened it - where that
  battle's first engagement is of its war, every campaign's id until then, so no address that opened its campaign
  changes - else the number of its **first engagement of its war** in that battle, which no battle has as its number
  and no other campaign takes. A battle of two wars can open a campaign in each, and its number opens the first
  engagement's war's (`CWikiRecord.Campaign` looks an id up in the war of the engagement of that number); until then
  the other war's campaign took the same number, was listed in its war's table, box and categories, and its address
  opened the other war's page. On BlackICE's 1952 save five of 69 campaigns at sea: war 5's 77983 is now 78815, war
  12's 25074, 41751, 67830 and 88684 are 25217, 42065, 67963 and 89586; the old numbers open, as any battle's number
  does, the campaign of the first engagement's war that holds that battle, else that war's page (section 3) - what they
  opened before. SaveCheck's `wiki campaigns`
  writes "== addresses: 201 of 201 listed campaigns open their own page" on it, and "49 of 49" on the base game's
  1942 save, whose ids are all as they were (`WikiSeaCampaignTests`: war 4's fight in the Far Sea, an engagement of war
  3's battle there, opens a campaign of war 4 by its own number).

  **Named** after the fact, the first that holds: after the **sea region** of `map/region.txt` holding three in five of
  its battles - its name localised (not the map mode's "<province> Region"), of sea zones alone, three at least, none two
  more than **5,000 km** apart, which leaves out an ocean's trade region and BlackICE's region of every coastal zone - the
  smallest, then the first in the file: "Mediterranean Sea campaign" (`WIKI_CAMPAIGN_SEA`, its `Sea` the region's name);
  else after the **coast**, by the country whose land it was **as the war began** - each battle a vote for each country
  whose land borders its zone, or lies within 300 km of a zone with no coast - one with three in five, or two with three
  in five together and a fifth each, in the order of their names: "Naval campaign off Norway", "Naval campaign off France
  and the United Kingdom" (`WIKI_CAMPAIGN_SEA_OFF`, `WIKI_CAMPAIGN_SEA_TWO_COASTS`); land on another continent than its
  country's capital, as a campaign on land is, by the smallest region of five provinces or more holding three in five of
  those coasts, else "British Asia" (`WIKI_CAMPAIGN_SEA_COAST_IN` "$ADJ$ $CONTINENT$"); else after the **zone** fought
  over most, "Naval campaign in the Devils Hole" (`WIKI_CAMPAIGN_SEA_IN`, the zone with "the" as a battle's name has
  it). Never "Battle of the X", the encyclopedia's word for a whole war at sea. **Two of one name** are told apart by
  their years, then by the zone fought over most - two concurrent "Mediterranean Sea campaign (1941–1942, Gulf of Tunis)"
  and "(1941–1942, Coast of Cape Matapan)" - then by the day each opened. A mod names its seas by adding regions to its
  own `region.txt`, which the original reads too. **Its sides** are led as a campaign on land's. A campaign at sea has
  no land, continent or invasion: its `Engagements` are its battles' at sea, and every reader of men, ground, areas and
  encirclements reads campaigns on land alone (`CWikiRecord.Campaigns`; those at sea are `CampaignsAtSea`, both
  `AllCampaigns`; the stories' "a division in every campaign" counts those on land).
- **Men in the field**: a campaign's, each side's land units - every unit not air or navy (`r.UnitKind`) - standing in
  the provinces of all its land battles and the land beside them at each month's turn (`CWikiCampaignMap.Area`,
  `Fielded`), as its maps count, from a month and a day before its opening to as long after its end (today while it is
  fought); a war's, every division of each side's countries, wherever it stood. Until 5 December 2026 a campaign counted
  every land unit whose *theatre* was a theatre of any of its battles - nearly whole armies: the BlackICE 1952 save's
  "Italian campaign (Gioia Tauro)" (`wiki://campaign/37248`) read 9,067,697 against 10,033,260 men at its start, and its
  chart ended with the USA's side at 16.7M. Both count a country while it was at war
  (`CWikiRecord.InWarAt`), in each **span** it was in it (`CWikiRecord.WarSpans`: a country that left and joined again
  has two, and nothing between): from the first of the month it joined in to the day it left - the month's row is a
  look on its first day, so the row of the month it joined in counts even where it joined on the 30th. Until
  2026-12-02 a country that left and joined again was counted from its first joining on, the gap between too; and a campaign counted every country of the war's in its theatres whenever it joined or
  left: the vanilla game to 1940's Ethiopian campaign counted Ethiopia's 172,537 men of 1 May 1936, when it had been
  made Italy's puppet and left the war on 20 April. A country's men under arms are its divisions alone.
- **Losses by cause** (`losses`): strength lost a month at a time by what took it - in battle, to air attack, to
  attrition, in transports, to rotation home, when shattered - each row counted to the month it closes, and counted
  between two hours where any of that month falls between them: a war begun on 15 September counts September's row, not
  August's (until 2026-12-02 a month was counted where it closed up to 31 days before the first hour, and not where it
  closed after the last).
- **A unit's road** (`unit_moved`): where it was made, then each province it moved to; its length the steps' distances
  between province centres in the game's kilometres, four to a pixel, as the original measures how far apart two
  provinces are (`CMapDistance`: a province's "km from" in its tooltip, an air unit's range) and as a unit's speed in
  kilometres an hour covers them - a measure, not a survey. The map's east edge is beside its west, so a step is
  measured the shorter way round: a step across the date line from 5,580 to 22, of a map 5,616 across, is 58 pixels,
  232 km. Until 2026-12-02 it was taken across the map's face, nearly 40,000 km: in the vanilla game to 1940 Ceylon
  Command's road came to 54,650 km where it was then 15,250, and the main page's furthest division was another's.
  Until 2026-12-03 the map's width was taken as the earth's girth, some 7.1 km a pixel: 1.8 times the game's own figure,
  and - the map's rows stretched north and south away from the equator - some 1.5 times too far in Europe and the North
  Atlantic (Berlin to München 745 km, London to Paris 541). *Measured*, on the BlackICE game of 1936-1948, when the
  Thor (HSK-4)'s 2,044,320 km were reported absurd: no step of its 5,862 is a jump - each is to a neighbouring sea zone
  or a port, at 20 to 60 of the old kilometres an hour, the fastest a strait or a port; no raid places it anywhere
  (`CConvoyRaid` fights where the raider is). It was under way: 58,114 of its 68,567 hours in sea zones, a zone every
  ten hours, at 19.7 of the game's kilometres an hour against a convoy raider's `maximum_speed` of 17 - the AI keeps a
  raider patrolling the convoy routes. So the figure is the game's, 1,145,940 km now. The same in the other fleets
  checked: the Koninklijke Vloot NEI's light cruisers 1,261,760 km (2,250,930 before; 25 km/h at sea against 28), a
  long-range submarine fleet 446,720 (796,930), a light carrier fleet 125,760 (224,360), a heavy cruiser fleet 501,810 (895,220); in the
  vanilla game to 1940 the II. Unterseebootsflotte 51,030 (91,030) and the Home Fleet 84,240 (150,280). A division's road too:
  the 10. Infanterie-Division's 2,910 km are 1,630.

## 3. Addresses and search

Every page has one, `wiki://<kind>/<id>`: `wiki://main`; a war's number (`wiki://war/5`); a campaign's id
(`wiki://campaign/6876`); a list of battles (`wiki://battles/war-5`, `wiki://battles/campaign-6876`); a battle's number
(its first engagement's); a leader's id; a unit's id; a ship's id (`wiki://ship/...`, as a brigade of its fleet); a
province's id; an encirclement's number (`wiki://pocket/1`); a politician's country and number (`wiki://minister/GER-1`,
the number being his country's alone); a country's tag; a country's order of battle, by its tag (`wiki://oob/GER`), and
filtered by a query after it (`wiki://oob/GER?kind=land&name=panzer`, section 4, *Filters*; `CWikiQuery` reads and writes
one); its commanders (`wiki://leaders/GER`);
a leader's trait by its key in `common/traits.txt` (`wiki://trait/desert_fox`, the key as written, or else case aside)
and their index, `wiki://traits`; an event the record saw fire, by its id (`wiki://event/1101`); the record book, `wiki://records`, a year's
records (`wiki://records/1941`) and a country's (`wiki://records/GER`); the battles between two commanders, units or
countries (`wiki://versus/leader-230-501`, section 4, *The record book*); `wiki://countries`; a year (`wiki://year/1940`); a category by
its key (`wiki://category/battles-1940`, section 4); a list article by its key (`wiki://list/bloodiest-battles`) and
their index, `wiki://lists`; the page about the Wiki, `wiki://special` (section 4, *About the Wiki*); a disambiguation page, `wiki://disambiguation/<name>`; a redirect,
`wiki://redirect/<kind>-<id>/<former name>` (`wiki://redirect/battle-3174/Battle of Sotkamo`) - the page it leads to, the
name under its title; a command, `wiki://export/<command>?...`, which is no page but saves one (section 5, *URL
commands*); and a search's results, `wiki://search/<text>` - the text as typed, spaces and all
(`wiki://search/battle of berlin`), and one escaped as a link escapes it (`%20`) read the same, as a disambiguation's or a
redirect's name is. They are the record's own, the same in every copy of a playthrough, so a link copied by one player
opens the same page for another in the same game.

**A kind is read by its name alone**, case aside (`CWikiAddress.Parse`, a lookup made once from the kinds' names): not
by `Enum.TryParse`, which takes a number, a signed one and names apart by commas, so that `12` typed to find "12.
Panzer-Division" opened the list of countries, and `OpenHOI3.Wiki.Open("12")` and a mod's `[[12]]` the same (found in
review, 2026-12-02). `12`, `5`, `+5`, `main,pages` and `12/3` name no page and are searched for; `main`, `MAIN`,
`wiki://countries` and `unit/7` name theirs (`WikiTests`). A redirect's kind is read the same way.

**A kind made no more is still read** (6 December 2026): `CWikiAddress.FormerKinds` names each and the kind it went
to - `siege` to the pocket - and its address parses as a redirect to that page, never written: `wiki://siege/12` is
`wiki://redirect/pocket-12/siege/12` (`CWikiAddress.IsFormerPage` tells such a redirect), and the page reached says
"(Redirected from Siege of X)" with the title the old page had where it can still be worked out, nothing otherwise;
`wiki://talk/siege/12` is the pocket's talk (`CWikiNotes.Subject` follows the redirect). So a tab kept in a save, a
link in the player's article or a note written with a released build still reaches its page.

**A campaign's id of before 7 December 2026** - its first battle's as campaigns were grouped then (section 2) - is still
read: where it is no campaign's id now, `wiki://campaign/<n>` opens the page of the campaign that holds battle *n* now,
and `wiki://battles/campaign-<n>` its list, as an engagement's number opens its battle's page
(`CWikiRecord.CampaignAt`); where no listed campaign holds that battle - an old campaign's first battle is often a lone
one now, a sideshow of its own - its war's page and list (`CWikiFormerCampaigns.WarOf`). The page's own address is the
campaign's or the war's, and no "Redirected from" line is shown, the old title not being known. On BlackICE's 1952 save
`wiki://campaign/37248`, the "Italian campaign (Gioia Tauro)" that was, opens the "Italian campaign (1942–1943)"
(37137), which holds the First Battle of Caserta. Of the old ids, 13 of 29 on the base game's 1942 save are still
campaigns' ids, 7 open a campaign and 9 their war; on that BlackICE save 34 of 120, 77 and 9. The notes kept under such
an id move once (section 8) - but not while the id is a campaign's too small to list that may yet be listed.

The address box takes an address, or words to search for: a page whose name holds every word typed, case and accents
aside ("lodz" finds Łódź), among wars, campaigns, countries, the orders of battle of the countries that have units
("Order of battle of Germany"), battles, commanders, the commanders' traits by the game's names and their index,
politicians (those the record saw take a post, and those in office), the events that have a page by their titles, provinces, units - not one that never held a brigade, ship or air group (`CWikiRecord.HeldAny`), below - ships, encirclements, the years, the list articles, the categories that
hold a page, and **former names** - a unit's before it was renamed (`unit_renamed`), a battle's every earlier title
(section 2: "Battle of Sotkamo", now the "First Battle of Sotkamo"; "Battle of Shanghai", now the "Capture of
Shanghai") - each leading to the page through a redirect; each result with its kind beside it. Best first: a name that is the text typed, spaces aside, before
all others ("berlin" finds the province before Chamberlin); then by kind - a war, a campaign, a mod's page, a year or a
list or the traits' index, a country or an order of battle, a battle or a trait, a commander, a politician, an encirclement or an event, a province or a category, a unit, a ship or a
former name; a name that begins with the first word before one that only holds it; the shorter first.

**A name several pages have exactly** - three provinces named Berlin, a division's name in two countries - leads first
to a disambiguation page, the first of the results, named as they are: the window's Enter, which opens a page named the
text exactly, opens it. A former name that is the only page of its name leads to its redirect the same way. **So does a
battles' bare name** (7 December 2026): the name of the battles of a place told apart by year, month or number
(section 2), "Battle of Makale", leads to a disambiguation page titled by it that lists them in the order they began -
"Battle of Makale (1936)", "Battle of Makale (1939)", "First Battle of Makale (1940)" ... - as Wikipedia makes the bare
name of battles told apart by year a disambiguation page (`CWiki`'s bare names, made with the search's index).

**The results page**, `wiki://search/<text>`, lists up to 200 of them, a section of each kind ("Battles (6)") in that
order, each a narrow table of the names and what tells them apart - a battle's or an encirclement's year (a link to the
year's page), a commander's, a politician's, a unit's or a ship's country, a category's count of pages, a former name's
page as it is named now - under a lead that counts them ("Seven pages match “berlin”."), or says "No page is named
“…”." A name several pages have is a line under its title, "“Berlin” may refer to three pages: see Berlin
(disambiguation).", and not among the results. The window opens it on Enter when no page is named the text exactly.

## 4. The pages

Each: an infobox (right), its title, a lead, sections that tell, and **Statistics**, a chapter at the end. A
list page - the countries', the mods' index, a search's results, a category, a list article, a year - has no infobox,
its lead saying the counts one would repeat, and its tables have the page's width (`CWikiPage.HasInfobox`).

**No kind over the title** (2026-12-05). A page's kind ("Country", "Battle · land", "Special page", "Your notes") is
not drawn over its title, in the window, the editor or a page saved as HTML: the tab row and the title say what the page
is. `CWikiPage.Kind` is kept for the page's card, its preview on hover and SaveCheck's print.

**Numbers: words from zero to nine, figures from 10** (2026-12-08), as an encyclopedia writes them (Wikipedia's
MOS:NUMERAL). A count in running text is a word to nine and a figure from 10 (`CWikiWords.Count`, `WIKI_NUMBER_0` to
`WIKI_NUMBER_9`): "nine battles", "10 provinces", "worth 10 victory points"; until 8 December 2026 "ten" was a word too.
**An infobox's losses are figures throughout** (`CWikiWords.CountedFigure`, the keys `KEY` and `KEY_ONE` as `Counted`
has them): "1 warship sunk", "8 warships sunk", "6 convoy ships lost" - none still "no warships sunk" - on a campaign at
sea's infobox, a campaign on land's warships sunk and divisions lost at sea, and a war's warships and convoy ships. A
battle's infobox gives its men and air strength in figures and its ships still in words ("three ships", `WIKI_N_SHIPS`).

**"Since" the record's first day** (2026-12-05). Where a sentence counts over time - an office's holders, a commander's
battles, a country's losses, the bloodiest battle, the longest siege - it says "since" the record's first day
(`CWikiRecord.Began`, written as the Wiki writes dates): "The post of Head of State of the United States has had three
holders since 1 January 1936." Each such sentence has a `_SINCE` key with a `$START$` placeholder; the old keys are no
longer read. "This playthrough" stays where it names the game rather than a span of time ("a country of this
playthrough", "The encyclopedia of your playthrough", "the second day of the playthrough").

**A chronicle begun at a load** (2026-12-04). "The start" on every page is the record's first day (`CWikiRecord.Began`,
`AtStart`), which for a new game is the game's. A record begun at a load - the rule to collect statistics turned on for
a save that had none (`playthrough.md`, section 1; `CWikiRecord.BeganLate`) - knows nothing before it, and the main page
says so after its welcome: "This chronicle begins on 3 May 1941; what happened in the game before it is not recorded."
The words that name the game's start take the chronicle's instead (`_LATE` keys, the same defaults with "the chronicle
began"): a unit's history ("in service when the chronicle began"), its war diary and lineage, a ship's diary, a
minister's offices ("since the chronicle began"), an office never changed hands ("since the chronicle began; it has not
changed hands since"), and a year's lead ("the first year of the chronicle"). Those that say "the start", "Start" or "At
the start" alone - a term's cell, a war's ground lost "since the start" - are left: they read as the chronicle's start,
which the main page names. A record begun at a load before this was marked reads as begun with its game.

**A sentence begins with a capital, but a name keeps its own spelling** (`CWikiLinks.Capitalised`): "The Spanish
Republic was the first", but "von Förster beat Eliseev", as the commander's page and a table's title beside it write
him. A sentence whose first words are a link - a commander, a unit, a country - is left as the link reads. For a few
hours on 4 December 2026 the helper shared by every page capitalised a name too, and the stories' sweeps read "Von
Förster beat Eliseev" under a row of "von Förster against Eliseev".

**The line under the title** (`CWikiPage.From`), muted, says what a page is part of, where it is part of something: a
campaign's and a pocket's "Part of the" its war, a ship's, a province's, a minister's, an office's and a cabinet's
country ("A ship of Germany"), a list of battles' war or campaign, a mods' page's link back to them all, a newspaper
issue's country, number and days, a list of stories' link back to all the stories, and the player's own pages' "kept in
this save; not part of the Wiki's record". The main page's is its welcome (below). **Every other page has none**: until
5 December 2026 each began "From the Wiki, the chronicle of this playthrough, as of 9 March 1938" (`WIKI_FROM`; the
lists' `WIKI_LIST_FROM`, with " · " and a link to their index or their country or war after it; About the Wiki's
`WIKI_SPECIAL_FROM`, without the day), a line that told a reader nothing the page did not. A past page has the line
its page had on the day, under it the revision header (section 9, *The window*). A hatnote folded into a page with no
line is its first line, no break before it, and a saved page with neither writes no element for it.

**Hatnotes** (`CWikiPage.Hatnotes`) are muted lines under the title, each its own: what a reader may have meant instead
("For other battles at El Mansûra, see the First, Second, Fourth and Fifth Battles of El Mansûra."), the name a redirect
was reached by ("(Redirected from Battle of Sotkamo)", first), a year's neighbours.
**"For other uses, see Berlin (disambiguation)."** (6 December 2026, `CWiki`'s `AddOtherUses`; `WIKI_HATNOTE_OTHER_USES`
"For other uses, see $LINK$.", the link `WIKI_DISAMBIGUATION_LINK`): every page as it stands - not a past day's, not a
preview - whose title two pages or more have exactly, folded as a search folds it and spaces as one, gets it, first
under any "(Redirected from ...)" line, its last two words a link to `wiki://disambiguation/<title>`; not where the
page already links that page (a unit's or a ship's own namesake hatnote, "This article is about the second German ship
named ..."). The names two pages or more have (`CWiki.Shared`, a name and its pages) are made in the same pass as the
search's index (`CWiki.SearchIndex`), a former name counting as the page it leads to; the mods' pages and the
categories, asked only as a search runs, are not among them. **A page never makes the index again for the hatnote**:
it asks the set as last made for this game, and makes it only where none is yet (the game's first page). The set is made
again by the window's warming with the clock stopped (its last step, after the categories and the fallen), as the
search box is clicked into, and for a search or a disambiguation page - so while the clock runs, the front tab made
again each day, it may be a few days old. Names only come, so a stale set can miss a hatnote for a name shared since,
never give a wrong one. The index costs about 0.4 s on BlackICE's 1952 save (its disambiguation page 469 ms cold, 19 ms
once made) and well under 0.1 s on the base game's 1942. Until the window draws them they are
also lines of the `From` (`CWiki.NotesInBody`), which is how the window shows them. **Categories** (`CWikiPage.Categories`): every battle, war, campaign,
commander, unit, ship, encirclement and country page is in some, a line of links at its foot - "Categories: Battles of
the War of Soviet Aggression · Battles in 1939 · Soviet victories" - which the window draws after the statistics, the label and its links one block set flush against the
page's right edge, each line it wraps into too (a saved page's box the same); it is in none of the page's sections. A year's fold (`CWikiFold.Link`) - and a navbox's row - ends with a link, "· main article" (it once said "· see 1940",
the heading's words again), its heading still opening and shutting it; a timeline's date that names a year (`CWikiEntry.WhenLink`) is a link.

**Notes and hints** (4 December 2026). The rule behind a figure - how it was counted - was a muted line under every
table and chart, a fifth to a quarter of a page's words. It is now a **hint**, behind a small raised "[?]" in the link's
colour (`WIKI_HINT_MARK`), as an encyclopedia marks its footnotes; what a reader must see to read the page right stays
**printed**. The page's model holds three places for a hint and one for a printed note:
- `CWikiSection.Hint`, beside the heading: the rule of the whole section - a grade's rules, a trivia section's, a war
  diary's, a story's in a box. `Explain(text)` sets it, a second rule a paragraph after the first, so that two builders
  may share a section; nothing for none;
- `CWikiBlock.Hint`: one table's or chart's rule where a section holds several, after the block's subheading where it
  has one, else at its top right;
- `CWikiRun.Hint`: a "[?]" in running text after the run's words; `CWikiRun.HintMark(text)` is one alone, the player's
  `{{note|…}}` (section 8.1);
- `CWikiBlock.Note`, printed under the block: a "Not recorded" or an older record explained (the government's, the
  laws', a cabinet's or an office's first holders, a mod's units with no production, a division lost at sea with no
  carrier, a stay of a brigade not followed), a battle still being fought, a list or a chart cut short ("The first 25
  by when they came.", "The 15 largest of its battles.", replacements drawn from a month on), a caption (an event's
  "As worded on …", a mod's readme, the great powers' month), the player's notes and captions, and a story's rule on its
  own page, where the rule is the subject.

Of the 118 notes the engine wrote, about a hundred became hints; those mixed were split into a printed part and a hint;
"A heading sorts by its column.", "Hover a stream for its month's figure.", "A day's square opens its page.", "Losses
over its service, by cause." and the order of battle's "Fleets and air wings attached to a headquarters are listed
under it." went. Three notes said "a record begun before the Wiki kept them has none" whatever the record's age: the
divisions lost at sea now print it only where a division has no carrier; the wings by ships sunk only where the record
holds no ship hit, saying so without guessing why ("none was made, or the record was begun before the Wiki kept them");
the aces, whose table is drawn only where some wing reached the mark, and the shipwrecks' trivia, whose "hit" is told
only where a ship was, not at all. Wording that pointed at a note "below" or "above" was put right (an ungraded
victory "meets none of the rules for a grade"). The mobilisation's, the neutrals' and a country's figures' notes,
left printed at first as their pages were changed beside this, were split the same day: how each is counted a hint,
"Helper is not ranked: its files declare no minister, so it has no government." (or "not counted") printed, and
nothing printed where no country is left out. Left printed for another round: the paper's sections of rules (the siege's went with its page, 6 December 2026).

**Where a hint shows.** The window (section 5, *Hints*) draws the marker and its text on hover; a click pins it,
printed where its note stood - a section's after its blocks, a block's under it before its printed note, a run's under
its paragraph. A saved page (*Saving a page*) writes each marker as a footnote's: `<sup class="hint">` linking to a
numbered list headed "Notes" at the page's foot, before the categories, each item linking back, the text on hover as
the marker's `title`; the player's own markers in their box of notes are listed at its end. `OpenHOI3.SaveCheck wiki`
writes a hint `[?: …]` where the window prints it pinned, or inline after its run, paragraphs apart by " / ". Find in
page searches it (`EWikiFindIn.Hint`) in that order. The comparison of two days (section 9) reads the printed notes and
not the hints: a rule does not change between two days. A card draws no marker. Tested in `WikiHintsTests`.

- **Categories** (`CWikiCategories`, one registry): each a key, a title, its members and what it holds, filled from
  one pass over the record a kind of member at a time, made on first use and kept while the record does not grow - so a
  page's line and a category's members always agree. Eighteen kinds, each only where the record answers it:
  - battles: of a war (`battles-war-5`, "Battles of the …" - its first engagement's war), begun in a year
    (`battles-1940`, a year of the record's alone: `battles-9999` no page), by the kind of fight their name tells (`sieges`, `falls` "Falls of cities", `defences`,
    `liberations`, and from 7 December 2026 `landings`, `captures` "Captures of towns", `actions` "Naval actions" - by the
    title's form, section 2, `CWikiCategories.FormKey`; until then by comparing the name), won by a side a country fought on (`victories-ITA`, "Italian victories" - every country
    of the winning camp);
  - campaigns of a war (`campaigns-war-5`); wars begun in a year (`wars-1939`, a war under way as the record began in
    none) and wars a country led a side of (`wars-GER`, "Wars led by Germany" - the first country of each side, as the
    war's page names them); the belligerents of a war (`belligerents-war-5`, every country of its sides) and the
    countries annexed in a year (`annexed-1940`);
  - commanders of a country's service (`commanders-GER-land`, "Commanders of the German army" - every leader the game
    holds) and those who left service in a year (`left-1941`, `leader_left`); the commanders with a trait now
    (`traits-desert_fox`, "Commanders with Desert Fox" - every leader the game holds who has it; the trait named in any
    letter case, `traits-Desert_Fox` too);
  - a country's divisions, fleets and air wings by their last owner (`divisions-GER`, `fleets-GER`, `air-GER`) and the
    divisions lost in a year (`lost-1941`, `unit_removed` with a reason that is a loss - not merged, disbanded or none).
    A unit that never held a brigade, ship or group (`CWikiRecord.HeldAny`) is in none: the AI makes such units and
    removes them within the hour, nameless - 595,566 fleets and 25,997 wings in the BlackICE game of 1936-1948, 206,025
    of them the United Kingdom's, which until 3 December 2026 made `fleets-ENG` 209,106 pages; it is 3,081;
  - a country's ships (`ships-GER`, made in its fleets) and the ships sunk in a year (`sunk-1941`), a convoy's ship
    made for a raid aside (`CWikiRecord.IsConvoyShip`: sunk, never told made - *Ship* below); the encirclements of a
    war (`pockets-war-5`);
  - the events first fired in a year (`events-1938`) and those of a country (`events-GER`, an event fired for three
    countries at most - *Event* below), a hidden event in none.

  Its page, `wiki://category/<key>`: what it holds ("Battles won by a side Italy fought on. 198 pages are in it.") and a
  sortable table of its members, 25 drawn before "Show all", the weightiest first - a battle by men lost on land, then
  engagements; a campaign by battles; a commander by battles led; a unit by engagements; an encirclement by men; a
  country by industry - at most 500, the rest counted in the lead. A kind's row: a battle's dates, place, victor and
  men lost; a campaign's dates and battles; a war's beginning; a country's IC; a commander's country, service, skill
  and battles led (a side he led, named by the game, in a battle of his service); a unit's country, kind, when it was
  made and its fate; a ship's country, type and when it was sunk; an encirclement's formation, trapped country and men.
- **List articles**, `wiki://list/<key>`, on the same registry: members ranked by one figure, the greatest first, at
  most 500, in a sortable table - rank, the kind's short row, the figure - under a lead that says what is ranked: the
  bloodiest battles (land, men lost by both sides), the longest battles (days, as their dates give them,
  one still fought to today), the largest encirclements (men as each formed), commanders by battles won leading a side
  (led, of his service, his camp the victor's - the battles the game named him a side's leader in, its highest-ranked;
  titled so, and its lead says the record book counts a commander's battles won otherwise, with those his own units
  fought under another's lead), the **order of merit** - units by the enemy men their land battles' attacks and
  defence cost (`battle_unit.strength_dealt`, kept a thousand times finer than strength, a point a hundred men), in
  men a battle at a time and the battles added, as a unit's page adds its battles' column, so that the two agree (until
  3 December 2026 rounded once over the whole: the 255th Indian Tank Brigade 328,988 on the list, 328,947 on its page) -
  raiders by convoy ships sunk ("List of raiders by convoy ships sunk", its figure "Convoy ships sunk": a convoy's
  escorts and transports, which the game counts and does not name, no warship sunk in battle - the user's word, 3
  December 2026; the main page's "Did you know" says "convoy ships, escorts and transports", and a war's deadliest
  raiders' column "Convoy ships sunk"), and countries by men lost in battle (their divisions'
  losses in every engagement, an engagement still fought its open count). A figure of nothing is no row. Their index,
  `wiki://lists`: its lead "A collection of lists processed by the in-game data." (`WIKI_LISTS_LEAD`, 6 December 2026;
  until then "The record's superlatives, each a list ranked by one figure; and the years ..."), each list with who
  leads it ("— led by Siege of Bûr Sa'îd (4,381)"), then every year a link, then
  the other indexes that rank nothing - the traits of commanders, `wiki://traits`. The
  main page's great powers box ends with a line to it and to every year, and its "Did you know…" with a link to it.
- **Year**, `wiki://year/1940`, the playthrough's first to its present: the years either side as a hatnote ("← 1939 ·
  1941 →"); a lead - "1940 was the fifth year of the playthrough.", or "… is the year the playthrough has reached, as of
  …", then what it saw ("It saw the outbreak of two wars, the end of one, 1,365 battles begun (179,215 men lost on
  land), four countries annexed and ten encirclements formed." - "So far it has seen" for the present year; a clause of
  nothing left out), and its bloodiest battle. **Events**: a month a fold ("March", "20 entries"; every month open for 80
  entries or fewer), a timeline by day: wars broken out (who went to war with whom) and ended, annexations, in bold;
  alliances joined (not the record's first day's, which are where it began); from 4 December 2026 alliances,
  non-aggression pacts and guarantees made and ended, war goals enforced and governments gone into exile or home
  (`CWikiPacts.Happenings`; not military access, embargoes, trade or influence, which come and go by the hundred in a
  year); campaigns opened, with their first battle;
  its ten bloodiest land battles at the day each began ("it cost 2,187 men", "it has cost … so far" while fought); its
  five largest encirclements as each formed; firsts in technology - a level no country had reached, of what the
  research screen shows (`CWikiCountryPage.Shown`), a country's of a day one entry; commanders promoted (a rank up, not
  the ranks of the record's first week, which the game's first days set) and gone, a day's one entry, four named and
  "and N others". A battle is its year's by the day it began. **See also**: the year's categories that hold anything,
  each with its count. A year's fold of a country's history and research, and a year of the main page's "On this day",
  name the year's page (`CWikiFold.Link`, `CWikiEntry.WhenLink`), for the window to make a link of. A day of a year's
  timeline names its day's page (2026-12-04).
- **Day**, `wiki://day/1941-06-22` (`CWikiDayPage`, 2026-12-04; *ours*), as an encyclopedia's date pages are written:
  any day from the record's first to today, no other (a date past its month's end - 31 June - is none). Under the title
  the day before, its year and the day after; a lead - "1 September 1939 was the 1,339th day of the playthrough." ("the
  first day", "is the day the playthrough has reached") - then what it saw, each clause only where there is one ("It saw
  the outbreak of one war, 21 battles begun, four provinces change hands and two units lost"; nothing at all, "Nothing
  the record keeps happened on it."). **Events** by the hour ("18:00"): wars broken out, countries that joined a war -
  those of one side in one hour one entry, four named and "and N others", "on Poland's side" (the side as it stood at
  that hour, `CWikiWarPage.SideLeader`: the country that began the war on it or had it begun against it, as the record
  told the declaration - the game's side leader today only for a war under way as the record began - while it was still
  in the war; once it had left, annexed, a puppet or at peace, the first of the side, in the order they joined, still in
  it then - so the side Canada joined two days after Poland's annexation is led by the United Kingdom, not by Poland as
  until 4 December 2026, and named by the United Kingdom's faction (below): "on the Allies' side". Each country is taken on the side it was on at the hour (`CWikiRecord.SideIn`), not the
  side it joined last, which until the same day could make a country still on the other side the leader - "Germany's
  side · Slovakia's side". A leader holding no land then - a government in exile, every province of its own taken
  (`CWikiRecord.Extent`) - is passed over as one that had left, unless none of the side in the war held any. **The side
  is named by its leader's faction then** (`CWikiWarSide`, from 4 December 2026), where the leader was in one - its
  last `faction` change by the hour, before any the first change's former faction, for a country never seen to change
  the game's - in the faction's own name from the game's localisation, its key raw where none is given: "on the Allies'
  side" (a name ending in s takes the apostrophe alone), "With the Allies", "against the Axis"; a leader in no faction
  names it as before, "on Finland's side"; and two sides whose leaders were of one faction are named by their
  countries. The war's course, the papers' "on the side of" and "now at war with", a country's wars' "With", the war's
  map (section 5a) and the video's captions name a side by the same rule); a country that joined a war again on the same side the same day - Siam, left
  as Japan's puppet at 21:00 on 9 March 1940 and back at 22:00 - one entry, as the papers fold it within an issue - surrenders and
  annexations in bold, wars ended; from 4 December 2026 pacts made and ended - alliances, non-aggression pacts,
  guarantees, military access, embargoes, alignment, lend-lease, technology shared, not trade, influence or debts ("Germany
  and the Soviet Union signed a non-aggression pact.", "France's military access to Belgium ended.") - war goals enforced
  and governments gone into exile or home - an exile a goal sent it into being that goal's sentence - what a goal did
  before the pacts it made in the same hour, and before the war's end it brought; an annexation a goal's sentence tells
  not told again, as on the war's page; a puppet's alliance with its overlord, which the game makes with the puppet, and
  an alliance taken away as one of the two joined the other's faction, not told as pacts (the year's page the same);
  campaigns opened;
  encirclements formed and ended, with their fate; events that fired
  and have pages, one entry an event, the countries it fired for; commanders who entered service (not the record's first
  day's) and left it. **Battles**: those begun that day, the bloodiest first - kind, attacker and defender by flag, dates,
  men lost on land so far - and those ended, with the victor. **Changes of hands**: a row a country that took provinces
  and the country it took them from, how many, and the province of most victory points among them; a province taken
  twice that day counts in both rows. **Units lost**: each unit lost that day, by the memorial's rule (`CWikiFallen.Lost`
  and `HeldAny`: not merged, disbanded or removed by an event, nor a rising's units as it ends), divisions first,
  where and how, as its order of battle words it. Every figure is the count of the record's rows that day, from its
  first hour to its last. A war's calendar opens it (section 5b).
- **Disambiguation**, `wiki://disambiguation/<name>`: "Berlin may refer to:" and the pages named so exactly, a bullet
  each under a heading of its kind where there are several - its link and what tells it apart: a province's owner and
  where it lies ("Berlin, a province of the USA, in New Hampshire", `WIKI_DESCRIBE_PROVINCE_OF_IN` "a province of $C$, in
  $WHERE$"; with no owner `WIKI_DESCRIBE_PROVINCE_IN` "a province in $WHERE$" - WHERE its Region, *Province* below, else,
  where the region is the province's own name or there is none, its continent; since 6 December 2026, when BlackICE's two
  Berlins both read "a province of the USA") or "a sea zone", a battle's kind, year and result ("a land battle of 1940, Soviet victory"), a
  commander's country and service, a unit's country and kind, a ship's type, an encirclement's trapped side and year, a
  politician's country; a page reached by a former name is listed as it is named now. Then a link to the search of
  the name.
- **Battle** hatnote: the other battles of its kind at its place, in the order they began - those of one name by their
  numbers, each a link ("the Second and Third Battles of Sotkamo", the name made plural in its first noun), the others
  by name - or, for more than eight, "For the 14 other battles at X, see X." with the province's page.

- **Main page**, as an encyclopedia's front page, in two columns of boxes with no infobox. The line under its title is
  "The encyclopedia of *your* playthrough." (`WIKI_MAIN_FROM`, its "your" a run of its own in italic, `WIKI_MAIN_YOUR`),
  which no longer gives the day; it and the title, "Welcome to the Wiki", are centred (`CWikiPage.TitleCentred`, the
  saved page's too), where an article's stand at the left. The welcome is two **centred** lines, not a sentence - on the vanilla 1942 save:

      seven wars · 4,091 battles · 913 commanders who led in battle · 5,856 units · 82 countries
      1 January 1942 · Player: [flag] Germany

  the count of wars, battles, "commanders who led in battle" (those named as a side's leader in an engagement of the
  record - a country's infobox counts every commander it has, so the two words once said one thing of two figures,
  until 2026-12-04), units and countries (`WIKI_MAIN_LEAD`, `"$W$ · $B$ · $L$ · $U$ · $C$"`, "no" for none); then
  today's date and `WIKI_MAIN_PLAYER`, " · Player: $COUNTRY$", the country with its flag and a link - left out in a game
  watched, with no player. The record's first day is said only by `WIKI_MAIN_BEGINS_LATE`, a third centred line of its
  own; `WIKI_MAIN_YOU_PLAY` and the "from ... to ..." of the record's days are gone (5 December 2026). The lead is
  drawn centred where the page says so (`CWikiPage.LeadCentred`): a line at each line break, flags before countries and
  every link a link, not prose. The window draws it with the gallery's `CentredRuns`, which breaks a line at a `\n` in
  the runs and leaves room for a country's flag (`CWikiWindowGallery.LayCentred`). A line too narrow for it breaks
  before the flag, never between the flag and the name, and a name wider than the line keeps its flag on its first line
  alone (6 December 2026: until then a line broken there drew the flag again on the next and wrapped the name over the
  line under it, on a narrow main page); the saved page writes it
  `style="text-align:center"`; the SaveCheck tool writes the two lines as before. On the left: from today's featured battle - the bloodiest finished on
  land, if it was fought over two engagements or more or cost a thousand men or more, else no box - its result worded
  as the battle's own infobox words it ("a Pyrrhic Axis victory": the winning camp as the battle names it, and its
  grade), ending in a link to its article; did you know, a list of at most five - the largest pocket, the longest battle, the commander and the unit
  in most engagements, the division that marched furthest, the deadliest convoy raider - each only where its figure is
  above two and no other shares it, and none of the featured battle or its place again; every war, the latest first, a
  narrow table of its name and its years muted ("1939 – present", "since the start" for one fought as the record
  began). On the right: in the news, a timeline of short dates ("31 Dec") - the six bloodiest land battles that ended in
  the last two months, and the wars broken out and countries annexed in the same two months, at most eight - or
  "Nothing of note in the last two months."; on this day, a timeline by year of the land battles begun on this day in
  earlier years that cost 500 men or more, at most five, no box where there are none; the great powers, the eight
  holding most industry in a narrow table - country, alliance, IC - a line "Every country · Your country" and one
  "Lists of records · Years: 1936 · 1937 · …"; a past day before any month was counted has no table, and the two lines
  stand under "Countries and lists", not a "Great powers" over nothing. The mods' pages are a box under them (section 6.2).
- **Countries** ("List of countries", found by that title as a list; until 2026-12-05 "Countries of the
  playthrough"): the lead "The following are lists of countries based on their status as of 1 January 1942." and a
  "[?]", "Criteria for inclusion: a country has to have held land or fought in a battle since 1 January 1936."
  Every country that holds land now or that the record saw annexed or at war - each of which held land - and, from
  2026-12-05, any in a camp of a battle of any kind though it never held land (on the vanilla 1942 save, one: the
  Partisans, `REB`, in six battles), in two sortable tables, 25 rows shown before the rest: "Standing (73)", by
  industry - capital, alliance, IC, wars, battles, and a puppet's overlord; and "Annexed or landless (10)", by the day
  each fell - when it was annexed and by whom, wars, battles (as the record book and a country's records count them,
  those still being fought too), a country never annexed last. A figure of nothing is a muted dash. **A country with no
  government is not listed** (12 December 2026): one whose files declare no minister, the rankings' rule asked through
  the same `CWikiRanking.Ranked` (section 4, *A country's figures*), named after the criteria behind the "[?]" - "BlackICE
  is not listed: its files declare no minister, so it has no government." (`WIKI_NOTE_ONE_NOT_LISTED`,
  `WIKI_NOTE_NOT_LISTED` for several) - and not counted in the main page's "… countries", which counts this list. Its
  own page stays, by its link. The rebels declare none either but are kept, listed for their battles as before: they are
  no mod's helper. On BlackICE's 1952 save BlackICE's `OMG`, "Standing" with "OMG Island" and 9 IC, is the one country
  gone - 70 standing where there were 71 - and on the vanilla 1942 save none is. In its statistics,
  **Industry of the world** (`CWikiIndustryRiver`, 2026-12-04): a river of nations, every country's IC on the first of
  each month as a streamgraph in its map colour, the forty with the most at their peak streams of their own and the
  rest together in grey (section 5b); and beside it **Army sizes of the world** (`CWikiArmyRiver`, 2026-12-05), drawn
  the same way from each country's men under arms - its divisions' strength in `unit_month`, a point of a brigade's
  strength a hundred men, the figure of its own page - its "[?]" saying so. On the vanilla 1942 save: 72 months, from
  4,047,761 men in the world on 1 February 1936 (the Soviet Union 471,220, Germany 293,032) to 9,765,897 on 1 January
  1942 (the Soviet Union 2,275,428, Germany 946,899), Germany's last figure its page's "Army".
- **War**: dates ("since the start" for one already being fought as the record began, "– present" for one going on),
  and under them how long it lasted (6 December 2026; `CWikiWords.Lasting`, `WIKI_INFO_LASTING` "($N$)" of
  `WIKI_N_YEARS(_ONE)`, `WIKI_N_MONTHS(_ONE)`, `WIKI_N_DAYS(_ONE)` joined by `WIKI_LASTING_BETWEEN` ", "): whole years,
  months and days on the game's calendar, in figures, a nought left out - a month runs from a day to the same day of the
  next, or to that month's last day where it is shorter (31 January to 28 February is a month); for a war going on its
  length so far; none for a war the record began in the middle of. BlackICE's 1952 save: war 5 "1 September 1939 –
  present (12 years, 4 months)", war 11 "3 August 1940 – 19 February 1950 (9 years, 6 months, 16 days)";
  **a war found over** (2026-12-07; `war_ended.how` `BeforeRecord`, `playthrough.md`, section 2) has no day it ended,
  never one made up: over before the record began, its date is "Ended before the record began" (`WIKI_ENDED_BEFORE_RECORD`)
  and its page its sides and one sentence ("The War of Spanish Aggression, in which Spanish State fought, had ended
  before this playthrough's record began on 1 January 1952.", `WIKI_WAR_LEAD_OVER_BEFORE(_ONE, _NONE)`) - no result,
  leaders, course or figures, of which the record holds none; found over at a load, its start and "date not recorded"
  (`WIKI_SPAN_END_UNRECORDED`; "From the start to a date not recorded" where its start is not known), no length, "It ended
  on a date the record does not hold", its last map "As the record found it over" and its video not cut to it (`CWikiRecord.WarEndUnseen`,
  `EndSeen`). A country's wars table gives such a war "Before the record began", or its start and "not recorded", and
  "War ended"; no day, year, paper or pocket tells its end as news. Before, such a war read "– present" and "Ongoing"
  for good - a save with no record's block made every war the game had ever ended so;
  a result only where the record shows it - how it ended (`war_ended.how`; `CWikiSettlement`): a peace named after the
  capital of the country that gained most provinces by it ("Peace of Moscow"), or "White peace" where nothing changed
  hands; "Finnish capitulation"; "Polish defeat; Poland annexed by Germany"; "...; Slovakia made a puppet of Germany";
  "Ended by an event", or "Chinese surrender; ended by an event" where the country whose leaving ended it surrendered
  that day - by name where both are "Spanish", a civil war's ("Victory of Nationalist Spain; Republican
  Spain annexed", "Capitulation of ..."); for an older record, which kept no
  how, a side's leading country annexed while it was fought ("Finnish defeat; Finland annexed") - **a war left by a
  script's effect names the event or the decision** (6 December 2026, `CWikiWarPage.ScriptOf`; the finder itself
  `CWikiScriptCause` since 7 December, shared with a country's coming and going, *Country* below) where the record tells
  which it was: "Ended by the event X", "Chinese surrender; ended by the event X", "the decision Y" for a decision's
  `end_war` (of which "an event" had been untrue) - in the result, the aftermath ("brought to an end by the event X"),
  the timeline ("Italy left the war by the event X") and the course's end. The candidates are the events and the
  decisions whose effects that ran in the very hour of the leaving hold `end_war` or `leave_faction`, at any depth: a
  decision taken then; an event's immediate effects in the hour it fired (`event`) and the option chosen in the hour it
  was answered (`event_answer`); and, where the record holds no answer to an event fired that hour, the event only if
  every one of its options holds them - an option not chosen never names an event (a fix of the same day: at first any
  option of an event fired or answered in the hour counted, so a third country's event that ended the war and an
  unrelated event of the leaver's with such an option would have named the wrong one): first those of the leaving
  country or its other party; where the leaving names no other party (a faction left: `leave_faction` settles with
  none) and none of theirs did, any country's that holds `leave_faction`. Exactly one is named; else none, and the old
  words stand ("Ended by an event"). Keys `WIKI_WAR_RESULT_BY`, `WIKI_WAR_RESULT_SURRENDER_BY`,
  `WIKI_WAR_RESULT_SURRENDER_OF_BY`, `WIKI_WAR_ENDED_BY`, `WIKI_AFTERMATH_BY`, `WIKI_COURSE_ENDED_BY`, `WIKI_THE_EVENT`,
  `WIKI_THE_DECISION`. BlackICE's 1952 save, war 11: Germany's event "The Allies accepted" (BlackICE's
  `Leader_loss_events.txt`, answered at 18:00 on 19 February 1950) makes every country leave the Axis (`any_country = {
  leave_faction = axis }`), and Italy's leaving the Axis took it out of war 11 - its `war_ended` row names Italy and no
  other party, and the event was Germany's, which is why the third rule is there; it reads "Ended by the event The
  Allies accepted" - and under it, a line
  each, its other countries annexed by one of it while it was fought, three at most; territorial changes, who gained
  how many provinces from whom, the three largest and "+N more" ("Germany gained 31 provinces from Poland", "has
  gained" while it goes on) - a gain from the other side alone, each country on the side it was on as the province
  changed hands (`CWikiRecord.SideAt`, from `war_side`'s rows): a province handed between allies is none, one taken
  from the enemy and handed on to an ally the last owner's gain from the enemy, and one lost by a country that later
  joined the other side still a gain from an enemy. Until 2026-12-03 any change between two of the war's countries
  counted: "Croatia has gained 56 provinces from Italy" in Barbarossa, Italy's Yugoslav provinces handed to its allies
  (the maintainer's); its battles, a link to their list, and engagements;
  belligerents, eight a side and "+N more" - a country that changed sides on both, with when it was on each, muted
  ("Italy (3 Aug 1940 – 19 Jun 1950)", "Italy (from 19 Jun 1950)"); its leading countries' heads of state - the one in
  office as the war began where the record saw him take office before it, else today's - then the leaders of the side's
  highest headquarters while it was fought (`CWikiWarPage.HeadquartersLeaders`): its theatres where it had any, else its
  army groups, armies or corps; the leading country's first, then its allies' in the order they joined, of a country the
  highest rank first and then who held such a command longest; four. Where the record saw no headquarters of the side
  led, the commander of each service who led most battles, as before 2026-12-03, when that was all of it: air
  commanders, who fight most, came first (the maintainer's). A headquarters counts for a side only while the country
  that raised it was on it (`CWikiRecord.SideSpans`). Losses, a line for each there was (men, warships, convoy ships),
  each side's by the side each country was on at the hour of each loss (below) - **no band at all where neither side
  lost anything** in the war's own battles and raids: until 4 December 2026 a war whose battles all went to another war
  (below) drew "– | –", which reads as "none" or "not known" and is neither. The lead: who went to war with whom - and
  its course's first entry - as the record told the declaration (`war_started`; `CWikiWarPage.Openers`), so that the
  war's page, its year's and the papers name the same two ("Germany went to war with Poland", where the game's
  defenders are led by the United Kingdom today); then how many countries each side had, each side named for the whole
  war (below: "In all, 14 countries were on the Axis' side and 58 on the Allies' side"; "Finland stood alone"), those
  that changed sides named ("Italy changed sides in it and is counted on both"); its battles by where they were fought,
  only the places there were any ("23 battles, 16 of them on land and 7 in the air"). Its **course** opens with a
  paragraph over its timeline (`CWikiWarPage.Highlights`, 6 December 2026), as a long war's first days of joinings fill
  the timeline's ten: its three bloodiest land battles by men lost (`CourseBattles`), each with its dates ("since D" for
  one still fought); and its four provinces of most victory points whose control (`province_controller`) passed from
  one of its sides to the other while it was fought (`CourseCities`) - each country's side by the hour, while in the war
  (`SideIn`) - each at its first such fall, told in the order they fell, with whom it fell to and the day: "The most
  valuable cities to fall in it, by victory points, were Paris (to Germany, 28 July 1940), Leningrad (to the USA, 19
  February 1950), ...". A fall by a surrender's handing over counts as one. Keys `WIKI_COURSE_BLOODIEST(_ONE)`,
  `WIKI_COURSE_CITY_FELL`, `WIKI_COURSE_CITIES(_ONE)`. Then the timeline (short dates, ten shown): its start, with the pacts
  its outbreak ended between countries of its two sides (from 4 December 2026: "The non-aggression pact between Germany
  and Poland ended"; `CWikiPacts.EndedBetween`), the countries that joined each side on a day together (four named, "and three others"), one that left or was annexed,
  each campaign opened with its first battle and, since 6 December 2026, ended - as the campaign's page tells it, the
  day its last battle to end ended, that battle named ("The Ethiopian campaign ended with the First Battle of Mega",
  `WIKI_COURSE_CAMPAIGN_ENDED`; "... ended as the B that opened it ended" where that was its opening battle,
  `WIKI_COURSE_CAMPAIGN_ENDED_SAME`), none for one still fought or of one battle - each pocket of more than 50,000
  men, its end. **How the war turned**,
  only for a war of six months, twenty battles on land and ten provinces passed between the sides
  (`CWikiWarPage.TurnMonths`...): the ground fought over is every province whose control passed from one side's country
  to the other's while the war was fought (`province_controller`), and each is counted for the side of whoever held it
  - the last change by then, else the first change's giver - while that country was in the war. A sentence names the
  turning point: of the sides that lost back at least five provinces or a tenth of the ground from the month they held
  most, the one that lost most - "Germany's side held most ground in March 1941; since then it has lost an average of
  14 provinces a month" (the pace in all where it fell within two months or slower than one a month; "has lost ground
  since the start" where its most was the first day) - else the side that gained, if it gained as much; then where it
  stands, "Today A holds 1,436 and B 39 of the 1,707 provinces that have passed between the sides, with 228 and six of
  their 253 victory points" ("all 231" where one side holds it all; "When it ended ... held" for a war over). Two
  charts: the provinces each side held on the war's first day, the first of each month and its last hour fought - the
  hour before it ended, every country leaving it as it ends (until 4 December 2026 the hour it ended, which gave vanilla's
  war 6 "the Soviet Union's side held none and Finland none of the 35 provinces") - or the hour the record was read;
  and the land battles each side won by the month each ended - a month only just begun as it ends
  left out. Its campaigns in a table -
  dates, who opened it (a flag), battles, battles won by each side (a battle's victor's camp, by its first country's
  side), men lost in its battles - a table a continent of their land, each under its name, where they were fought on
  more than one, in the order each continent's first opened, as an encyclopedia's campaign box groups a war's theatres
  (since 7 December 2026; no page of a theatre): the base game's 1942 save's war 5 "Europe" 8, "Africa" 6, "Asia" 4;
  BlackICE's 1952 save's "Europe" 39, "Asia" 14, "Africa" 10 and "Oceania" 1; since the same day, **its campaigns at
  sea** last under "At sea" (`WIKI_CAMPAIGNS_AT_SEA`, as an encyclopedia's World War II box puts its "Other campaigns"
  after the theatres), a sentence of how many "The fighting at sea fell into 51 campaigns, besides 83 smaller ones."
  (`WIKI_CAMPAIGNS_AT_SEA_LEAD`) and a table - dates, who opened it, battles, battles won by each side, warships sunk
  and convoy ships lost to the convoy attacks counted in it ("the raids" until 8 December 2026), each side's
  (`WIKI_NOTE_CAMPAIGNS_AT_SEA`, its sides named as the war's are: "... those lost by
  the Axis' side, then by the Allies' side", until 7 December 2026 "the Axis' side's, then the Allies' side's"); the land's own tables and their headings as they
  were, a heading of a continent only where the land was fought on more than one; its box's row "Campaigns at sea"
  (`WIKI_NAV_CAMPAIGNS_AT_SEA`) after the continents'; its course's "The X campaign opened/ended" lines take those at
  sea too, as do the year's and the day's "campaigns opened", the categories `campaigns-war-N` and the search. Before
  then a war's battles at sea were in no campaign, and a campaign at sea would have fallen under "Elsewhere"; its major battles - the bloodiest ten on land that cost a man, the victor by flag and
  name - and a link to them all; every encirclement, the largest first, ten shown; its casualties - who lost most in
  land battles, what went down at sea - and a table of each country's losses a side at a time: the side's total in bold
  ("Axis", "Germany and allies"), then its leading country and each that lost something, a side of one country one row,
  both sides' total last, a column nobody lost anything in left out (men in land battles, ships sunk, convoy ships, air
  strength lost). The men are those lost in its land engagements, so both sides' total is the men its list of battles
  gives as lost on land, and a country's page counts the same "in its battles on land": an army's men lost to an air
  attack are the air attack's, on its own page. Until 2026-12-02 they were counted too, so BlackICE's War of Italian
  Aggression to 1942 gave 1,184,967 men where its list said 1,150,506. **Attrition is not on a war's page** (below); the
  war on the convoys; its
  **aftermath** - how it ended, a sentence ("The war ended on 6 October 1939, when Poland was annexed by Germany"; "... with the Peace of Moscow between the Soviet Union and
  Finland"; "... in a white peace between ..., nothing changing hands"), how many provinces changed owner between its
  countries while it was fought and how many more as it ended ("Since it began, ... have changed owner" while it goes
  on), a timeline of its settling (short dates, ten shown) - each surrender with the share of the victory points
  occupied where there was any, each annexation, peace ("Hungary and Romania made peace with the Soviet Union"),
  capitulation not told as a surrender that day, puppet made, country leaving by an event, and country released with
  its provinces; from 4 December 2026 **each war goal enforced** at a capitulation and what it did (`war_goal`,
  `CWikiPacts.GoalSentence`: "Italy enforced its war goal “Puppet” on Ethiopia, which was made its puppet"; "Japan imposed
  the war goal “Conquer” on Shanxi, which was annexed" where the capitulation made it up; "..., whose government went into
  exile"; "..., which ceded 6 provinces"; the type by the game's name for it, its key where it has none), an annexation
  or a puppet made by a goal being that goal's entry; and **a peace by who offered it** (`peace`: "Finland offered peace
  and the Soviet Union accepted it, and 12 provinces changed owner"; "..., and no land changed hands"), in place of
  each side's making peace. A war with a capitulation before the record kept goals says so, "Which war goals were
  enforced at its capitulations is not recorded", and guesses none. The infobox's **Result** adds "Government of Poland
  in exile" for a government a goal sent into exile and still in exile as the war ended. Then a table of what each
  country gained and lost, each province once by its owner before the war's
  first change and after its last (one that came back left out), with the most valuable gained and lost by victory
  points. A province counts where a country of the war lost it while in it to another of its countries, or to a
  country released. Nothing where there is nothing to tell. Then its commanders, a table of each side's five of the army and
  navy who led most battles - his country, service, battles led, won–lost; his country's flag his own country as he last
  led in the war (`CWikiAsOf.LeaderCountryAt`: the record's `leader_country` by then, else his country in the game), as
  his page and the records flag him - not the owner of the units he led, which flagged Ruoff and von Kempski, German
  commanders of divisions lent to Italy, "[ITA]" on the base game's 1939 war until 4 December 2026, nor his side's
  leader's ("Infante | [GER]" before that); the units' owner only for a commander the game no longer holds - and under *In the air* each side's three of the air
  force, battles led alone: air battles far outnumber the rest and are seldom decided, and a table of all once showed
  airmen alone, "157 battles, 0–0" (until 2026-12-04); *See also* (`CWikiWarPage.AddSeeAlso`, 2026-12-04, as the list
  of two countries' battles was reachable only by typing its address): the lists of battles between the
  five pairs of countries of opposing sides that met most often in its battles, as a country's list counts them - the
  first side's country first, "Battles between Germany and the United Kingdom" - with no figure, each list holding the
  two's battles in every war; statistics - the men under arms of each side, **casualties by month** and **to date**
  (below), convoy ships lost a month.
  Its **shape** (`CWikiWarShape`, 2026-12-04; section 5b), where it has *How the war turned*: after that section's
  paragraph, its high-water mark by the hour ("Counted hour by hour, Poland's side reached its high-water mark on 7 September 1939, when it
  held 808 of the provinces that have passed between the sides; it has not held as many since"), the day the lead in
  ground taken changed hands, one change told whole and more counted ("The lead in ground taken has changed hands
  three times; …"), and its largest swing in thirty days ("… between 22 July and 20 August 1941, when Germany's side
  took 157 provinces more than it lost"), each sentence only where it has something; then the Manhattan and worm - the
  provinces each side took a day, or a week for a war of more than 240 days, and the running total under them - its
  pockets of more than 50,000 men and its surrenders marked. A war already being fought as the record began has its bars
  from the first day either side took ground. And in its statistics, **the war day by day**: a calendar of its
  engagements on land under way, from its first day (from its first day of fighting where the record began in it),
  each day's square opening its page.
  - **A country that changed sides** (4 December 2026) - Italy in BlackICE's 1952 game, which surrendered to the United
    Kingdom at 00:00 on 19 June 1950 and joined the War of German Aggression on Poland's side at 01:00 - **is on both
    sides, and every figure is credited to the side it was on at the hour**. `CWikiRecord.SideSpans` keeps each span of
    a country in the war with its own side; a country told joining the other side while still in it begins a new span
    at that hour, and a leaving of the side it was on told after that closes nothing more - the record's hourly look
    tells the attackers before the defenders, so one gone from the defenders to the attackers within an hour, its
    leaving not told as it left, is told joining and then leaving, and until 4 December 2026 that leaving closed the
    span just begun and left it on no side from then on. `SideAt` gives the side of the last span begun by an hour, kept after it left, and before its first
    span the first one's side; `SideIn` gives the side only while in a span, else none. By that hour:
    - its losses: an engagement's by the hour the engagement began, a ship sunk by its engagement's, a convoy's by the
      raid's hour (`CWikiRecord.WarLossesBySide`);
    - a battle won, by the side of the victor's camp's first country as the battle began, and a commander's battles
      led, by his camp's. One who led for both sides is listed under each, with each part's battles;
    - the ground held and passed, the men under arms, the convoy ships lost, the pairs of the *See also*, the memorial
      wall's rows, whether two countries were at war (`AtWarAt`, and so `pocket_unit`'s reading), the leader that names
      a side at an hour (`SideLeader`), and the maps of the war, its pockets, battles and campaigns.

    A table that places a country once a side lists it under each side it was on, with when ("Italy (from 19 Jun
    1950)"); each part's figures are its own, and the two add to its whole. Its own page's wars give it a row a side,
    the earlier row's outcome "Changed sides". Until then the war's page kept each country with the side it joined last
    (`WarMembers`), and the maps of its pockets, battles and campaigns with the side it joined first (`WarSides`, which
    now only lists who was in a war). On that save Italy's 6,399,046 men lost in land battles went to "Poland and
    allies" for all ten years; its campaigns of 1940-1950 were credited to the side it fought against ("Italian campaign
    (Roma) ... 0–166", now 12–154); its page had it "With Poland" from 3 August 1940; and the leader naming a side
    could be a country still on the other side, so that the war's map captioned its largest "Germany's side ·
    Slovakia's side".
  - **A war whose battles were counted in another** (4 December 2026). A battle's war is the first, by number, that its
    two leading countries are on opposite sides of (`playthrough.md`, section 2), so where two wars hold the same
    countries against each other at the same hour, the earlier takes their battles. In BlackICE's 1952 game Italy went
    to war with France at 01:00 on 3 August 1940 (the War of Italian Aggression, war 11) and joined the War of German
    Aggression (war 5) on Germany's side the same hour; every one of war 11's 47 countries was in war 5, and all its
    battles went there. **The rule is kept, and the later war says where its battles are.**
    `CWikiRecord.WarsTakingBattles` gives the earlier wars, not ended then, in which two countries on opposite sides of
    this one were on opposite sides too at the same hour; `CWikiWarPage.CountedElsewhere` words it. With no battle of
    its own: "It ended on 19 February 1950. Its battles were counted in the War of German Aggression, which its
    countries were fighting against each other at the same time: a battle goes to the first war its two sides are
    opposed in." - its list of battles leads with the same, and its squares say "Its battles counted in the ...". With
    some of its own: "Battles between those of its countries also at war with each other in the ... were counted there:
    ..." - on that save, war 5 says this of the War of Japanese Aggression. Until then the page said "It ended on 19 February
    1950, after no battles", its squares "no battles", and its list "No battle of the War of Italian Aggression has been
    fought yet" - each untrue of nine and a half years' fighting.
  - **A country's casualties by war** (`CWikiCountryPage`, 7 December 2026): a row a war of its own (`CountryWars`) -
    men lost in its land engagements, warships sunk, convoy ships lost, air strength - and a total, all of it what
    `WarLosses` gives, the total of the exact figures rounded once; the lead's "losing … men in its battles on land"
    is the total. Two more rules make the total all the country lost:
    - **A war with no battle of its own**, all its battles gone to an earlier war, and nothing lost in its raids, has a
      dash in each figure, not noughts, and the war page's note behind a [?] after its name (`CountedElsewhere`, the
      same key): the USA's War of Italian Aggression in BlackICE's 1952 game, which read "0 | 0 | 0 | 0" as if the USA
      had lost nothing in nine years against Italy.
    - **Battles of wars it was never in** (`CWikiRecord.LossesInOtherWars`): a battle goes to the first war its two
      leading countries are opposed in, so a country's units fighting under an ally's lead may be counted in the ally's
      war. Those losses are one row, "Beside others in the War of Japanese Aggression and the 2nd War of German
      Aggression", each war a link, with a [?] saying why; those of battles of no war (against rebels) another,
      "Outside any war". Neither is put in a war of its own. On that save the USA lost 236 men, 2 warships and 58 air
      strength beside China and the Soviet Union against Japan, and 45 men outside any war; its total is 7,119,658
      men, 406 warships, 3,327 convoy ships and 313,678 air strength. Until then those losses were on no row, and a
      table needed two wars of its own to be shown.
  - **A side named for the whole war** (`CWikiBelligerents.Whole`, 4 December 2026): by its faction where that faction
    named it (`CWikiWarSide.At`, as the war's map, course, day pages and papers name a side at an hour) at more than
    half of the hours looked at - the war's first hour and the first hour of each month after it, up to its last hour
    fought or today; else by the country that began it or that it was begun against (`Openers`); by neither faction
    where both sides would be named by one. In running text a side of more than one country is "the Allies' side" or
    "Germany's side" - a side, so that "it" follows whether a faction's name is plural or not - and a side of one
    country is the country; a chart's legend, a table's side total and the navbox say "Allies" or "Germany and allies".
    So are sides named in the lead's counts, *How the war turned*, the high-water mark, the campaigns' "Won", the war on
    the convoys, every chart's legend, the casualties table and the squares. Until then they were named by the game's
    first attacker and defender today: on that save the lead said "five countries were on Japan's side and 58 on
    Poland's", beside a map captioned "The Axis · The Allies".
  - **Attrition is not on a war's page** (4 December 2026). The record keeps a country's losses by unit, cause and
    month (`playthrough.md`, section 2), not by the war it was fighting, so a country in two wars at once lost the same
    men in both, and a war's "attrition" was every division of each country, anywhere, in every month of its time in
    the war. On BlackICE's 1952 game Italy's attrition over five war pages added to 4,741,495, 2.86 times the 1,657,019
    it lost to attrition in its whole game; the twelve wars' pages added to 75,449,574. Until then the lead said "Away
    from the battles, attrition ... cost Italy 1,603,703 men more and France's side 13,966,115", and the casualties
    table had an Attrition column, a month counted whole where any hour of it fell in a country's span. A country's
    attrition is on its own page, in its losses by cause, where it is exact.
  - **Its fronts on maps** (`CWikiWarMap`, section 5a, 4 December 2026): in the infobox as it stands or ended; a section,
    "The fronts", after how it turned, a strip at its start, at each side's largest - its count of provinces - and now.
  - **Casualties by month** (`CWikiWarLossChart`, 7 December 2026): in the statistics after the men under arms, a line
    a side in the sides' colours, named as every chart's legend names them ("Axis", "Germany and allies"), a point a
    month - the men the side lost in the war's land battles, counted as the infobox and the casualties table count them:
    each of the side's countries while on it, a loss in the month of the hour that gives its side (an engagement's the
    month it began; `CWikiRecord.WarLossesByMonth`, of which `WarLossesBySide` is now the sum, so the two cannot part).
    **Its months add up to the page's totals to the man.** A month's figure is the side's running total of exact
    strength made men (rounded down) less the month before's - each month's strength rounded alone would come out short
    of the total, a man a month at most. From the war's first month (the record's, where it was being fought as the
    record began) to its last or today's; a month at either end it was fought less than a week of and lost nothing in
    is left out, its nought reading as a lull where the war had barely begun or ended, or the record is read days into
    the month. Each line's worst month and its last are marked with a dot and the figure, exact, the higher point's
    placed first and a figure with no room - over a dot or off the plot - left out (`CWikiChart.Labelled`, section 5b);
    every month answers on hover with each side's figure and its running total (BlackICE's 1952 war 5: "October 1939 / Axis:
    921,346 (1,540,493 in all by the month's end) / Allies: 102,918 (385,749 in all by the month's end)"). Its [?] says what is counted. No chart for a war with no battle, one whose men
    lost come to nothing, one fought in a single month, or one over before the record began (whose page stops before
    its figures). Men only: warships sunk and convoy ships lost a month are few and are elsewhere on the page (the
    convoy chart), and the framework has no switch between measures or views - the running total has a chart of its
    own, right after (below). Built once a page from what the casualties already read; BlackICE's 1952 War of German Aggression
    (`wiki://war/5`) built in 3,001 ms on a fresh record and 1,019 ms again, where 2,931 and 1,007 before it. Checked on
    the two saves (`savecheck.md`): every war of BlackICE's 1952 game with a chart, and every one of the base game's
    1942, its sums the infobox's - war 5 28,341,818 | 15,562,255 men, 148 months from September 1939 to December 1951,
    the worst 921,346 (October 1939) and 837,573 (September 1942); the Winter War (`wiki://war/7`) 183,144 | 297,304 in
    five months, December 1939 to April 1940, November and May left out; the base game's war 5 160,505 | 184,406 in 28.
  - **Casualties to date** (`CWikiWarLossChart.ToDate`, 7 December 2026): right after the casualties by month, its own
    heading, "Men lost to date" over it and its own [?]; the same lines, colours, names and months, and none where that
    chart has none. Each point is the men the side had lost from the war's start to the month's end: its exact strength
    so far made men once - the running total the chart by month takes its months from, never their men added - so a
    point is the months' figures summed to it and **the last is the page's total, to the man**. A third line, **Both
    sides**, is the two sides together: their exact strength so far made men once, so its last point is the casualties
    table's "Both sides" row (a man more than the two sides' figures added, at times, as that row is). Each line's last point
    is labelled with its exact figure, the line's highest being the same point (a highest held to the end is the last's
    figure, labelled once - section 5b); every month answers on hover with each side's total and the month's men
    ("Axis: 1,540,493 by the month's end (921,346 in the month)"). Checked on BlackICE's 1952 save (`savecheck.md`):
    every war with a chart (1-5, 7-10, 12) ended on its infobox's two figures - war 5 28,341,818 | 15,562,255, the
    Winter War 183,144 | 297,304; war 5's page 2,941 ms on a fresh record.
- **Campaign**: dates, **location** (since 7 December 2026, `CWikiCampaignPage.Location`, an encyclopedia's required
  field: the regions of its battles' provinces, as a province's infobox names its region, holding a fifth of its battles
  or more, most first and three at most - else the one of most - then the country whose land it was as the war began,
  "Southern France, France", "Western Russia and Central Western Russia, Soviet Union", a civil war's two; a region named
  as that country left out; with neither, its continent), **result** (below), battles (a link to their list), belligerents - every country of its battles' camps by the war's side each was on
  as it opened, those of a battle still being fought with them, each side led by its leader in the campaign (section 2) -
  foremost commanders (each side's three of its countries, ranked as a battle's
  are over all the campaign's engagements, `CWikiBattleCommanders`, since 7 December 2026; until then by the engagements
  the game named each a side's leader in, of any service: BlackICE's 1952 Italian campaign (Gioia Tauro),
  `wiki://campaign/37248`, read Snejdarek, von Sponeck H. and Meindl against Baer, Bragdon and Stayer, and reads Scheller
  W., von Sponeck H. and Fehn G. against Prentiss, Stayer and Baer), strength at its start and each side's at its most
  (below), losses (a battle still being
  fought, what it has cost so far). **Its map** at the infobox's top (6 December 2026): drawn at the very hour of the
  month's turn of its most men of both sides together, else its strength at the start's turn (below), so that the
  map and its caption are of one day; its opening where neither counted men. Until 7 December 2026 the strength row was
  that turn's too; since then each side's most has its own date, which may be another (below). That is the scene's middle moment
  where it has one; where the turn is its opening's or its end's, whose moments are drawn at the campaign's own first or
  last hour, a moment of its own at the turn, not among the course's (`CWikiCampaignMap.Scene`'s `infobox`). One moment
  alone (`CWikiWarMap.Alone`, which `Last` now calls and which copies the scene's base layers too), in the mixed mode, a
  copy of the moment captioned plainly, "The campaign map as of 1 Feb 1945." (`CWikiCampaignMap.Infobox`,
  `WIKI_CAMPAIGN_INFOBOX_MAP` "The campaign map as of $DATE$."): the strength row beside it gives the figures, so the
  caption says nothing of men (the men written over the map are that day's); the course's strip keeps its own moments and captions. BlackICE's 1952 save, the Italian
  campaign (Gioia Tauro, `wiki://campaign/37248`): "The campaign map as of 1 Feb 1945.", 4,612,402 and 2,150,716 on it.
  Until 6 December 2026 the opening's or the end's moment itself was shown where the turn was theirs, so the caption gave
  that moment's day over the turn's figures: the base game's 1942 campaign 1 "as of 7 Jan 1936" above "Strength (at
  most, 1 Feb 1936)", now "as of 1 Feb 1936.", 119,980 | 59,759 on it as in the row. A campaign whose busiest turn
  counted no men has no middle moment (until then it had one, "With the most men", of nobody). The lead: between whom ("on one
  side ... on the other" for a coalition), of which war, how many battles, who opened it with which; then **how it
  ended, in a sentence of its own** (6 December 2026): "It ended on 11 April 1940 with the Second Battle of Utrecht, a
  German victory." (`WIKI_CAMPAIGN_LEAD_ENDED`), "It ended on D with the B." with no victor (`_ENDED_DRAWN`), "It ended
  on D, when that battle ended in a X victory." where the opening battle was the last to end (`_ENDED_SAME`), "It ended
  on D, when that battle ended." (`_ENDED_SAME_DRAWN`) - the battle that ended last, its victor and grade as its own
  page words them; nothing more for a campaign of one battle; ", and it is still being fought" for one still fought.
  An invasion's lead ends on its country's surrender (7 December 2026, `WIKI_CAMPAIGN_LEAD_SURRENDERED` "$COUNTRY$
  surrendered on $DATE$."): the base game's 1942 save's "... It ended on 4 October 1939 with the First Battle of
  Maloryta, a German victory. Poland surrendered on 4 October 1939."
  The finished lead's key is `WIKI_CAMPAIGN_LEAD_OVER` (no `$CLOSED$`); `WIKI_CAMPAIGN_LEAD`,
  `WIKI_CAMPAIGN_LEAD_CLOSED(_DRAWN)` and `WIKI_CAMPAIGN_LEAD_CLOSED_SAME(_DRAWN)` are gone. From 5 December 2026 until
  then the close was a clause of the lead's sentence, "and the Battle of Vitteaux, a victory for the Axis, closed it on
  7 March 1940". Its
  **course**: where and when it opened, its bloodiest battle, each side's battles won; its major battles and encirclements as
  the war's - a pocket formed in the month after its last battle is its, "soon after the campaign's last battle"; each
  country's losses a side at a time, as the war's; statistics - the men each side fielded about its battles month by
  month (*Men in the field*, section 2), each country while it was in the war (a chart), its five bloodiest battles on
  land of ninety days or fewer shaded on it (section 5b). Under its course, **its maps** (`CWikiCampaignMap`, section
  5a): the land about its battles as it opened, at the month's turn of its most men of both sides together (the
  infobox map's) and as it ended (or stands), each side's men written large over its land.
  - **Its result** (7 December 2026, `CWikiCampaignResult`), after its location as a battle's is, "Result"
    (`WIKI_INFO_RESULT`) - an encyclopedia's campaign infobox's "German victory; Poland surrendered", "Allied victory",
    "Inconclusive", "Ongoing". The first that holds, of:
    1. **closed by its land's country surrendering** (an invasion, section 2): the other side's victory - the side the
       invaded country was not on at its surrender's hour - then "; Poland surrendered"
       (`WIKI_CAMPAIGN_RESULT_SURRENDERED` "$RESULT$; $COUNTRY$ surrendered", the country as running text names it).
       Before "Ongoing": the surrender closed it to any new battle, and one of its battles still in its lull changes
       nothing of that (the base game's 1942 Invasion of Iraq, dated "12 Oct 1941 – present");
    2. **still being fought** (a battle of it not over): "Ongoing" (`WIKI_ONGOING_CAP`, the battle's);
    3. **opened within 60 days of a record that began at a load** (`BeganLate`, `CWikiCampaignGrouping.GapHours`): no
       row - it may have been fought before the record, and who held its ground as it opened is not known;
    4. **judged by the ground**: of the land provinces its battles were fought in, each once, a province is **taken** by
       a side where its holder's side at the end is that side and not its holder's side the hour before the campaign
       opened. Holders are `province_controller`'s (`CWikiPocketMap.HolderAt`, as its maps shade them, not
       `province_owner`, which a war seldom changes before its peace), each on the side it was on at the hour while in
       the war (`WarSpans`, `InWarAt`: a country invaded as the campaign opened is on its side the hour before, as on
       its maps). The end is two days after its last battle ended - as a battle's victor is read by the ground taken
       during it or two days after, the attackers' units moving in - and no later than the hour before the war ended,
       its countries leaving it as it ends (without that the base game's 1942 Finnish campaign, its war over within
       two days of its last battle, read none of its 31 provinces taken by either side, where it reads 26 by the Soviet
       Union's). A side that took **more than the other by a quarter of the provinces
       fought over, and by two at least** (`ClearShare`, `ClearLeast`), won: "German victory"; else "Inconclusive"
       (`WIKI_INCONCLUSIVE`, the battle's). Behind a "[?]", the figures and the rule (`WIKI_NOTE_CAMPAIGN_RESULT`):
       "Judged by the ground: of the 43 provinces its battles were fought in, the Axis' side took none and the Allies' side
       12 between its opening and two days after its last battle ended. A side wins where it took more than the other
       by a quarter of them, and by two at least; else the campaign is inconclusive." - "... and the war's end" where it
       was read at the war's last hour (`WIKI_CAMPAIGN_RESULT_UNTIL_WAR`), "... and now" where its last battle ended
       less than two days before (`_UNTIL_NOW`; `WIKI_CAMPAIGN_RESULT_UNTIL` the first).

    The winning side is named as a battle's camp is (`CWikiCampName.Pair`, its belligerents' columns against each
    other) at the hour the result was settled - its surrender, else its end - its victory ungraded as a battle's result
    line words one (`WIKI_VICTORY` "$ADJ$ victory", a faction with no adjective by its name in the adjective's place,
    `CWikiCamp.Victor`: "Allies victory", "Axis victory"; until 8 December 2026 `WIKI_VICTORY_NOUN` "Victory for the
    Allies"); a civil war's two sides of one adjective by their countries' names, as its
    battles are ("Nationalist Spain victory"). **The quarter**: on the two saves a side's net take of the provinces
    fought over is most often near none or most of them - 598 of 894, 26 of 31, 49 of 50, none of 15 - and a
    quarter keeps a front that swayed back and forth over a year inconclusive (BlackICE's Soviet campaign (1942–1943),
    94 and 20 of 525) while a landing that held its foothold wins (its Italian campaign (1942–1943), none and 12 of
    43); **two at least**, as one province is never clearly more - on a field of three or four a campaign of ten battles
    over one town would be a victory. **A "Territorial changes" row is not given**: the figures are of the provinces its
    battles were fought in, not of all the land that changed hands about it, and "Germany took 34 provinces" would read
    as the whole; they stand behind the "[?]" as what they are.
    **The war's "Won" column** (`CWikiWarPage.AddCampaigns`) decides no campaign's winner: it is each side's battles won
    in the campaign, by a battle's victor's camp, the same count as the campaign's course ("The Axis' side won 49 of its
    battles and the Allies' side 55"), and stays so - a count of battles beside a result of ground, two figures an
    encyclopedia gives apart, and a campaign may be won on the ground by the side that won fewer of its battles.
  - **Its strength row is a battle's** (7 December 2026): headed "Strength" (`WIKI_INFO_STRENGTH`), a side a cell,
    "528,224 men at the start" (`WIKI_N_MEN_AT_START`) and below it, where larger, the side's **own** most with its own
    date, "582,835 men at most (1 Jan 1950)" (`WIKI_N_MEN_AT_MOST_ON`, "$N$ men at most ($DATE$)") - the battle's
    cell, `CWikiBattlePage.Strength`, given the hour of the most; no "[?]", as the battle's has none. The start is the
    turn below (`Fielded`'s `Start`); each side's most the month's turn of that side's most men from its opening to its
    end (today, while it is fought), the earlier of two as many, a turn of none never (`CWikiCampaignMap.Peak` with a
    side, `Fielded`'s `Most`) - never the other side's turn, nor both together's. A side with nobody about it at the start
    - an invader still at sea - has no start line, only its most, on a campaign and a battle alike. No row where there is no start turn, where neither side counted men
    at it or after it, or where the Wiki has no map. Until then the row was one date for both sides,
    "Strength (at most, 1 Jul 1950)", the turn of both together's most - on BlackICE's 1952 Invasion of Italy
    (`wiki://campaign/176686`) the day after Italy's surrender, "0 men | 2,665,263 men"; now "528,224 men at the start,
    582,835 men at most (1 Jan 1950) | 1,778,810 men at the start, 2,665,263 men at most (1 Jul 1950)", its map still "as
    of 1 Jul 1950". `WIKI_INFO_STRENGTH_AT_MOST_ON` and `WIKI_INFO_STRENGTH_AT_START_ON` are gone.
  - **Its men are counted as its maps count them** (5 December 2026): *Strength (at start)* and *Men in the field* take
    at each month's turn the land units in the provinces of all its land battles and beside them, each holder on the
    side it was on at the turn while it was in the war (`CWikiRecord.WarSpans`, `InWarAt`), from a month and a day
    before its opening to as long after its end. Until 6 December 2026 the strength row named the turn it was counted at, "Strength (at
    start, 1 Apr 1942)" (`WIKI_INFO_STRENGTH_AT_START_ON`): the last month's turn at or before its opening, if within a
    month and a day of it; else the first turn after its opening, if that is not after its end (or today, while it is
    fought) - never the nearer turn after it, which for a campaign opened late in a month counted the men after it had
    ended, until 5 December 2026 (`CWikiMapMen.Opening`). **From 6 to 7 December 2026 the row was the campaign's peak**,
    "Strength (at most, 1 Feb 1945)" (`WIKI_INFO_STRENGTH_AT_MOST_ON`, "Strength (at most, $DATE$)"): both sides' men at
    the month's turn of the most men of both together from its opening to its end (today, while it is fought), the
    earlier of two as many (`CWikiCampaignMap.Peak`, which `Fielded` returns), counted in its whole area as above; a
    turn before it opened or after it ended is never the peak. A campaign fought between two months' turns, with no
    turn in its span that counted men, kept the row at its start as above, and none where that turn had none.
    BlackICE's 1952 Italian campaign: "Strength (at most, 1 Feb 1945)" 2,150,716 | 4,612,402 men, where "at start, 1 Mar
    1942" gave 319,714 | 46; on the base game's 1942 save every one of 20 campaigns has a peak row within its dates,
    7325, still fought, "at most, 1 Nov 1941". **The map's moment of most men is that turn of both together**, chosen by the men of
    the whole area, not of the part the map shows (`Scene` counts both); where the map shows part of its ground the
    moment's figures are still those on it ("... on this map and beside them then"). Until then a campaign drawn about
    part of its ground could show its map on one date and its strength on another (the base game's 1942 campaign 1474:
    the map 1 March 1940, now 1 January 1940 as the row). Its first map ("As it opened") counts the start's turn; its last
    ("As it ended") the turn nearest its end. There is no row where that turn counts no men, where there is
    no such turn, or where the Wiki has no map; the chart is drawn only with two turns or more and some men. Its hint
    (`WIKI_NOTE_FIELDED_AREA`): "On the first of each month, the men of each side's land units in the provinces of the
    campaign's battles and beside them, each country counted on its side while it was in the war." One difference from
    the map: the page counts about **all** its land battles' provinces, and a map drawn about its main stretches alone
    ("on this map", partial) counts about those - the vanilla 1942 save's Chinese campaign (`wiki://campaign/62`) has
    11,243 | 205,326 men at the start on the page and 8,995 | 205,326 on its map, captioned "on this map". Until then
    it counted every land unit whose theatre was one of its battles' (section 2).
  - **Its encirclements are those of its area** (5 December 2026): a pocket counts where its own province, or any
    province the record wrote for it at any stage (`pocket_province`), is among its battles' provinces or beside them
    (`CWikiCampaignMap.Area`; with no map, its battles' provinces alone). The list's hint says so
    (`WIKI_NOTE_CAMPAIGN_POCKETS`: "The pockets of the campaign's countries formed while it was fought or in the month
    after it, with a province in the provinces of its battles or beside them."). `CWikiPocketPage.AddPockets` takes an
    optional `where` and `hint`; a war's page lists every pocket, as before. On the BlackICE 1952 save's Italian
    campaign the Egyptian (El Uqsur, Bawiti) and Somali (Zeila) pockets are gone from its list.
  - Since campaigns are grouped by place (7 December 2026, section 2), the area is one front's: BlackICE's 1952 Italian
    campaign of 1942–1943 (`wiki://campaign/37137`, which `37248` opens) peaks at 1,198,724 | 2,368,953 men on 1 August
    1943, its map's day (its strength row since 7 December 2026: "223,795 men at the start, 1,311,696 men at most (1 Oct
    1942) | 0 men at the start, 2,369,442 men at most (1 Oct 1943)") and lists two pockets, both at Ovada; the "Italian campaign (Gioia Tauro)" of 1942-1949 it was part of read
    2,150,716 | 4,612,402 on 1 February 1945 about Italy, Brittany and the Netherlands together. `CWikiPocketPage.Area`
    and `InArea` are the rule, which an encirclement's page asks too (*Encirclement*).
  - **Its battles at sea** (7 December 2026; section 2, *Campaigns at sea*), where it has any: a row of their own under
    its battles, "Battles at sea" (`WIKI_INFO_BATTLES_AT_SEA`), its battles on land counted alone above it; its losses
    gain each side's warships sunk in them, "457,328 men, 2 warships sunk" (`WIKI_N_WARSHIPS_SUNK`, in figures as an
    infobox gives them; "two" until 8 December 2026), only where any
    were; a section "Naval battles" (`WIKI_SECTION_NAVAL_BATTLES`) after its major battles, every one with its dates,
    victor and warships sunk, ten shown before "Show all", behind a "[?]" the rule that joined them; its box at the foot
    split into rows "Land" and "Naval" (`WIKI_NAV_LAND`, `WIKI_NAV_NAVAL`), as the encyclopedia's Guadalcanal box is,
    each capped on its own - the naval row by warships sunk, as the land row by men - so that the land's cap does not
    drop them all; its list of battles and its history hold both, and "all N battles" counts both. Every other figure -
    dates, strength, men, result, map, pockets - stays its battles' on land. **Its divisions lost at sea** (7 December
    2026) are counted as a campaign at sea's are (below, `CWikiCampaignResult.LostAtSea`), over all its battles - a
    landing's assault from the sea on its land too - a line of its losses where any were, "1,593,021 men, 1 division
    lost at sea, 11 warships sunk" (BlackICE's 1952 Italian campaign (1944–1945), `wiki://campaign/74799`, the Battle of
    Trieste), and a column of its casualties table (`WIKI_COL_DIVISIONS_LOST_AT_SEA`).
  - **Its sides are named by one rule** (7 December 2026, `CWikiCampaignSides`), a campaign at sea's too: a side of more
    than one country by its faction where every country of it was in that faction at the hour its result was settled and
    none of the other side's was (`CWikiCampName.Faction`), as its Result names the winner - else by its leader in the
    campaign; a side of one country by the country. In running text "the Axis' side", "Italy's side", "Greece" (its
    course's "won N of its battles", a campaign at sea's end, the Result's "[?]"); in a chart's legend, a map's key and
    the casualties table's side total "Axis", "Italy and allies", "Greece". Until then every campaign named its sides by
    their leaders - "Italy's side took none and the USA's side 12" beside "Victory for the Axis", a legend "Italy's side"
    - where its war's page (`CWikiBelligerents`) already named them by faction. BlackICE's 1952 Invasion of Greece
    (`wiki://campaign/17282`): "The Axis' side won 48 of its battles and Greece's side six", its map's key "Axis · Greece
    and allies · Others"; the base game's Invasion of Poland "The Axis' side won 103 of its battles and Poland two".
  - **The band over its losses says what they are** (7 December 2026, `CWikiLossesHeading`), a battle's and a war's
    alike: "Casualties and losses" (`WIKI_INFO_CASUALTIES`) where they give men - lost on land, or divisions lost at sea -
    and ships, convoy ships or air strength; "Casualties" (`WIKI_INFO_CASUALTIES_ONLY`) for men alone; "Losses"
    (`WIKI_INFO_LOSSES`) for no men. A campaign on land gives its men always, so it reads "Casualties" unless a warship
    was sunk in its battles at sea; a campaign at sea gives its warships always, so it reads "Losses" unless it lost a
    division at sea. A battle by its lines as shown: men where it was fought on land or an army's unit lost in it; the
    rest where a ship was sunk, a fleet damaged or air strength lost by a whole point - or where it gives no men at all -
    so a land battle that only its men fought reads "Casualties", a naval battle "Losses", a land battle with air
    strength lost "Casualties and losses". A war's by the lines its box gives: men, warships, convoy ships. Until then
    every one read "Casualties and losses". BlackICE's 1952 save: of its campaigns 120 "Casualties", 19 "Casualties and
    losses", 62 "Losses"; the base game's 1942 save 24, one and 17.
- **Campaign at sea** (7 December 2026, `CWikiSeaCampaignPage`; section 2): its **map** in the infobox
  (`CWikiSeaCampaignMap`, section 5a); date; **location**, the sea region it is named after, else the zones holding a
  fifth of its battles or more, three at most, each a link; **result**; its battles (a link to their list) and the
  convoy attacks counted in it, "Convoy attacks" (`WIKI_INFO_CONVOY_ATTACKS`; the record's convoy raids, `convoy_raid`;
  until 8 December 2026 "Convoy raids", `WIKI_INFO_CONVOY_RAIDS`); belligerents - the countries of its battles' camps, each by its
  side as it opened, led as a campaign on land's (a country that only lost convoy ships to its raids is in its losses,
  not among those who fought it); foremost commanders, ranked over its engagements as a battle's are - its admirals,
  and its airmen for air attacks on shipping (`CWikiRecord.LeaderFits`); **no strength row**, as an encyclopedia's
  campaign at sea leaves it empty; losses a side a cell, in figures (section 4, *Numbers*), "109 warships sunk", "8
  warships sunk", "324 convoy ships lost" where any convoy was, "1,129 air strength lost" where any was, "2 divisions lost
  at sea" where any was (`WIKI_N_WARSHIPS_SUNK`, `WIKI_N_CONVOY_SHIPS_LOST`, `WIKI_N_AIR_STRENGTH_LOST` - "lost" as its
  table's column says, and never turned into aircraft, which the game does not count; `WIKI_N_DIVISIONS_LOST_AT_SEA`, a
  link to the list of divisions lost at sea where the side lost any; until 8 December 2026 `WIKI_N_AIR_STRENGTH` "1,129
  air strength", and counts to ten in words, "eight warships sunk"), each side's countries' together, each country on
  the side it was on as the campaign opened.
  **Its own war's fighting, one side rule** (9 December 2026, `CWikiCampaignResult.Own`, `SideOf`): a battle can hold
  engagements of two wars, and is placed in each war's campaigns by its own (section 2); every figure of a campaign -
  its result, its lead's end, its infobox's losses, its casualties table, its battles table and costliest battle, its
  row of its war's campaigns at sea, a campaign on land's warships and divisions lost at sea - counts its battles'
  engagements **of its war alone**, each country on the side it was on as the campaign opened (the side it first joined,
  for one that joined after), as its belligerents are listed. Until then its result, its war's "Warships sunk" column,
  its battles table and its divisions lost at sea walked every engagement of its battles, another war's too, each
  country by its side as each engagement began, while its infobox and casualties counted its own war's: on BlackICE's
  1952 save seven of 64 campaigns at sea contradicted themselves - the 1943-1944 Mediterranean (`wiki://campaign/59852`)
  "of the 87 sunk, the Axis' side sank 69 and the Allies' side 18" over an infobox of 18 and 68 - and now all seven read
  the same figures in every place (59852: 68 and 18 in its result, lead, infobox, casualties and war's page; 24664: 40
  and 24; 78795: 227 and 6; 140917: 72 and 9; 89788: 13 and none; 113194: 32 and none; 131548: 6 and none). A warship
  of a country on **neither side** sunk in its own war's engagements - one not in the war, fighting beside a side - is
  in its battles' counts and neither side's, and its result's "[?]" tells it, "Besides, one warship was sunk of
  countries on neither side of the war, counted for neither." (`WIKI_NOTE_CAMPAIGN_RESULT_SEA_NEITHER`), so that the
  figures add up: 59852's battles table sums to 87 for its 86 of the two sides. A battle of the table fought in two
  wars at once puts a note under it (`WIKI_NOTE_CAMPAIGN_BATTLES_TWO_WARS`), and the costliest battle, where it is one,
  reads "in which 30 warships were sunk in the war's own fighting" (`WIKI_CAMPAIGN_COSTLIEST_AT_SEA_OF_WAR`).
  **Divisions lost at sea** (7 December 2026; `CWikiCampaignResult.LostAtSea`): the divisions of that list
  (`CWikiSeaAirLists.AtSea`) whose engagement - the record's own for the division, else the one its carrier lost its last
  ship in (`CWikiFallen`) - is one of the campaign's battles'. **Exact and nothing more**: a division the record ties to
  no engagement is counted in no campaign, never placed by its sea zone and hour, which would put it in a campaign it was
  not lost in; and no men are given for them, the game keeping no men aboard a ship (the list's own note). BlackICE's 1952
  save: 32 lost at sea, 15 in campaigns, eight tied to no engagement - the 1940-1941 Mediterranean "1 division lost at
  sea | 2 divisions lost at sea"; the base game's 1942 save: two, one in a campaign (`wiki://campaign/1521`, "Naval
  campaign off France and the United Kingdom", "1 division lost at sea" on the United Kingdom's side). The lead
  (`WIKI_SEA_CAMPAIGN_LEAD_OVER`, `_GOING`): "The Mediterranean Sea campaign (1940–1941) was fought at sea 12 June 1940 –
  19 June 1941, in the Mediterranean Sea, between Italy, Bulgaria and Romania on one side and the United Kingdom, Greece,
  ... on the other, part of the War of German Aggression. It comprised 424 battles at sea, and 3,791 convoy attacks are
  counted in it." (`WIKI_N_CONVOY_ATTACKS_ARE`, the verb with its count - "one convoy attack is"; until 8 December 2026
  `WIKI_N_CONVOY_RAIDS` "convoy raids", and "one convoy raid are") and how it ended - "It ended in an Italian victory,
  Italy having sunk three warships for none of its own.", "It ended in an Axis victory, the Axis' side having sunk 24
  warships for 10 of its own." (`WIKI_SEA_CAMPAIGN_ENDED_WON`, its victory worded mid-sentence as a battle's lead words
  one, `WIKI_VICTORY_MID`: until 7 December 2026 "a Victory for the Axis", until 8 December "a victory for the Axis",
  `_MID_NOUN`), "It ended inconclusively, the Axis' side having lost 109 warships and the United
  Kingdom's side 74." (`_ENDED_DRAWN`), "... with no warship sunk." (`_ENDED_NONE`; "... with no warship of either side
  sunk." where one of a country on neither side was, `_ENDED_NONE_OF_SIDES`, 9 December 2026). Its course: where and when it opened
  and with which battle, its costliest battle by warships sunk, each side's battles won; its **battles**, every one in a
  table with dates, victor and warships sunk, 25 shown before "Show all"; each country's losses a side at a time -
  warships sunk, convoy ships lost, air strength lost, divisions lost at sea - every country that lost any; its box and
  its war's.
  - **Its result** (`CWikiCampaignResult.Judge`, `EWikiCampaignResult.Sunk`): "Ongoing" while a battle of it is fought;
    else by the **warships sunk** in its battles (`ship_sunk`, in their engagements of its war, each by the side its
    owner was on as the campaign opened; `CWikiCampaignResult.ShipsLost`; until 9 December 2026 every engagement of its
    battles, by the side as each began - above): the side that sank more than the other **by a quarter of all sunk, and by
    two at least** - the land's clear margin - won, "Italian victory", "Allies victory", named as a campaign on
    land's winner is; else "Inconclusive". Behind a "[?]" the figures and the rule (`WIKI_NOTE_CAMPAIGN_RESULT_SEA`,
    "... Convoy ships lost to convoy attacks are not counted."; until 8 December 2026 "lost to raids"); where no warship
    of either side was sunk, "Judged by the warships sunk in its battles, and no warship of either side was sunk in
    them. ..." (`WIKI_NOTE_CAMPAIGN_RESULT_SEA_NONE`, 9 December 2026; until then "of the none sunk, the Spanish Republic
    sank none ...", BlackICE's 1952 `wiki://campaign/67960`).
    **Convoy ships are told and decide nothing**: raids sink far more of them than battles sink warships - BlackICE's
    1940-1941 Mediterranean 324 and 1,481 against 109 and 74 - and counting them would make nearly every campaign at
    sea the raiders' victory, where the encyclopedia's Atlantic is the Allies' for all its 3,500 merchant ships lost.
    No ground is read and no surrender closes one. Its men, strength, pockets and charts of men are a campaign on land's
    alone; a campaign at sea has none.
- **List of battles**: every battle of a war or a campaign, how many in all and between which days; the infobox its
  battles - "26 (all on land)" for one kind, else a line a kind - engagements and men lost on land. A sortable table a
  kind ("Land battles (1,017)", 25 rows shown): battle, began, days, attacker, defender and victor as flags, and what it
  cost in its kind's terms - men on land and under ground attack, ships sunk at sea and in attacks on shipping, air
  strength in the air and in bombing raids. How engagements make a battle is a paragraph of its own under the lead (a
  section with no heading, `WIKI_BATTLES_GROUPED`, 6 December 2026), the rule whole: "Engagements are grouped together
  in one battle when they take place in one place and no more than one week apart (one month for cities, in a battle's
  first 90 days); a battle on land ends where its ground changes hands." - as `CWikiRecord` groups them (section 2): one
  place and one kind of combat; the next engagement begun no more than `SameBattleHours` (7 days) after the last there
  ended; `SameCityBattleHours` (30 days) at a city - victory points or urban terrain, `IsCity` - for land battles only,
  while within the battle's `LongBattleHours` (90 days); and a land battle ends where its province's control changed
  between two engagements. The words it replaced (`WIKI_BATTLES_COUNTED`, gone) gave the week and the month and not the
  90 days nor the change of hands; the lead's `WIKI_BATTLES_LEAD_EVERY` and `_GOING` lost their trailing space.
- **Battle**: at the top of the infobox, for a battle on land, **its map**, where an encyclopedia's battle has its picture
  (`CWikiPage.InfoboxMap`, `CWikiBattleMap`, section 5a): a close-up of its province, the counters of its engagement of
  the most land units where each stood as that engagement began (until 6 December 2026 always its first's), an arrow
  from every attack of the battle - from the sea off the coast where a landing's attackers stood aboard their fleet
  (9 December 2026) - captioned by that engagement's day alone. Then the infobox in an
  encyclopedia's order - part of which campaign of which war, date, location, result,
  territorial changes, terrain by its name alone ("Hills"; until 2026-12-04 with its effect on attack and defence,
  "Hills (attack −15%, defence +20%)", out of place there: the analysis tells what the ground
  did), victory points, weather in sentence case, the
  temperature at the first attack and its range over the engagements - then belligerents, commanders (three a camp, the
  most involved first: *Its commanders*, section 2), strength on land
  (below), losses - under a side's figures, where it lost five ships or fewer there, a line naming them, each a link
  (`CWikiShipwrecksPage.NamedAtMost`; a convoy's ship, which has no page, by its name alone: `wiki://battle/64813`'s
  "one ship" and under it "Gneisenau (BB)", 6 December 2026) - and its campaign's battles about it (two before, two
  after) with this one bold and a link to them all - a battle at sea of a campaign on land among that campaign's battles
  at sea, as its box lists them apart (7 December 2026); a battle at sea's "Part of" and box name its campaign, on land
  or at sea, where it has one (section 2, *Campaigns at sea*), its war's alone where it has none. Each
  camp is named by one word (`CWikiCampName`): a country alone by its adjective ("German"); several, every one of them in
  one faction as the battle began - by the record's faction changes, as a war's sides are named (`CWikiWarSide.FactionAt`;
  for a country the record never saw change, the game's faction now) - by that faction, its `_ADJ` where the game's
  localisation has one ("Axis"), else by its name with every sentence naming the camps phrased around names, each its
  own `_NOUN` key - "The attack by the Allies opened with", "troops of Ethiopia", a
  heading "Allies" beside "Ethiopia", "The Allies' side lost" (`CWikiCamp`; "the" from `WIKI_THE_FACTION`; the owner's
  form `CWikiWords.Possessive`, every part a key: `WIKI_POSSESSIVE` "$NAME$'s", and `WIKI_POSSESSIVE_S` "$NAME$'" for a
  name ending in one of `WIKI_POSSESSIVE_S_ENDINGS`, "s" - until 5 December 2026 the ending was English's in code, and
  the minister page's and a trivia line's possessive keys took another pattern each) - unless a
  country of the other camp was in it too; else by the countries'
  adjectives each once, "German and Slovak", or for three or more the first's "German and allied" (5 December 2026:
  until then any three were "German and allied", a camp of the Axis too, and "allied" read as the Allies').
  Where both camps' are the same - a civil war's, "Chinese" and "Chinese" - by their countries' names. **A victory
  takes a faction's name where the adjective stands** (8 December 2026, `CWikiCamp.Victor`), as an encyclopedia words
  one: "Axis victory", "Decisive Axis victory", "Pyrrhic Allies victory", "an Axis victory" mid-sentence, under the
  adjective's own keys (`WIKI_VICTORY`, `_PYRRHIC`, `_DECISIVE`, `_CLOSE` and their `_MID`); until then "Decisive victory
  for the Allies", `WIKI_VICTORY_NOUN` and its graded and `_MID` kin, which are gone. The lead's first
  paragraph names the campaign before the war, linked, as the infobox does: "..., part of the Polish campaign (Piotrkow)
  of the War of German Aggression." (6 December 2026). The lead says the
  victory with the infobox's grade, lower-cased within the sentence where it is not Pyrrhic: "It ended in a decisive
  Axis victory." (`CWikiBattleGrade.Phrase`), as do the main page's featured battle, a paper's brief and a namesake's
  line on a disambiguation page. **One rule on every page** (`CWikiCampName.OfBattle`): at the battle's first hour,
  each camp against the other, so that the two are never named by one faction - the battle's page and its opposing
  forces, its map's key, the main page, a campaign's lead, a disambiguation line, and a paper's stories and briefs
  (until 5 December 2026 a paper named a side at its issue's last hour and against nothing: a country that joined the
  Axis in between made the battle's page's "German and Hungarian" the paper's "Axis", and two camps all of the Axis were
  both "Axis"). The ships a paper tells sunk are named by their owners alone, by the same rule at the battle's first
  hour, against the whole other camp. Background (the ground, the weather of the first attack or clash, the forces -
  each side's "under" its commander in the first engagement - by the infobox's rule over that engagement alone, since 7
  December 2026, where it was the leader the game named as it ended, so none for a side that had fallen back - none
  named where none of its units there had a leader, not the one most involved over the battle);
  the battle told in words - soldiers attack positions, ships engage fleets, aircraft engage aircraft or attack troops,
  shipping, installations - the side that attacked before "they", and a run of engagements in which the same side
  attacked to the same end one sentence ("On 30 October, 15 and 25 November they attacked again and prevailed each
  time"), three days or more one after another as a span ("On 19 November – 7 December, 9–19 and 21–31 December they
  struck again"; a span across months names both, "28 September – 3 October, 5 and 7 October", where a long air attack had named forty days one by one - the maintainer's, 2026-12-03) and more than
  ten in more than ten runs counted ("On 95 days from 10 October 1940 to 28 December 1941 they struck again"), more
  than six such sentences' middle summed up; aftermath - who held the ground (the victors' where they took it in the two
  days after the battle ended, though it was lost again within them; else whoever held it as it ended), the next battle there, the
  campaign's next battle begun after this one ended, else "Meanwhile" the next begun while it was fought; statistics -
  for a battle of more than one engagement each engagement's attacker, victor, conditions (night, rain or snow, frozen
  ground or mud) and losses as figures in the battle's terms, and each side's order of battle (its country only for a
  coalition) with what each unit lost - men for an army's, strength for a wing or a fleet, a dash for nothing - and its
  engagements where there were several; a battle at sea's is its ships (below). **See also** (`CWikiVersusLinks`, 6 December 2026), at the end of the main
  text: the lists of battles between each country of one camp and each of the other (one in both camps left out), in
  the belligerents' order, at most four; then between its leading commanders (*Lists of two's battles*, below).
- **A battle at sea's ships** (`CWikiBattleShips`, `CWikiNavalOrderOfBattle`, 7 December 2026), as an encyclopedia's
  naval battle - the Denmark Strait, Cape Matapan, the Java Sea - lists each ship by type and name with its fate. Its
  order of battle is a table a camp, a ship a row: the ship (a link to its page; a convoy's, which has none, by name),
  its type as the game names it (`w.Game`, an untranslated key raw), its fleet, its country for a coalition, **strength
  lost** and **organisation lost** - what the battle's fire took off it, "23.4 of 100" of what it had as it was first
  engaged, whole points where whole, a tenth else, "<0.1" for less, a dash for nothing - its engagements where there
  were several, and its **fate**: "Sunk by Nashi" (the ship `ship_sunk` names, else "Sunk"), else "Damaged" where the
  battle took strength off it or "Undamaged", and how it came out - "retreated" where its fleet left before the end or
  its side lost (a beaten side falls back as the battle is concluded), "held the field" where its side won with it still
  there, "still engaged" in an engagement being fought, "left its fleet" where it was gone from its fleet afloat and
  not sunk by then; nothing for a battle broken off. Over several engagements its figures are summed, its start the
  first, its fate sunk where any sank it, else the last's. Ships by fleet in the table's order of fleets (most lost
  first), capital ships first, then by number. From the record's `battle_ship` rows (`playthrough.md`, section 3); an
  engagement being fought from the record's open ships beside the rows of fleets that have left it - none as of a past
  day, its fleets' figures given as theirs are, "–"; **one the record kept no ships of** - before 2026-12-07, or
  open in a save from before - made of its fleets: the ships each held as its `battle_unit` row was written (as it left or
  the battle ended - `CWikiRecord.UnitOfBrigadeAt`, made by then and not yet gone) and those of it sunk in it
  (`ship_sunk.battle`); sunk and by whom as the record says, "Damaged" only where `ship_hit` saw an enemy's fire take
  strength off it - absent, nothing is said, as a hit by a province's guns or before `ship_hit` was kept is no row of
  it - "retreated" or "held the field" from its fleet's row's hour and the winner, and "Not recorded", greyed, in both
  figures' cells; a note under the table says so, and from when the record keeps each ship. A note says what the
  figures are and what retreated and held the field mean. Nothing guessed: a ship's damage outside the battle -
  aircraft over the same sea between rounds - is not its fire's and not in its figures. On BlackICE's game of 1952
  (`final1952`), every one of its 1,597 battles at sea made of its fleets - 25,725 ships, 683 sunk, 6,032 seen hit -
  `wiki://battle/8478`, the Action off The Bälts, HMS York and HMS Delhi against U-8, U-12 and U-6, York "Damaged; held
  the field", the U-boats "Retreated"; on the base game's 1942 save played on three months (`savecheck.md`, `wiki ...
  ships`), 30 recorded and 371 made of their fleets.
- **A unit's side in a battle is its owner's** (`CWikiRecord.UnitSide`, `UnitCamp`, 5 December 2026): where the
  engagement's `battle_country` rows put the owner on one side alone, that side, else the `battle_unit` row's own.
  Every reader of a unit's side goes through it - the order of battle, the opposing forces, the grade, the box score, the
  record book, a unit's and a ship's page, lineage and honours, the war diary, the maps, the stories and the papers. A
  record written before then may give a unit two rows in one battle, the second on the defenders' side whatever side it
  fought on (`playthrough.md`, section 3, `battle_unit`), and the order of battle, keyed by camp and unit, listed such
  an attacker again among the defenders with "–" lost: BlackICE's game of 1952, `wiki://battle/96377`, 24 Soviet units
  at the foot of the Axis table, 44 rows where 20 are the Axis' own. Read by the owner, the table has its 20 and nothing
  else moves - the headings and the rows above the same; the base game's 1942 battles 9 and 46 are the same as before.
  The countries are the record's, which a save keeps since the same day (`playthrough.md`, section 3, `battle_country`).
  **Each row's side and camp are worked out once for the whole `battle_unit` table** (`CWikiRecord.RowSides`, 5 December
  2026): one pass, an engagement's countries looked up once where its rows follow one another, each owner's side once in
  it, a side's camp once; a row added after is worked out alone. What is said is the same - every page of a crawl of 21
  on the base game's 1942 save and 14 on BlackICE's of 1952 byte for byte, once the times and the main page's "Did you
  know", drawn at random, are taken out - and the warm-up of BlackICE's 1952 save went from 3,516 to 3,364 ms, the
  commanders' record book's step from 903 to 763 ms and the units' from 220 to 184 (the fast build, the median of three).
- **A land battle's Analysis** (`CWikiBattleAnalysis`, 2026-12-04), after the aftermath: why it went as it did, from the
  record's tallies (`playthrough.md`, `battle_fire`, `battle_factor`, `battle_tactic`, `battle_day`; an engagement still
  being fought from its open tally), each camp's summed over its engagements. *Factors*: a sentence a camp - the share of
  the attack its units brought that they fired, the three factors that cut the most of it and the two that added the
  most (each a whole per cent of what was brought or more), named in our words ("the river crossing", "the night") with
  their figure, an average over the hours each applied in and said so, and the hours where it did not apply in all
  ("the night (−70%, in 6,865 of 11,482 unit-hours)"); then a table a camp, a waterfall in shots - brought by its units,
  each factor by the game's own name (`BM_RIVER_PENALTY` through localisation, raw where it has no text) in the order the
  game multiplies them in with its unit-hours, its average figure and what it changed of the attack and of the defence,
  a landing's progress where there was one, and what was fired and could be met as the total row. *Shots and the dice*:
  each camp's shots, met by defence, beyond it, hits and the dice average, and a sentence "landed 6,910 of their 55,656
  shots where the dice average 6,834, 1% more" - never "should have"; within half a per cent said so. *Tactics*: how often
  each side's choice was countered, and a table of each pick's date and both camps' tactics by their localised names,
  "(countered)" marked. *Strength by day*: two charts of three days or more - each camp's men and its brigades' average
  organisation at the start of each day of fighting and at the end. A battle of which no engagement has a tally - one
  recorded before 2026-12-04, at sea or in the air, or open in a save from before - has no section.
- **Commander**: the portrait the unit panel shows (`gfx/pictures/portraits/`), allegiance, service, rank by the game's
  own names (`LAND_RANK1`...), in service ("Since the start"; "Since 3 May 1940", the day of the record's `leader_rank`
  row from no rank, one in the record's first day counted as the start; for one not in service who has not left,
  "Enters service on 1 June 1941", the day his history first gives him a rank, `CLeader.FirstRankDate`, on which a
  day's pass puts him in service, where it is still to come, else "Not in service"; for one who left, "Until 1 June
  1942", or the span from the day he entered), skill ("6 (from 4)" where it changed), the command held now, the record
  ("94 battles: 1 won, 0 lost, 93 undecided"), the wars fought with their campaigns, traits (each a link to its
  page). His battles are
  those he led a side in and those a unit under him fought in (`battle_unit.leader`): the game names a side's
  highest-ranked leader alone, so a general whose division fought under a corps' commander would otherwise have none -
  and, since 7 December 2026, one still being fought in which the game names him a side's leader now, whose units still
  in it have no rows yet, so that every commander a battle's infobox names has the battle on his page (until then 8 of
  those the base game's 1942 save's infoboxes named and 7 of BlackICE's 1952 had not). The lead says since when he has served ("Rommel is a commander of the German army, in service since 1 January
  1939."; nothing of when for one in service from the start), that he "will enter service on" the day his history
  gives, or that he is "not in service"; then counts his battles, won, lost and "the rest undecided". **Career**
  (6 December 2026): where he held more than one command, first a table of them - unit, type, from, to (the unit's next
  leader, his next command, the unit's end or his leaving) and the battles his units fought in each; then a bulleted
  list, a step an item, in the order the steps came (in one hour: entering, command, promotion, skill, trait, leaving),
  no item with a subject: "Entered service on D, as RANK" (the original's pass gives rank 1 whatever his history names);
  for a single command only, "Commanded the UNIT at the start[, until D]" or "Took command of the UNIT on D[, until D]";
  "Promoted to RANK on D" / "Reduced to RANK on D"; "Skill rose from A to B on D" / "Skill fell ..." for each change of
  `leader_skill`, its own from and to; "Earned TRAIT on D[, in the BATTLE]" (the battle as `CWikiTraitBattle` ties it),
  the trait a link to its page; "Left service on D". Keys `WIKI_CAREER_ENTERED`, `_COMMANDED_AT_START`, `_TOOK_COMMAND`,
  `_PROMOTED`, `_REDUCED`, `_SKILL_ROSE`, `_SKILL_FELL`, `_EARNED`, `_LEFT`. Until then it was prose - one paragraph of
  promotions, skill ("Guderian's skill rose from 3 to 6: to 4 on X, 5 on Y and 6 on Z."), traits and leaving, the
  sentences naming him and saying "the commander" in turn (`CareerSubject`), with no pronoun as the record does not know
  a leader's sex; the keys `WIKI_ENTERED_SERVICE`, `WIKI_ENTERED_AND_TOOK_COMMAND`, `WIKI_COMMANDED_AT_START`,
  `WIKI_TOOK_COMMAND`, `WIKI_RANK_STEP`, `WIKI_PROMOTED`, `WIKI_DEMOTED`, `WIKI_SKILL_*_VERB`, `WIKI_SKILL_STEP(_FIRST)`,
  `WIKI_SKILL_ONCE`, `WIKI_SKILL_STEPS`, `WIKI_EARNED_TRAITS`, `WIKI_TRAIT_ON`, `WIKI_LEFT_SERVICE_ON` and
  `WIKI_THE_COMMANDER` are no longer used. The list is not capped (BlackICE's 1952 commander 6547 has 42 items). His battles in one sortable table, the latest first, as a unit's are - dates, kind (only where
  they are of more than one), side (attacking or defending), his command (only where more than one of his units
  fought, or a battle was his by leading alone), the engagements he was in, the result for his side; above it, what his
  side inflicted in his battles on land against what it lost (`CWikiRecord.LeaderInflicted`: every unit of his camp in
  the engagements he was in, `battle_unit`'s dealt and lost) - "In Rommel's battles on land, the side Rommel fought on
  cost the enemy 52,000 men and lost 31,000: it inflicted 1.7 times what it lost." In the statistics, his **record by
  circumstance** (`CWikiRecord.LeaderRecordBy`), for one with five battles decided or more - an airman's are nearly all
  undecided: three narrow tables, only the rows with battles, each with battles, won, lost and the share of those
  decided won ("Win rate"). Ground: a land battle's province's terrain, as its battle page phrases it ("On open
  plains"), most battles first. Weather: the sky most of his engagements in a battle began under - fair skies (clear
  or cloudy), rain or storm, snow or blizzard, a tie the first engagement's - and at night, on frozen ground or in mud
  (frozen first) where half of them began so, these last three not apart from the sky. Season: the season most began
  in (`CProvince.Climate`), in its order from late winter. A leader's sex is not in the record: the page names the
  leader where English would say "he" or "she".
  - **Where he fought, on a map** in the infobox under the portrait (`CWikiLeaderMap`, section 5a, 4 December 2026).
- **Politician**: the government screen's portrait, country, ideology - named, not described: a mod's ideology may be a
  noun ("National Socialism") - each post with its term ("Since the start", "3 May 1940 – present"), personality, and
  who held it before and after; the lead in one sentence, "Adolf Hitler (National Socialist) has been Germany's head of
  state since the start of the game"; a table of offices only for more than one; and the government as it stands - for
  a country annexed, as it went at the annexation - his own post in bold. His terms are his posts' lists of holders'
  (*Offices* below), so that his page and the office's never disagree.
- **Unit**: its counter's symbol as the map draws it now (`GFX_counter_` and the type of the first brigade, ship or
  group the game holds in it - `CWikiRecord.CounterTypeNow`; for a unit gone, the first the record last told in it;
  until 3 December 2026 the first ever made in it, so a close air support wing was drawn as the interceptors it began
  with), country - its last owner - type, a fleet's or a wing's make-up now after it as the order of battle gives it
  ("Fleet (Convoy Raider ×3)", "Air wing (Close Air Support ×2)", three types at most), active ("Since the start",
  "6 December 1940 – present", or a span; a unit made in the record's first day was in service at the start), fate only
  for one gone ("Merged into the 55th L-SS Navy, 2 September 1947" where the record names the unit its brigades went
  to in the hour it went, as the order of battle does - `CWikiRecord.MergedInto`), headquarters (`CWikiRecord.ParentOf`:
  the last it was moved under, none where it was last detached, else the one it was made under - until 3 December 2026
  only a move was read, so a unit still under the headquarters it was made under had none), commanders (three, then
  "+N"); its record as a commander's ("Record: 15 battles: 1 won, 0 lost, 14 undecided", by its camp in each) and the
  wars its battles were fought in, a line each; warships sunk, convoy ships sunk and provinces taken, each where any.
  History told - what served in it ("made up of" what it was made with in its first day; where a brigade was made in it
  later or moved in, "over its service held" - until 3 December 2026 every brigade ever made in it counted as its
  make-up): since 6 December 2026, two brigades or more (groups for a wing) a bulleted list after "..., made up of N
  brigades:" or "and over its service held N brigades:", each "OWN NAME (TYPE)" - the name `brigade_created` told, its
  colour codes taken out, the type's localised name, a key the game does not localise shown raw; the type alone where it
  has no name, the name alone where the two are one - in the order each came, made or moved in, 12 shown and then "Show
  all" (`CWikiUnitPage.BrigadesListed`); one brigade stays in the sentence, "made up of one brigade, NAME (TYPE)" or
  "made up of an Infantry brigade" where it has no name; a fleet's is a count, its ships' table following. Who led it (one or two with their dates - "It was led by Sigel until 4 December 1937, then by von
  Richthofen.", "It has been led by X since …" - more than two a table of commander, from, to), its former names
  (`unit_renamed`: "It was formerly the 1. leichte Division (until 2 March 1940)."), the hands it passed through in one
  paragraph, its road (how far - "Over its service it moved some 3,420 km." - not how often it moved nor through how
  many provinces and countries: the record sees where a unit is once an hour, and a unit may cross more than one
  province in an hour - 21 of 39,514 land units' steps and 2 of 58,369 fleets' in a BlackICE game of 1936-37 - so until
  2026-12-04 those counts could come out short; a fleet's home ports, the three land provinces it lay in longest, a
  week at least each); for an army's unit, **in whose land it fought** (`CWikiBattleLands`, 6 December 2026): each
  battle counted in the country that owned its province as the battle began - `province_owner` over the whole record,
  the `from` of the first change at or after the battle's first hour, else the owner now - by country in the order of
  each one's first battle, with the years first to last: "It fought 30 battles in Italy (1944–1950), 58 in the Soviet
  Union (1945–1949) and six in the Netherlands (1949)."; one country "It fought all its battles in X (Y)", one battle
  "its one battle in X, in Y"; a sea province "at sea", an unowned one "in land of no country"; owned, not controlled -
  occupied land is its owner's - as the History's hint says (`WIKI_NOTE_BATTLE_LANDS`). Until then it said where it
  first and last fought, "It fought from Barletta to Napoli" for BlackICE's division 240901 with 58 battles in the
  Soviet Union between; and a division's
  provinces taken (below). A fleet's ships as a table - each stay in it, when it joined and how it left (to which
  fleet, or sunk). A division's brigades or a wing's groups as a table where they changed after it was made - each stay
  of a day or more, when it joined and where it left for, or when it left the game and why ("Shattered, 2 Mar 1940",
  "Taken out to be rebuilt as another type, ...") from `brigade_removed` (`CWikiBrigadeEnd`, 2026-12-04; until then the
  record kept no brigade's end, and one gone with its unit had none). A stay with no end recorded is still in the unit
  only where that is known: begun after brigades' ends were kept (from the first row of `brigade_removed`, or the first
  month `country_reinforced` wrote, which began together - read from the whole record, so a page as of a day before
  either is written knows it too), or shown in the unit since by the whole record or by the
  game now; otherwise, and for a brigade of a unit gone with no end of its own - a game recorded before - "Not
  recorded", never a dash that would say it served on. The units ever under it as a table, each stay of a week or more with its dates, a unit back within a week
  one stay - the AI moves units in and out from day to day (`CWikiUnitPage.Subordinates`; until 3 December 2026 every
  stay a row, 74,569 under the O.K.H. of the BlackICE game of 1936-1948, 1,517 now) - a unit that never held anything
  left out (*Categories* above). Its battles in one sortable table, the latest first (until 2026-12-03 the first first; the maintainer's) - dates, side,
  result, men lost (a wing's strength to a tenth; a fleet's ships sunk and lost, from `ship_sunk` over the ships then in
  it, and its damage), a dash for none - with a total that is the lead's. **What it inflicted**, for an army's unit
  that dealt any (`CWikiRecord.InflictedByBattle`): `battle_unit.strength_dealt`, kept `CBattleDamage.Fine` times finer
  than strength, is what its targets lost by its fire in a land battle, so the two camps of a battle add up - the
  record's own count since 2026-12-04, each battle's whole however many it fought at once, the game's own before
  (`playthrough.md`, section 7); other battles' are the record's own, in thousandths, and told under *Damage dealt*
  (below). An "Inflicted" column before its losses, a battle of another kind a dash, men a hundred
  to a strength point; in the infobox "Inflicted: 2,165 men on land, 3.8 times what it lost there"; in the lead "On land it cost the
  enemy 2,165 men, 3.8 times what it lost there." - set against its losses in its land battles alone. A ratio is to a
  tenth ("3.2 times", "about as much as", "40% of what it lost") and left unsaid past twenty to one either way, where
  it says only that one side lost next to nothing (`CWikiRecord.Ratio`); and "Its fire took 5,274 points of
  organisation off the units it fought." (`battle_unit.organisation_dealt`, their units' averages, `Fine` times finer
  than thousandths). A stay that began at the start and ended in
  the record's first week, as the AI's first days shape its forces, is no row. Statistics: strength and losses - its
  strength each month, the battles of ninety days or fewer it lost most in shaded on it, as many as twelve (2026-12-04,
  section 5b), then its losses over its service by cause, "in battle" the battles' own sum (the month rows
  round once a month, the battles' once a battle), air attacks aside - for a wing what the game counts as lost to air
  attack is what it lost on the attacks it flew, "On its air attacks" (`CWikiRecord.UnitCausePhrase`; nothing bombs a
  wing, and until 3 December 2026 a bomber's page said "To air attack"). The lead's "Attrition cost it another …" says
  "another" only after the men it lost in battle; a headquarters that never fought "Attrition cost it 2,777 men." Its
  end names the unit it was merged into, and the pocket it was lost in ("It was destroyed with no way to retreat in the
  Gurbo pocket on 7 April 1936.", `pocket_unit`).
  - **What it sank** (`CWikiUnitPage.Sinkings`): the `ship_sunk` rows whose `by` is a ship or group of its while it was
    in it, in battle or out of one - a group's `by` is the group's own id (`CBomberFire`), so a wing's are found as a
    fleet's - a convoy's ship made for a raid aside. A "Ships sunk" table (ship, country, type, date, battle, which of
    its own sank it), a fleet's count in its battles' sentence ("sinking five ships and losing three of its own", its
    own those sunk while in it), a wing's or a fleet's of no battle its own: "It sank one ship, HMS Exmouth, on 2 May
    1940." / "It has sunk five ships."
  - **Convoy raiding**, a fleet's or a wing's (`convoy_raid` by `unit`): "As a raider it has struck at convoys 1,241
    times, sinking 1,116 convoy ships: 247 escorts and 869 transports. Convoys' escorts have beaten it off twice." (past
    for a unit gone); "Convoy ships sunk" in the infobox; a "Convoy raiding" table by the convoy's country - raids struck,
    escorts and transports sunk, beaten off where any - and the convoy ships it sank a month, every month from its first
    raid to its last, in the statistics. A raid is no battle of the game's (`CCombat.IsConvoyBattle`) and its sinkings
    are the stand-in fleet's (`CConvoyRaid.MakeFleet`), scaled by the convoy's route: the convoy's own counts before and
    after are the figure, and until 3 December 2026 a raider's page said nothing of them - the Thor's, first on the list
    with 1,116, "Ships sunk: 0".
  - **A wing**: its battles by kind in the lead ("It flew in 47 battles: 35 attacks on troops and 12 air battles."); its
    bases - each province it stood at a day or more at a time, its flights through others on its missions left out, a
    row a base with when it first came, last left and its days there, the longest first. Until 2026-12-04 its battles'
    table had an "Enemy losses" column, what the whole other camp lost in each - no figure of the wing's own, and left
    out as not the wing's own figure; what it dealt is its *Damage dealt* (below).
  - **A division**: the provinces it took (`CWikiRecord.ProvincesTaken`) - "Provinces taken: 41" and "It has taken 41
    provinces from the United Kingdom, the first Zighan on 5 December 1940 and the latest Elat on 7 October 1943." A
    province is a division's taken where its control passed to the division's country in the hour the division moved in
    (`province_controller` beside `unit_moved`, both told in that hour); every division of the country moving in then is
    told taking it. *Measured* on the BlackICE game of 1936-1948: 6,617 of 22,936 changes of control had a mover of the
    new controller's country in the hour, 248 of them more than one; 13,943 had none within an hour either side - 4,033
    of them in hours of five or more (peaces, annexations), most of the rest risings and a province passing with nobody
    moving in, which is no division's. Checked on the 15. Panzer-Division's taking of province 5581 from the United
    Kingdom: its battle there (16265) won as attacker 47 hours before, the division moving in and control passing in
    the same hour. Its theatres and fronts, from its rows on the first of each month (`unit_month.theatre`, `.front`):
    the headquarters of the theatre it stood in (`theatre_month.headquarters` for its country, theatre and month) and
    the enemy across its front (`front_month.enemy`, a front that is `hot`: one along a neighbour at peace faces no
    enemy), months alike one row, a month off the front in the same theatre part of the row it is in, a month in no
    command's theatre and on no front left out.
  - **A headquarters**: what the divisions under it - at any depth, when each fought - did on land
    (`CWikiRecord.CommandRows`, one pass over the record in the order of its hours keeping each unit's headquarters as
    told, the divisions' battle rows and month rows given to every headquarters above them then): "Under its command
    387 divisions have fought 2,744 battles on land, losing 4,942,002 men and costing the enemy 6,173,764 men.", and its
    100 largest battles by the men both sides lost (result, its divisions, what they inflicted and lost); the men under
    it on the first of each month in the statistics. A theatre's headquarters also its theatre (`theatre_month` where
    it is the headquarters): "Its theatre holds 1,014 provinces, around Moskva; at its largest, in April 1943, 1,507. Its
    fronts face the Partisans and the Soviet Union." (its `hot` fronts in its last month), and its provinces a month in
    the statistics.
  **From what the record keeps beyond land battles** (2026-12-03; `playthrough.md`, sections 2 and 3), each a section of
  its own after the others (`CWikiUnitPage.DamageDealt`, `Missions`, `Bombing`, `Carried`, `Readiness`), none where the
  record holds nothing for it - as a save recorded before holds:
  - **Damage dealt** - what its fire took off the enemy in air battles, bombings and naval battles (`battle_unit`'s
    dealt for those, in thousandths), **only what is exact** (2026-12-04: a figure is exact for what it claims, or it is
    left out): "Its fire shot down 212.4 air strength in one fight, cost the enemy's troops 4,300 men in one attack and
    hit 23 ships in three fights." Air strength shot down only from fights where all its fire could hit was aircraft by
    the game's rules of targets - air battles, and its guns under a bombing; men only from a bomber's attacks on troops
    (`CBomberFire.CollectTargets`: a ground attack's targets are land units); **ships as ships hit** - the different
    ships its fire hit, each once over the battle or its service (`ship_hit`): a ship's strength is its type's own pool,
    100 in the base game and 110 to 200 by type in BlackICE, so no count of points says how many ships. A raid on a
    province's ground may hit ships in its port or aircraft at their base: its damage is told as damage alone. A figure
    that comes to nothing as shown - under a tenth, under a man - is left out, not said as nought. A narrow table by
    fight, by the battle's kind and the unit's side alone - air battles, naval battles, attacks on troops, attacks on
    ships, raids on the ground, air defence (its guns under a bombing) - with its battles, its ships hit where any, its
    damage in points of strength whatever it hit (its "[?]" says a brigade's point is a hundred men, an aircraft's or a
    ship's a share of its type's pool), its own losses there, and a total row where there are two fights or more. Until
    2026-12-04 a fight's damage was shared out by kind in the proportion of what the other side lost of each - a guess
    for a raid that hit ships and aircraft, or two units hitting different kinds - and told as "Attacks on ships in
    port" or "on aircraft on the ground", and until 2026-12-03 every raid on the ground as aircraft: Japan's naval bombers
    striking Xiamen's port "shot down 1,544.7 air strength" (BlackICE, 1937). The infobox "Shot down: 212.4 air
    strength" where exact, and "Ships hit: 23" beside "Ships sunk"; the lead a fleet's "It fought in five battles,
    hitting 41 ships, sinking five and losing two of its own.", a wing's "Its fire hit 23 ships and sank two." **A
    record from before ships hit were kept** (no `ship_hit` rows): its sunk alone, as before, and the points in the
    table - never "hit no ships". A land battle's stays its "Inflicted".
  - **Every figure its exact one rounded once** (2026-12-04): a battle's row is its own figure rounded; a fight's row,
    a table's total, the losses by cause and their total, the infobox's and the lead's figures - "Inflicted", men lost,
    a headquarters' "losing … and costing the enemy …", and the order of merit with them - are the exact figures
    added and rounded once. So a total may be a little more than the rows shown add to: three battles of 1.5 points a
    fleet show 1, 1 and 1 and a total of 4. Until then every total added the rounded rows.
    **Men everywhere the same** (2026-12-07): every figure of men lost is the record's strength in thousandths summed
    exact - over its `battle_unit` rows, engagements, battles, countries or wars - and made men once. `CWikiLosses`
    keeps `LandStrength` and gives `Men` from it; `CWikiRecord.StrengthLostIn` and `LandStrengthLost` are what
    `MenLostIn` and `LandMenLost` round; `CWikiEnemy` and a country's bouts (`CWikiBout.LostRaw`, `EnemyRaw`) keep
    strength; `CWikiWarPage.SideTable` takes exact figures and a rule to show each, so a side's total and both
    sides' are rounded once. A country's casualties by war, the war's casualties table and infobox, the enemies table,
    the record book's country years and records, a versus page's total, a battle's camps, grade, order of battle and box
    score, a campaign's casualties, a list of battles' infobox, a day's, a year's and a paper's men, the list of
    countries by men lost, a note's figures and a wing's enemy losses all follow it. Until then each row was rounded
    down to whole men before the rows were added: BlackICE's 1952 game had the USA's men in the War of German
    Aggression 7,113,984, where the exact figure is 7,119,376, and its men lost against Germany 7,077,306, now
    7,083,208.
  - **Missions** - an air unit's or a fleet's orders (`unit_mission`): "It was sent on 41 missions, most often air
    superiority (18), ground attack (12) and interception (5)." - a move, a change of base or a join told in the table
    but no mission - and a sortable table of every order, the latest first: mission, where, from, to ("present") and
    its days. An order the record found as it began is "At the start".
  - **Strategic bombing** - what its bombs took off provinces (`bombing`): "Its bombs struck 14 provinces in 23 raids."
    with a narrow table by target - a building's levels to a tenth ("Industry: 3.0 levels"), goods lying there
    ("Supplies stockpiled") or made there ("Energy production") in whole units, a target of less left out - and the
    provinces bombed, each with its raids, first and last. A raid is a battle as the Wiki counts them
    (`CWikiRecord.BattleOf`), as the lead's "bombing raids" are; until 2026-12-03 each hour's engagement, 66 "raids" of a
    wing whose lead said 19.
  - **Carried by sea and air** (a land unit) or **Units carried** (a fleet or an air unit) - its passages
    (`unit_carried`): "It was carried three times, landing on an enemy's ground once, at Bergen on 9 April 1940." or "It
    carried 12 units on 15 passages, ..."; a table of each, the latest first - carrier or passenger, boarded, got off,
    where it came ashore, and "Yes" for a landing on an enemy's ground. A passage the record tells no getting off of ends
    where the record says how: the passenger gone from the game while aboard, "Lost aboard 2 Aug 1937"; its carrier
    gone with it still aboard - a fleet merged into another takes its passengers along untold - "To another carrier",
    the next passage boarded then; told next with another carrier while the first is still in the game - put off untold,
    as a country going into exile does - "By 12 Mar 1941, not told", the next boarding unknown (the maintainer's review:
    until then that too read as a hand-over); "aboard" only for one still aboard. Until 2026-12-03 a
    division sunk with its transports in the Tsushima Strait stayed "aboard" for good.
  - **Organisation and experience** in its statistics - a chart of the two on the first of each month (`unit_month`'s
    last two columns), its brigades' averages in points; months of an older record, nought in both, left out.
  - **Its war on a map** (`CWikiUnitMap`, section 5a, 4 December 2026): its road, where it began and ended and its
    battles in the infobox under its counter; and a section after its history, "Its service on the map", a slider
    through it, a step at each change of its province (a wing's, of its base).
- **Ship**: its class's symbol, country, type, in service (at the start, or since a day), its battles and ships sunk
  where any, its fate with the battle it was sunk in; the lead "It took part in 11 battles and sank four ships", a
  count of none left out; what sank it, a ship a link, an air group by its name and its wing then, the wing a link ("by
  USN Patrol Bombing Wing 3 of the 3rd Nav Air wing" - a group has no page; until 3 December 2026 its link opened a
  ship's page of the group); its service, each fleet it sailed with, from and to, and the battles fought while it was
  there; its battles - dates and its side's result, a dash where the record does not say its fleet's side; the
  warships it sank, in battle or out of one, with their country, type, date and battle. **A convoy's ship has no
  page**: the destroyers and transports `CConvoyRaid.MakeFleet` makes for a raid are on `ship_sunk` with the raider's
  ship as `by` and no battle, and never in `brigade_created` (`CWikiRecord.IsConvoyShip`) - until 3 December 2026 each
  had a page, "Destroyer(AI)", "In service: At the start", filled the years' categories of ships sunk, and counted
  among the warships a raider's ship sank. A raid is told on its fleet's page.
  - **Only a ship has a ship's page** (`CWikiRecord.IsShip`, 6 December 2026): a brigade made in a fleet, or of a naval
    type. The record numbers land brigades, air groups and ships alike, so until then `wiki://ship/1` was the German
    O.K.H.'s headquarters brigade, "a ship of the type Oberbefehlshaber des Heeres" with its headquarters' battles. The
    ship links all come from fleets' ships or sinkings; whether anything linked a land brigade as a ship was not searched.
  - **How a ship's end is read** (`CWikiRecord.ShipEnd`, 6 December 2026). `ship_sunk` is the game's list of every ship
    gone: sunk, but also every ship still in a fleet `CCombatRetreat.RemoveFromGame` takes out (annexed, exiled,
    disbanded, no port left, stranded, an event's removal of a fleet), and a ship an event's `remove_brigade` takes out
    of a fleet that stays. A ship is **sunk** only where its row names a battle (it lost strength in one that hour) or a
    sinker (`by`), or its fleet left the game that same hour with the reason `Sunk` (its last ship sunk out of battle);
    else it went for the reason its fleet left the game that hour (`unit_removed.reason`), in the unit page's words
    ("Lost when its country was annexed"); else its end is unknown, "It left service on DATE." - never "sunk". No new
    column is read, so an old save is read the same. Keys `WIKI_SHIP_GONE`, `WIKI_SHIP_GONE_PLAIN`,
    `WIKI_DIARY_SHIP_GONE`, `WIKI_CAT_GONE_ON`. Decided by it: the ship's fate and lead, its log, a fleet's ship stays
    (the fleet's "losing N of its own", its Ships table's "Sunk DATE", its log's "the X was sunk."), the category
    `sunk-YEAR` and a ship category's Fate column ("Lost when its country was annexed, 26 Mar 1950"), the lists of
    shipwrecks, the naval trivia's shortest service, a country's worst day at sea, a sea zone's losses and the sea zones'
    ranking, and the obituary's "went down with". The memorial (roll of honour, wall) still counts a ship lost with an
    annexed fleet as lost, with its reason, as it counts divisions; `CWikiLoss.IsSunk` is its test. BlackICE's 1952
    save: `wiki://ship/81716`, Bismarck, now "Fate: Lost when its country was annexed, 26 March 1950" and "It left
    service on 26 March 1950, lost when its country was annexed.", and is not among "Ships sunk in 1950"; the lists of
    shipwrecks 2,678 warships where they counted 2,772 (March 1950 30 where 42, Germany's annexation; May 1941 48 where
    50, two Greek submarines lost as their government went into exile). The base game's 1942 save: 229 warships sunk.
- **Province** (a **sea zone** so called): country (its owner; "Owner" until 6 December 2026, `WIKI_INFO_COUNTRY` where
  `WIKI_INFO_OWNER` was), occupier, where it lies (below), terrain, victory points, cores (a country a line), and what stands there now -
  the buildings every game has (industry, infrastructure, air and naval base, forts, anti-aircraft guns, radar, by the
  building that has the role where a mod moves it; "3 of 5" where damaged), resources, manpower, leadership; a mod's
  other buildings in the statistics; the battles fought there (sortable: kind where mixed, men lost on land); its
  history as a timeline under each year - passing from one country to another, pockets named after it, units lost
  there (not those merged or disbanded, nor gone without a reason: no loss) and events that named it, by title, each a
  link to its page (*Event* below), the option chosen after it, muted. Since 6 December 2026 that timeline and the
  province's history of section 4.1 are one section, "History (1936 – 1952)" - the record's first and last year
  (`CWikiYearPage.Years`; `WIKI_SECTION_HISTORY_YEARS` "History ($FROM$ – $TO$)", one year `WIKI_SECTION_HISTORY_YEAR`
  "History ($YEAR$)") - holding the timeline by years, then the subsections **Owners** (was "Rulers":
  `WIKI_SECTION_OWNERS`, `WIKI_SECTION_RULERS` no longer used), **Units** and **Airfield**, each with its rule beside its
  subheading or table as before; the section is there wherever one of its parts is. A sea zone's "Losses at sea" stays a
  section of its own. The changes of hands at a capital (the capitals story, `CWikiCapitalPattern`) are no longer a
  section of the province's page: its "Main article" line and its paragraph stand under Owners, above the owners'
  table, the pattern's rule a hint on the paragraph ("Berlin, the capital of Germany, has changed hands four times ...");
  elsewhere the story is told as before. The window's Contents box lists sections alone, so Owners, Units and Airfield,
  now subheadings, are not in it.
  - **Where it lies** (`CWikiProvinceRegions`, 6 December 2026): three infobox rows after Country (and Occupied by),
    **State**, **Region** and **Continent** (`WIKI_INFO_STATE`, `WIKI_INFO_REGION`, `WIKI_INFO_CONTINENT`), each left
    out when empty, read from the map's files - `map/region.txt`, named lists of provinces that overlap and nest, of any
    size and no level of their own, and `map/continent.txt`. State is the smallest region listing the province (the
    first of equal ones in the file's order); Region the smallest of the larger regions listing it that holds every
    province of the state, else the smallest larger one; a province only one region lists has that as its Region and no
    State. Continent is its continent. A Region named as the continent (BlackICE has the region keys `europe`,
    `north_america`, `South_europe`, `asia` and more beside its continents) is left out and the State moves up to
    Region; a State named as its Region is left out. The names are those the region map mode's tooltip gives
    (`CMapModeText.RegionName`, `mapmodes.md`, section 7): the key's localisation, else `REGION_NAME` "$NAME$ Region" with
    the region's first province - the original's own rule, so an unnamed `SWE_82` reads "<its first province> Region",
    not the raw key; the continent's first letter upper-cased. The levels are the Wiki's reading: the original's files
    name none, and its region map mode lists every region. *Measured* on the files, 6 December 2026: the base game's
    `region.txt` 2,221 regions, 11,632 provinces in one or more (5,496 in one, 5,085 in two, 961 in three, 90 in four);
    BlackICE's 2,308, up to ten a province. By the rule, 5,542 of the base game's provinces have a state inside a larger
    region, 5,504 none larger, 586 a larger region not holding the whole state; BlackICE 11,308, 185 and 176, and in
    2,404 of its provinces the region above the state is named as the continent and left out. Berlin (1861): State
    Berlin, Region East Germany, Continent Europe, in both (BlackICE's region `europe`, the third, not shown); Berlin
    (7013) Region New Hampshire in both (BlackICE's `north_america` left out); Yecla (5000, BlackICE) State Murcia,
    Region Reino de Murcia; Warszawa (1928, the base game) State Lodz, Region Western Poland. A mod whose smallest
    region is wide - one region a province, such as `central_asia_region` - shows it as Region, never as State.
  - **Its picture** at the infobox's top (6 December 2026), the one at the top of the game's province window: the
    province's own `gfx/interface/prov_pictures/provimg_<id>.dds` where the files have one, else its terrain's sprite
    `GFX_terrainimg_<terrain>` (`CProvinceViewText.PicturePath`, `TerrainSprite`, as `CProvinceView` chooses), each
    through the window's picture lookup, a mod's file first. `CWikiPage.PictureOr` is the second picture, shown where
    `Picture` finds none - in the window's infobox, a link's card, a saved page and a notes infobox template. The base
    game has 30 province pictures (Berlin's among them), BlackICE 1,052.
  - **A location map** in the infobox, under the picture (`CWikiProvinceMap`, section 5a, 4 December 2026).
- **Encirclement**: the campaign it was part of - of its war, both its countries in the campaign's battles, formed
  while it was fought or in the month after, and since 7 December 2026 in its area, as the campaign's page finds its
  pockets (`CWikiPocketPage.CampaignOf`, `InArea`), so that of two campaigns of a war fought at once it is the one where
  it formed - who was trapped and by whom (no row, and a lead naming nobody, "were cut
  off from their homeland.", where the record could name no enemy beside it), when, how large, how many provinces, whether
  a port still supplied it, how it ended - relieved, broke out, destroyed, overrun, joined another pocket, dissolved, or with the war -
  and after how many days, counted as its dates are given, as a battle's are (`CWikiRecord.Days`): "3–11 February" is
  nine days, one still holding counted to today, here and in a war's or a campaign's encirclements. Until 2026-12-02
  they were whole days of hours, rounded down: the vanilla game to 1940's Asmara pocket, 16 January – 30 March 1936,
  was overrun "after 73 days", now "It lasted 74 days and was overrun" - "lasted", as a battle's are told, since a count
  by dates holds both its ends and "after" read as the time gone by; a war's encirclements tell the largest's end in
  the page's own words ("…; it lasted 74 days, and the trapped divisions broke out"), where they had put its fate after
  "was" ("it was broke out", "was joined another"); where its place was besieged (*A siege*, section 4.1), the lead
  ends with the siege's sentence, and the hatnote that led to the siege's page is gone (6 December 2026); a
  **Map** (`CWikiPocketMap`, a scene of three moments: section 5a), three maps of the place in a row - as it formed, at its largest (the first day
  it held the most divisions) and its last land (the last day it was seen, the day before it was found gone), or as it
  stands for one still holding - each captioned with its date and the divisions drawn and their men (section 5a), from the record's `pocket_province` once it has ended and from the pocket followed while it holds
  (`playthrough.md`, section 2), none for a pocket recorded before its land was kept, the section's hint
  (`WIKI_POCKET_MAP_HINT`) saying what the counters are, that a stack's figure is its men at the month's turn before,
  and why a caption's divisions may be fewer than the record's; the
  battles fought at its province while it held; and every division of the trapped side lost in it - which the record counts as `playthrough.md`, section 2 says: those falling back into its land
  as theirs, so that its last land's divisions are those its list of losses goes on to tell.
  - **The trapped side** is one rule for the record and the Wiki (`CPlaythroughPockets.OfTrappedSide`): the pocket's
    main holder, or a country no rising's and not at war with it - an ally, a neutral - never the encircler or one
    fighting beside it. The record asks the game as it writes a loss, and since 2 December 2026 writes none of
    another's; a save from before may keep an encircler's division lost attacking into the pocket, which the Wiki's
    `pocket_unit` is read without (`CWikiRecord.T`), by the same rule asked of the record's wars at the hour of the loss
    (`CWikiRecord.AtWarAt`: on opposite sides of a war neither had left and that had not ended). So it is on every page
    that tells a unit lost in a pocket - the pocket's, a unit's, an order of battle's. Until 2026-12-02 the pocket's page
    alone left such rows out, by another rule - the holder and those on its side of the pocket's war - which dropped a
    neutral's or an ally's division outside that war, and every division but the holder's in a pocket of no war, that the
    record had kept.
  - **The view** (`CWikiPocketMap.View`) is one for the three frames, so that the strip reads as one place changing:
    the **far** one (`CWikiMapPainter.View`) - the box of the three stages' provinces on the map, widened by half its
    size on each side, made 3:2 about its centre, at least 165 by 110 map pixels, and moved inside the map - which frames
    a large pocket and is kept wherever it is more than that least. Where it is at its least, the pocket too small to
    frame itself, the **close** one where that is narrower (`CWikiPocketMap.Close`, 4 December 2026): the box of the
    stages' land and every land province beside it, where the encircler's counters stand, reaching two provinces
    further on each side - a province the median of those land provinces', as the square root of its pixels - made 3:2,
    at least 60 map pixels wide, and moved inside the map. Until then a pocket of a province or two was a speck amid a
    dozen provinces each way, its counters at their least size: the vanilla game's Pinsk pocket of one province is now
    120 by 80 map pixels, not 165 by 110. A pocket across the map's seam at x = 0 is framed across the whole map's width, not across the seam: none has
    been seen.
  - **Each province's role** at a frame's hour: **encircled**, the stage's land; else by who held it then - the last
    change of hands at or before the hour (`province_controller`), before the first change whom that took it from, with
    none who holds it now (`CWikiPocketMap.HolderAt`) - the **encircler's side**, the encircler or one on its side in
    the pocket's war at the frame's hour (`SideAt`), the **trapped side**, the trapped country or one on its side, and
    **other**, anyone else or nobody; and **sea**. Until 4 December 2026 a country's side was the side it joined first
    (`WarSides`), whenever that was.
  - **A rising's pocket** - the rebels' (`REB`) trapped, which a save recorded before 2 December 2026 keeps and the
    record no longer makes (`playthrough.md`, section 2) - is no encirclement: the Wiki reads every pocket table without
    its rows (`CWikiRecord.T`), so it has no page and is in no list, count, timeline or search, and a division lost in
    it is told lost where it was. BlackICE's game to 1942 had 500 encirclements and more, its first the "Akron pocket"
    of 1936, its rebels "cut off from their homeland by ." beside an empty "Encircled by:"; it has nine.
  - **No infobox row is drawn empty**, on any page: one whose value says nothing - a country the record could not
    name - is left out (`CWiki.Page`).
- **Country**: a large flag; capital - as of a past day the one it had then (`CWikiCapitals`), "Not recorded" where the
  record does not know (none - the rebels: no row, and the lead names none), its fate where it holds no
  land, government (its type), head of state, head of government, alliance (none: no
  row), IC today, army now (the record's last month; no row before a month is counted or with none), its order of
  battle (its divisions now, else its units, else "Former units" - a link to its page; no row for a country that has
  had none), overlord; annexed: its end and who succeeded it. **One that holds no land** is told by what is so of it
  now: annexed, its annexation ("Annexed by Germany, 26 March 1939"), in the past; the rebels (`REB`), who never hold
  land of their own, no fate, in the present: "**Partisans** are the rebels of this playthrough's risings; they hold no
  land of their own. They have 211 divisions in the field."; a government in exile, or one with units still in the
  field, "Government in exile" or "Holds no land", in the present: "**X** is a country of this playthrough[, its
  government in exile]; it holds no land now. It still has three divisions in the field."; one that has held none in
  the whole playthrough - no month of its in `country_month`, no province ever handed to it or taken from it in
  `province_owner`, no annexation: Iceland or India waiting to be released - "Status: Not formed in this playthrough",
  no capital row, in the present: "**Iceland** has not existed in this playthrough: it has held no land, though the game
  knows it and it may yet be formed or released."; else "No longer exists", in the past: "**X** was a country of this
  playthrough, governed from Y; it holds no land now." Until 2026-12-02 the rebels and one with units were "No longer
  exists" too, in the past: BlackICE's Partisans of 1942 beside "Order of battle: 211 divisions"; and one never formed
  "was a country of this playthrough, governed from Reykjavik". In the four reference games only the rebels hold no land
  and have units.
  - **How it came and went** (`CWikiCountryLand`, 7 December 2026). A country is while it owns a province, so its
    *steps* are the changes of owner (`province_owner`, every one since the record began) that gave it land where it
    held none, and that took the last of it, each with how (`how`, `ESettlement`) and the other country - read in one
    pass over the table for every country, from what each owned as the record began (each province's first change's
    "from", else its owner now, as `CWikiRecord.Formed` reads it). Nothing new is recorded: the table has kept how since
    2 December 2026, and which event or decision did it is found as a war's end finds it (`CWikiScriptCause`, below).
    **The lead** tells each step after its first sentence: one that held no land as the record began, "It held no land
    as the game began, and came into being on 3 March 1946, when it was released from France by the event Syria Gains
    Independence." ("as the record began" for a record begun at a load); a later loss by how - "It was annexed by
    Germany on 26 March 1939 through the event X.", "It ceded the last of its land to X in a peace on ...", "... at its
    capitulation on ...", "The last of its land was released as X on ...", else "The last of its land passed to X on
    ... by the event Y."; a gain after a loss "It was restored on DATE, when it was released from X by the event Y."
    (a gain by `secede_province` "when X ceded land to it", by a peace "when it gained land from X in a peace", else
    "when it gained land from X"). The annexation the lead already tells of a country gone is not told again; and
    that annexation names its script where the record tells it: "... until 25 March 1938, when it was annexed by
    Germany through the event Anschluss of Austria - Annexation." A loss earlier the same day, by another script - the
    base game's Baltic ultimatum, Estonia's own event handing its land over at 17:00 and the Soviet answer inheriting
    it at 19:00 - follows: "The last of its land passed to the Soviet Union earlier that day by the event Ultimatum From
    the Soviet Union."; one through the same script as the annexation (BlackICE's Luxembourg, its land and the country
    an hour apart by one event) is not told twice. **The infobox**: "Formed" for one that held no land as the record
    began ("Released from France, 3 March 1946"), "Restored" for one standing that lost all its land and came into it
    again (the last time), before the fate; and the fate of one gone but not annexed is its last loss ("Lost the last of
    its land to Germany, 2 October 1939"), where it was "No longer exists". **The history** has each step a standing
    entry, in bold, before the day's annexations: "Released from France by the event Syria Gains Independence", "Given
    land by Italy by the event Begin the creation of Croatia", "Lost the last of its land to the Soviet Union by the
    event Ultimatum From the Soviet Union"; an annexation's loss is its "Annexed by X" entry, which names the script too
    ("Annexed by Germany through the event X"). Until 7 December 2026 none of this was told: BlackICE's Syria, which
    holds no land until France's event releases it on 3 March 1946, read as a country that had always been, its two
    events of 1 January 1936 - BlackICE fires its first-day choices for every country the game knows - the only hint
    of a life before.
  - **Which script did it** (`CWikiScriptCause`, shared with a war's end, *War* above): the events and decisions whose
    effects that ran in the very hour of the step hold the effect that makes such a change - a release `release` or
    `release_vassal`, land handed over `secede_province`, an annexation `inherit` or `surrender_inherit`, a puppet made
    `create_vassal`; a peace's and a capitulation's none - of either country's, by the same rules of an event's
    immediate effects, its option chosen, and every option where the answer is unknown. **The effect must name the
    country the step is about where it names one by its tag** - a release and a province handed over the one given
    land, an annexation the one annexed; one naming it by `THIS` or `FROM` is taken - so that of the Soviet Union's three
    answers to the Baltic ultimatum in one hour, each `inherit`ing one of the three, Estonia's is Estonia's. Exactly one
    is named, else none. Both reference games name a script for every country formed in play: BlackICE's 1952 save
    Burma, Iceland (decisions), Croatia, Lebanon, Slovakia, Spain, Syria, Vichy France (events); the base game's 1942
    save Mengkukuo (a decision), Slovakia, Nationalist Spain, Vichy France. Of the annexations the leads tell, BlackICE's
    names a script for ten of seventeen (none for Abyssinia, Estonia, Germany, Latvia, Lithuania, Vichy France and
    Yugoslavia, whose annexations no event or decision of the hour held), the base game's six of nine. Keys `WIKI_LAND_*`, `WIKI_INFO_FORMED`, `WIKI_INFO_RESTORED`.

  The lead names it with "The" where English puts one ("The **United
  Kingdom**"), its heads of state and government, the enemies of the wars it is fighting (three by name, then how many
  others: "It is at war with Hungary, Japan, Romania and two other countries.") - in each war it is in at the page's
  hour, those on the other side from the side it is on then (`CWikiRecord.SideIn`; as of a past day, the war's sides at
  that hour, `WarSidesAt`; today the game's own attackers and defenders), so that one that changed sides names its
  enemies of that hour - and its industry and army from the first month counted to today - the industry ending at the infobox's
  figure, "Between 1 January 1936 and today", and the infobox's "343 IC (today)": the game's figure at this hour, said
  to be today's, since the statistics' *Beside the world* gives the month's count of the same day, which may differ (346
  on Germany's page of 1 January 1942; before 4 December 2026 the two stood unlabelled on one page). Then, in this order:
  - **Government**: each post's holder, personality and since when - "Start" for one in office as the record began.
    Shown as a **gallery of offices** (section 5, *Galleries*; from 4 December 2026), drawn from the table's rows: a box
    a post - a minister holding two is in two, as the cabinet screen lists him twice - the post in a tan
    band, his portrait (`gfx/pictures/portraits/<picture>.tga`) at twice the files' 36 by 50, by its own shape, or the
    politics screen's own `empty_position` where he has no picture or the file is not there; his name, a link, as is the
    portrait; his party's colour (`CIdeology.Colour`) and name; his personality in that post; and "Since 12 May 1941",
    the day alone (a count of days in office, "· 964 days", stood beside it until 5 December 2026), or "Since the
    start" for a term held as the record began, which the record does not date. The oldest term first, those from the start first, ties in the files' post order
    (`CWikiGalleries`). A past day's post not recorded is the empty post, "Not recorded", since the start.
  - **Foreign relations** (`CWikiForeignRelations`, from 4 December 2026, from `pact` and `exile`): how many countries it
    had trade routes with, either way ("It had trade routes with 36 countries."), the factions it aligned towards by
    their leaders and how many countries aligned towards its ("Nine countries aligned towards its faction at one time or
    another."), with how many it had leave to run a debt and how many had it with it ("It had leave to run a debt with
    four countries."), its government's exiles and homecomings by date, then a table of its pacts - alliances,
    non-aggression pacts, guarantees ("Guarantee given", "Guaranteed by"), military access ("Military access in", "...
    granted to"), lend-lease, technology shared and embargoes, each as it holds it or another holds it of it - with whom
    (a flag), when it began and ended ("In force"; an alliance taken away as one of the two joined the other's faction
    "12 Apr 1940, in one faction"); those in force first, then the rest, each in that order of kinds, and of a kind the
    latest begun first, or the latest ended; 20 shown. Trade, influence, alignment and debts are not rows: on BlackICE's
    Germany to 1941 the sliders' alignments alone were a screen of them, ahead of its pact with the Soviet Union, and
    France's leave to run a debt 19 rows of 23, each a few days long. A pact standing as the record began is dated by its
    own start where the game kept one - the history's guarantees and alliances - else "by" the record's first day.
    **Where the record began before it kept pacts** - a save from before them, loaded and played on - the section opens
    with a note saying from which day they are recorded, before every count and row, so that "It had trade routes with
    four countries" is read as from then; a country with none since has no section. **A page as of a day before they
    were kept** - such a save's own days, or a game whose record keeps none - has "Not recorded: this game was saved
    before the record kept pacts." and nothing else.
  - **Wars**: one sentence - "has fought in" while a war of its goes on, "fought in" after; a loss of none left out of
    it - and a table of each war's side, dates (a war still fought "1 Sep 1939 – present", one fought as the record
    began dated from its first day) and outcome. The side is "Attacker" or "Defender" for the two the war began between
    (`CWikiWarPage.Openers`), else "With" the side's leader at the hour it joined (`CWikiWarPage.SideLeader`, *Day*
    above) - not the game's first of the side today, which named Poland's side "With United Kingdom" on its own page, a
    past one too, until 4 December 2026. One that changed sides has a row a side (`SideSpans`), the earlier's outcome
    "Changed sides": Italy's in BlackICE's 1952 game "War of German Aggression | With Germany | 3 Aug 1940 – 19 Jun
    1950 | Changed sides", then "With the Allies | 19 Jun 1950 – present | Ongoing", where until 4 December 2026 it had
    one row, "With Poland" from 3 August 1940.
  - **Enemies** (`CWikiRecord.Enemies`): every country an enemy of it in a war of theirs with which it stood in opposing
    camps of a battle, passed a province (`province_controller`) or raided convoys - "Germany has fought 16 countries;
    the most battles against the United Kingdom, 503." - and a sortable table, the most battles first, 15 shown: the
    country with its flag, battles, won–lost, the men it and the enemy lost in them, provinces taken from the enemy and
    lost to it, convoy ships its raiders sank of the enemy's and the enemy's of its; a column of nothing left out. A
    battle of coalitions counts for each enemy in it, the men lost in it with it. The battles are a link to the list of
    the two's battles (`wiki://versus/country-GER-ENG`; 2026-12-04), and so, since 6 December 2026, is the sentence's
    count ("the most battles against the United Kingdom, 503"). The two count alike but for a battle with the enemy
    in both camps, which the list leaves out: every enemy of Germany's and the United Kingdom's in the vanilla game to
    1942 came out the same.
  - **History**: a year a fold ("1939", "23 entries"; every year open for 80 entries or fewer, else only the latest),
    holding a timeline by day ("1 September"). In a day: wars entered and left, annexations, alliances, puppet and
    freed, in bold; events by title, worded for the country and the day as the event's page words them, each a link to
    its page (*Event* below) - the option chosen after it, muted, where the event offered a choice ("Food Rationing! —
    Ration the food"); its text and what the option did are its page's, no longer behind the entry (until 4 December
    2026 they opened from it, worded from the game today); decisions ("Decision: Blitzkrieg"); the day's laws, one
    entry ("Adopted Heavy Industry Emphasis (Industrial Policy Laws), Total Economic Mobilisation (Economic Laws)");
    the day's appointments, one entry, a minister given several posts named once ("Appointed Franz Seldte (Armament
    Minister), …"). A post that changed hands more than three times in a year is one entry ("… held the post of
    Armament Minister in turn; it changed hands four times by 17 November"). An event or a decision that came again in
    a year - BlackICE fires some every day - is one entry at its first day with a muted "— seven times, until 8
    January". A decision whose event fired the same day is that event's entry where the event's title begins with the
    decision's or the two agree up to a " (" or a " - " ("Danzig or War (Last chance for peace)" and "Danzig or War -
    WAR!"). A hidden event (*Event* below) is left out; a decision whose `_title` nothing localises too.
  - **Research**: a sentence - "Germany researched 362 technology levels between 1936 and 1941, the most in 1940
    (98). It was the first in the world to reach 178 of them." - then a year a fold ("1940", "98 levels"; only the
    latest open) holding a line for each folder in the files' order (`TechnologyFolders`), its technologies in the
    files' order, the levels of a year one range ("Industrial Efficiency 1–2"), one of a single level by its name, one
    it was the first in the world to reach in bold. Only what the research screen shows is told, in the counts too: a
    technology the game declares, in a folder the files list, that the localisation names. All 284 of the base game's
    have a folder; of BlackICE's 1,585 only 855 do - the rest hidden (`zDD-invisible_techs.txt` and the like, often
    `allow = { has_country_flag = impossible }`) and handed out by events, so a BlackICE game of a few days has no
    research to tell. Only its own levels (*A country's life*, section 4 below): not those a country formed in play was
    formed with, nor those the game went on researching for it once annexed. **First in the world** (`CWikiFirsts`): of
    a technology and level, the first own row of a level **no country held as the record began**: what each country that
    held land then had is the record's `technology_start` (from 4 December 2026), raised by its rows of the first day,
    which the head start fills. A record begun before that table has no row of a level held at the start, so there it is
    read from a country's first row of the technology after the first day - the level before it - else its last of the
    first day, else its level as it stands for a technology it never changed; a level a country gained two at a time is
    then read as held from the start one too high, and loses a first it had - a claim left out, never one made wrongly. Until 4
    December 2026 the first row the record held was the first in the world: Slovakia "the first in the world to
    research" 31 levels on its forming day - Destroyer 1, Battleship Construction 1 - that the powers had held since 1936,
    and Germany 62 levels in 1936-1938 where 24 stand.
  - **Statistics**: IC, men under arms and manpower, stockpiles (supplies, fuel, money) and resources a month - each
    chart's figure "Amount held" - and when its fuel ran out (in the lead); its **home front** (`country_month`,
    `party_month`; months recorded before it was kept, of a national unity of nought, left out): a paragraph - national
    unity from the first month to the last ("Germany's national unity rose from 70.0% in January 1936 to 85.0% in June
    1941"; "stood at" only where the two read the same), the month dissent was highest and the month war exhaustion
    was, each where it reached a point - these to a tenth of a point, rounded half up, as *Beside the world* gives them
    (`CWikiWords.Tenths`; until 4 December 2026 the paragraph cut its tenths and said "stood at 92.3%" of two
    months of 92.3 and 91.7, beside the table's "91.7%") - the most IC
    given to lend-lease - then charts a month a point, in whole points, each only where a line has something: national
    unity, neutrality, the threat felt from the country feared most and the most threat any country felt from it;
    dissent and war exhaustion; the officer ratio in per cent; the IC by use - production, consumer goods, supplies,
    reinforcement and upgrades together, as the charts have four colours; and the four parties that reached most of those
    that reached 5% in some month; losses by cause, and under the table a Nightingale rose of them, a rose a year and a
    wedge a month, for a country that lost men in two months or more (`CWikiLossRose`, 2026-12-04, section 5b);
    **losses and replacements**, a line chart of the men its divisions lost each month against the men put back into
    them, its **crossover** marked where it has one (`CWikiCrossover`, 2026-12-04, section 5b) - and where it lost men
    in a record that kept no replacements, a line saying they are not recorded; casualties by war, only for two rows or
    more (section 4, *A country's casualties by war*). The lead's industry and army each end in a sparkline of the months'
    figures and today's (2026-12-04).
  - **Its land on maps** (`CWikiCountryMap`, section 5a, 4 December 2026): today's, or its last, in the infobox under the
    flag, captioned with the country as the page names it and the page's day, "Germany on 1 January 1942." (5 December
    2026; the province count is the Territory section's); where it once held more, a section after its history, "Territory", a strip of its land at its largest and today.
- **Commanders** (`wiki://leaders/GER`, "Commanders of Germany"; no infobox; linked from the country's infobox, "Commanders:
  993", and found by search): every leader the game holds for the country, those not yet or no longer in service too.
  The lead counts them - in command, in service with none, not in service. A sortable table a service (army, navy, air
  force; 25 rows shown): the commander, his rank, his skill and his max skill - not a cap but how fast he learns
  (`leaders.md`, section 2) -, how far his experience is to the next, at or past his max skill too (a dash only at
  the skill nothing raises a leader past), his traits (each a link to its page), what he commands - else, muted, "No command", "Not in service" or "Left
  service", sorted after every command; one whose history puts him in service on a day still to come says the day,
  "From 1 Jun 1941", and sorts among those not in service by it, before those with none - and the battles he fought
  and won, as on his page. Those in service first,
  then by skill, then by max skill: what one looks for in choosing a commander. 2,014 for BlackICE's
  Germany build in 21 ms.
- **Trait** (`wiki://trait/desert_fox`, the game's name for its title - or, for a key the localisation lacks, the key
  itself, as the game shows it: BlackICE's "GER_tag", localised under "german_tag", is "GER_tag" wherever the Wiki names
  it, a missing localisation the mod's to mend - the user's word, 3 December 2026, after a day of guessing "German tag"
  from the key; `CWikiWords.TraitName`, `CWikiTraitPage`): a hatnote to the index; the
  infobox - its services (`allowed_leader`, which only a battle's earning asks: a commander's history gives a trait
  whatever it says), the battles that earn it and the hours each wants ("Land battles (710 hours)", or "No"), the
  commanders who have it now (a link to its category) and how often it was earned in play. The lead: "Desert Fox is a
  trait of army commanders. A commander earns it in land battles. One commander has it now, and it has been earned once
  since 1 January 1936." - "No battle earns it: commanders have it as their history gives it." for one
  `common/gainable_traits.txt` does not name. **Effects**, a bullet each, in the words of the trait's tooltip in the
  window a leader is chosen in (`CLeaderWindowTooltips`, `leaders.md` section 13) without its colours - "Attack bonus in
  terrain Desert +10%" - the two kinds the game writes as a bare figure, paradrop mission and terrain defence,
  labelled here ("Defence bonus in terrain Desert +10%"). **Earned in battle**, a sentence for each definition
  (`CWikiTraitEarning`): "In land battles: 710 hours fought in desert." - its condition told as what it asks of the
  side counted, a group's tests joined by "and" or "or", a `NOT` turning each test it holds ("under no commander with
  Old Guard or Meddling General", the traits links), the tests of one kind and sense in a group said once with their
  names listed ("with “Lack of Supplies” or “Encirclement Penalty” or without “Radio”"), `has_combined_arms` as the game
  reads it (a yes, whatever follows, but under the enhanced fix) - and a note of how the hours count (`leaders.md`,
  section 11). **Commanders with it**, from the game now: a sortable table of the commander, his country, his service
  (only where they are of more than one), rank, skill and the day he earned it (only where one did in the record), the
  most skilled first, then the highest ranked; 15 rows shown. **Earned since 1 January 1936**, a timeline under each
  year from `leader_trait` - his country and his name - which holds every trait a commander gained after the record
  began: in play only a battle gives one (`CTraitGain`).
- **Traits** (`wiki://traits`, "Traits of commanders"; no infobox; `CWikiTraitsPage`): every trait of
  `common/traits.txt`, in its order, a sortable table (25 rows shown) - the trait, its services ("All" for the three),
  the battles that earn it, its effects on one line, the commanders with it now (a link to the category) and how often
  it was earned in play - under a lead that counts them, those earned in battle and those held now. 343 for BlackICE
  in 24 ms.
- **Order of battle** (`wiki://oob/GER`, "Order of battle of Germany"; no infobox, the flag beside the title): the
  lead counts what it has now by kind ("Germany has 71 headquarters, 151 divisions, 17 fleets and 27 air wings, and has
  lent 26 units to other countries.") and what it has lost since the start - destroyed, sunk, cut off, lost with its
  country - by kind, with how many more were merged, disbanded or handed over. Then:
  - **Current order of battle**, from the game now, as the order of battle browser holds it
    (`docs/mechanics/oobbrowser.md`): its roots - every unit nothing commands - in the order the country keeps them
    (`CCountry.UnitsInOrder`), each unit's own in its `Children` order. Under "Army" the headquarters and the divisions
    under none; under "Navy" and "Air force" the fleets and wings under none - one attached to a headquarters is under
    it, as the browser shows it (the note that said so went on 4 December 2026: the tree shows it). A headquarters is a fold - its name, and muted what is under it at
    every level ("49 divisions, three fleets and 13 air wings"; nothing for an empty one) - holding first itself as a
    link with its kind, its commander and where it stands, then its units in order: the next headquarters each a fold,
    the units between them one bulleted list (15 shown). A unit's bullet: its name, a link; its brigades, ships or
    groups by type in their order ("Infantry ×2, Anti-tank, Artillery"; four types, then "…"); its commander; who lent
    it; muted its strength as a share of its brigades' fullest and its brigades' average organisation. An order of
    battle of 60 units or fewer opens every fold; a larger one only its topmost headquarters', as the browser opens
    a level at a time. Last, "Lent to other countries": each unit it has lent that another holds, at the top of what
    was lent (a corps with its divisions is the corps), with who holds it - the owner of its tree's top.
    - **The army as a tree** (6 December 2026; `CWikiChart.Tree`, a `CWikiTreeNode` a box; section 5b), after
      Niehorster's charts, under *Army*: the country's box at the top (its page), under it the land units under nothing
      in the browser's order, under each headquarters a line across to its children. A box: its size in crosses over
      it, as the game's counter marks it (`CCounterText.Size` + 1: X a lone brigade or an air wing, XX a division of
      more than one brigade or a fleet, XXX a corps, XXXX an army, XXXXX an army group, XXXXXX a theatre); its name
      inside in the links' colour, two lines of 17 letters broken at spaces and hyphens; under it a headquarters'
      commander's rank and name, another unit's commander's name; a headquarters' place beside a small flag on the line
      down to its children. A click on a box opens the unit, on a commander his page, on the place the province; hover
      tells the unit's kind, what it commands or its brigades by type, its strength and organisation, and who lent it.
      **A box is tinted slightly by the kind of unit it stands for** (9 December 2026; `CWikiTreeNode.Tint`, an
      `EWikiUnitTint` the page sets from the unit's kind, `CWikiOobPage.Tint`): a headquarters - a theatre, an army
      group, an army or a corps - warm gold, a division green, a fleet blue, an air wing sky, so that they are told apart
      at a glance; the country's box at the top is not tinted. A stacked box is tinted where its units are all of one
      kind, and left plain where they are of several. Under the tree a key, as a map's legend, names the kinds the tree
      holds anywhere, open or shut - so that it does not change as boxes open - each beside a small tinted box
      (*Headquarters*, *Land*, *Naval*, *Air*: `WIKI_OOB_TREE_KEY_*`), centred under the top box where there is room.
      The folds of *The army as a list* and the history are headings and bullets, not boxes, and are not tinted.
      Headquarters hang in a row under theirs, a level a row across the tree; the units that command nothing hang under
      their headquarters first, in columns of 8, and more than 6 of them stand as one stacked box ("103 divisions /
      one fleet") until opened. A plus under a headquarters opens it, a minus shuts it; shut, what is under it is
      written beside the plus, a line a kind. **What opens by default** (`CWikiTreeLayout.OpenByDefault`): the top, then
      each whole level of headquarters while the boxes shown stay within 40 (many units under one counting as their one
      box), then the stacked boxes top down while they still fit. The window keeps what a reader opened or shut in the
      tab's `Expanded` set, as folds are kept - `<address>#tree/+<key>` opened, `<address>#tree/-<key>` shut, a key a
      unit's id or `-id-1` for its stacked units - **as chosen, not as a flip against the default**
      (`CWikiTreeLayout.Lay(chart, width, chosen)`, a box's state the reader's where there is one, else the default's;
      `CWikiShape.Opens` tells whether a toggle opens): the default is worked out from the army as it is, and a
      division raised or disbanded can move a level across the budget, and a flip kept, as the tree's first form
      kept it that day, would then turn every box flipped on that level the other way. The window works the chosen set out again
      only on a click or when another tab or page is drawn - not each frame, as it first did - and lays the tree out
      again only when that changes. A name too long for two lines is cut with "…" and numbered
      `[n]` beside its box, and the numbered list of the names whole, linked, follows the chart (15, then "Show all"),
      numbered top down through the whole tree, open or not. The tree is laid out at its own width; wider than the
      page, it is drawn in a strip that scrolls across (the wheel still scrolls the page; Shift and the wheel, or the
      bar, across), scrolled to its top box first, once a tab and page. The list's folds above stay under the chart,
      shut, as *The army as a list* - what each division holds and its strength, for find in page and copying; *Navy*,
      *Air force* and *Lent* are as they were. BlackICE's 1952 save, `wiki://oob/USA`: 2,567 boxes in 6 levels, opening
      on the USA over four theatre boxes, each shut with its count ("1,037 divisions / 100 fleets / 88 air wings" for
      Washington D.C. HQ), 81 names numbered; the base game's 1942 `wiki://oob/GER` 234 boxes, opening on the country,
      four theatres, their army groups and armies.
  - **Historical units**: every unit of the country's that is gone - removed while it was the country's
    (`unit_removed.owner`), or handed to another for good (its last `unit_owner` row from this country, and not one it
    has lent) - but not one in service at the start and gone in the record's first week, as the AI's first days shape
    its forces (`CWikiUnitPage.Passing`), nor one that never held a brigade, ship or group (`CWikiRecord.HeldAny`), the
    AI's units of nothing made and removed within the hour (*Categories*): the lead's count of those merged, disbanded
    or handed over leaves them out, as do the folds and the infobox's "Former units" (the user's word, 3 December 2026;
    before, the BlackICE game's Germany had "119,531 more" merged, disbanded or handed over, and has 1,111). By the headquarters it served under last (its last `unit_parent` to one, else
    the one it was made under): a fold a headquarters, those in service in the tree's order, then those gone, the
    highest kind first and then by the day each went; each fold holding the headquarters as a link - "still in
    service", or how and when it went itself - and a timeline of short dates (15 shown) of its units, each with its
    kind where it is not a division and how it went: "merged into" the unit its brigades went to in that hour
    (`brigade_moved`), "passed to" a country, "disbanded", or a loss in words with where - the encirclement it was lost
    in (`pocket_unit`), else the battle of its own kind (land, naval, air; else any) it fought that ended within a day
    before it went, else the province: "destroyed with no way to retreat in the Diredawa pocket", "sunk in the Fourth
    Battle of the Bab al Mandab", "cut off and lost at Mombasa". Those under no headquarters are a fold a kind
    ("Headquarters under no other", "Divisions under no headquarters", "Fleets", "Air wings"), a year a fold inside
    for more than 15. Every fold open for 25 units gone or fewer, else every one shut.
  - **Where its divisions went** (2026-12-04, section 5b), in its statistics where some division is gone: a Sankey
    diagram of every division of the history above and every one in service today, lent ones too - on the left by when
    it was raised (in service as the record began, or the year), on the right by its fate: in service, destroyed (lost
    in the field however it fell), lost at sea (`Sunk`, `PassengerLost`), lost with its country (`Annexed`, `Exiled`),
    merged or disbanded (by its country or an event), handed over; a band each pair, its count on hover.
  - Names are shown without the colour escapes a mod writes in them (`§Y2. Infanterie-Division§W`). It reads the
    game's units once and the record's tables by their indexes: the base game's 1942 Germany (266 units, 134 gone)
    builds in 2 ms once the record is read, the United Kingdom (151 units, 653 gone) in 6 ms.
  - **Filters** (9 December 2026; `CWikiOobFilter`, a `CWikiFilterBar` on the page - section 5, *The filter bar*), a
    reading aid: a bar under the lead whose choices combine and apply to the order of battle now, the history of units
    gone and the chart of where its divisions went alike; the lead stays the country's. Every unit - one in service, and
    one of the history - is read the same way (`CWikiOobFilter.Item`), and the filters are the address's query
    (`wiki://oob/GER?kind=land&status=destroyed&type=armor_brigade&under=4994&name=panzer`), so that a choice opens that
    address in the tab: Back undoes it, a link or the savegame tool carries it, the tab keeps it while it shows the page,
    and nothing of it is saved with the game (tabs are not). The page's own address is its filters as read - the tag in
    capitals, a kind or a state in lower case, the keys in order (`CWikiQuery`) - so one choice is one address.
    - **A view is the page itself to what is kept of it** (9 December 2026). The bar, the tab, Back and a link keep the
      view's address; what belongs to the page and not to a view is kept under the page's **identity**
      (`CWikiAddress.Identity`: the address as it stands, without its query - `wiki://oob/GER` for
      `wiki://oob/GER?kind=land`): its talk (`CWikiNotes.TalkOf`, `wiki://talk/oob/GER`, and the key a note is kept
      under, `CWikiNotes.Key`), the talk section of a page saved, the id a mod's article adding to it is handed
      (`CWikiModPages.Extend`: `GER`), its categories, its stories and its place among the pages a name is shared by
      (the "For other uses" hatnote). A talk address holding filters, `wiki://talk/oob/GER?kind=land`, is the page's own
      talk (`CWikiNotes.Subject`). Until then each choice was another page to all of these: picking "Land" led the Talk
      tab to an empty `wiki://talk/oob/GER?kind=land`, a note written there was kept in the save under that address and
      seen nowhere else, and a mod's article was handed `GER?kind=land`. Which kinds read a query as filters is one rule,
      `CWikiQuery.Filters` - an order of battle's alone; any other kind's id is read whole, a `?` in it too (a search's
      text, an article's name) - so a page given filters later is named there and is one page to its notes at once.
      What the window keeps by the view's address stays the view's: the folds opened, a tree centred and its chosen
      box, a page saved (its file named by the view, section 5).
    - **Kind** (`kind=land|naval|air`, buttons): land is the divisions and every headquarters, naval the fleets, air the
      wings.
    - **Status** (`status=`, a list): `service`, in service; `gone`, any way; and the ways the chart of where its
      divisions went tells apart (`CWikiOobFilter.Fate`, one rule for both now): `destroyed` (lost in the field however it
      fell), `sea` (`Sunk`, `PassengerLost`), `country` (`Annexed`, `Exiled`), `merged` (merged, disbanded, by an event, a
      rising over, not said), `handed` (to another country for good).
    - **Type** (`type=<key>`, a list): a type of brigade, ship or group as the unit files name it, listed by its name in
      the game's words - its key as written where it has none - sorted by name. A unit in service passes by what it holds
      now; one gone by every type it ever held (`CWikiRecord.BrigadesOf`, `brigade_created`'s type), so a division merged
      away is still the infantry division it was. **A headquarters has no type**: BlackICE gives each headquarters its
      own brigade type ("10th USAAF HQ"), which crowded the USA's list on its 1952 save before they were left out, and no
      reader looks for one; a type filter keeps headquarters only as the tree's shape.
    - **Under** (`under=<unit id>`, a list): what a headquarters commands at every level - a unit in service by its
      place in the tree; one gone by the headquarters it served under last, and that one by the one in service above it,
      else - gone too - the one it served under last, else the last the record told it under (`CWikiRecord.ParentOf`).
      The list is the headquarters in service in the tree's order, a step in a level, each followed by those gone that
      served under it last (the history's order: the highest kind, then by when it went), then those gone under none in
      service - so an annexed Germany's history is still filtered by its theatres. The headquarters chosen is shown as
      the tree's shape, not counted as one of its units.
    - **Name** (`name=`, a box; Enter opens it, a cross clears it): words of a unit's name, or of its commander's for one
      in service - the record does not keep who led a unit gone - case and accents aside, as search reads them
      (`CWiki.Fold`). A headquarters whose name matches is shown with those under it that also match, not all of them.
    - **What is shown.** A unit in service is shown where it passes every filter, and so is every headquarters above one
      that does, to keep the tree's shape: a headquarters' fold, box and counts hold only what passes, and a fold or a
      box of none goes. The history's folds are of the units gone that pass, a headquarters' fold where any that served
      under it last does; a gone headquarters is an entry itself only where it passes. A unit lent out shows where it, or
      anything lent with it, passes - never under a headquarters chosen, being another's. The chart of where its
      divisions went is of the divisions that pass, a note under it saying so. *The army as a list* opens where 60 or
      fewer units pass. Where nothing passes, the page says "No unit is left by these filters." A unit in service is
      told apart as itself, not by its id: BlackICE's carrier air groups may share one - eighteen "2nd CAG" of the USA's
      on its 1952 save, id 44227 - and the first form, by ids, showed all eighteen where one's commander was searched for.
    - **The counts.** Each choice is counted with the other filters as they are, as a shop's are: BlackICE's 1952 USA
      "Land (2,071)", its Germany "Armor (78)"; a list offers only the types and headquarters some unit would show under, and the one chosen.
      Under the bar, "176 of 2,698 units in service and 9 of 5,113 gone shown" - "86 of 3,103 units shown" where all are
      in service or all gone - and "Reset filters", the page unfiltered. A key the page has not, or a choice no filter
      offers (`kind=sea`), is left out and told in red under the bar, the rest applied.
    - **When there is a bar**: an order of battle of 16 units or more (`FiltersFrom`, those in service and those gone),
      or one filtered by its address; a smaller one has none.
    - *Measured* on BlackICE's 1952 save (9 December 2026, the savegame tool, the record read): the USA (2,698 units in
      service, 5,113 gone) unfiltered in 112 and 126 ms (150 before the filters), Germany - annexed, 3,103 units gone -
      in 103 and 78 ms (98 before), the page otherwise the same line for line; filtered, 60 to 95 ms - `kind=naval` 82,
      `kind=land&type=armor_brigade` 84 (176 divisions in service, 9 gone, 369 boxes), `name=patton` 95 (his Seventh
      Army and a wing led by Oliver Patton Echols), Germany's `kind=land&status=destroyed` 70 and `under=205` 60. The
      first page made on a fresh record, reading the record, took 2.08 to 2.12 s before and 2.18 to 2.34 s now - the
      types every unit gone held, read once. The page is made beside the
      frame as any other, so a choice shows the page before until its own is made.

- **Event**, `wiki://event/<id>` (`CWikiEventPage`), for every event the record saw fire that is not hidden (below):
  laid out as an encyclopedia's article on a historical event (proposed here, 4 December 2026): the event's picture in
  the infobox, as a Wikipedia article on an event has one, and its effects under Consequences. Its firings are the record's `event` rows, each with its answer from `event_answer`
  (`CWikiRecord.EventFirings`, made once for the record): **an answer is the first of its country's to that event that
  no earlier firing took** - a firing waits for its answer as the game queues them, so the AI's answers go one to each
  firing, and an event fired again while a person's window was open (which opens no second window and is answered
  once) leaves the later firing unanswered. An answer to a firing before the record began is no firing's.
  - **Infobox**: the event's picture, found as its window finds it (`CEventWindowLayout.PicturePath`:
    `gfx/pictures/events/` + `picture` + `.tga`, through the mod's layers; none where it names none - the window's
    "no image" sprite is not drawn here), scaled to the box's width where it is wider (the base game's are 446 by 203);
    its title; the date - or, fired more than once, "Fired: 4,366 times", "First", "Last"; the country or countries it
    fired for, each a flag and a link, six and "+N more"; the province it named, up to three, else their count; the
    outcome, where it offered a choice - the option chosen, or the three most chosen with how often; and, fired once,
    who answered (`event_answer.by`: "The AI", "A player", "Time ran out"; nothing for a record from before 4 December
    2026, which did not keep it).
  - **Lead**: "**Anschluss of Austria** was an event of 9 March 1938 for Austria. Austria, run by the AI, chose “Become a
    part of the Greater Reich”." - "The player of …" for a person's choice, "Left unanswered, it took its first option,
    …, when its time ran out.", and "… chose …" where who is not known; "It awaits an answer." for one open in a
    person's window now. Fired again: "**Surge of Volunteers** is an event that has fired 74 times since 11 January
    1936, last on 15 October 1939, for 44 countries." (three countries or fewer by name), and "The option most chosen was
    … (N times)." or "Each time, … was chosen."
  - **Background**, from the game's files, as the record does not say what fired it: "It fires only when something sets
    it off - an event, a decision or the game itself - never of its own accord." for an `is_triggered_only` event, else
    "It may fire of its own accord on any day its conditions hold."; then the events (by an option or their `immediate`)
    and decisions whose effects fire it, at any depth, six and "N others" - "In the game's files it is fired by the
    decision “Anschluss of Austria”." - an event a link where it has a page. An `on_action` or a Lua script that fires it
    is not searched.
  - **The event**: its text, a paragraph a line of the file.
  - **Options**, where it has two or more: a bullet each in the file's order, the chosen in bold with a muted "— chosen",
    or "— chosen N times".
  - **Consequences**: what its `immediate` block did as it fired ("As it fired:"), then the effects of each option
    chosen - under the option's name where several were, with how often - a bullet a line, as the option's tooltip words
    them but **told as the script writes them, never reckoned against the game as it stands**
    (`CScriptWords.AsWritten`; `scripttext.md`, section 4): a line the tooltip leaves out where it would change nothing
    today - a war declared on a country at war with it now, a core held, a modifier had - is said; a figure the game
    scales is the script's own; a modifier's "until" counts from the hour it was answered; and an effect whose words
    would need the game as it stands is written as the script writes it - the provinces or countries a block runs over
    (`any_owned = { … }`), a scope or a country found from the game or from FROM (`relation = { who = FROM value = 10 }`),
    a revolt's size. **Where the original's words leave a reader guessing, the Wiki words the line itself**
    (`CScriptWords.Prose`, `CEffectProse`, 5 December 2026; the game's tooltips keep the original's, `scripttext.md`,
    section 4): a loss by how much - "Germany loses 10 in neutrality", where the original says "loses -10"; a country's
    own figure with the country named - "Germany gains 5 dissent." for the original's "Gain 5 in dissent.", and so
    manpower, national unity, money and the goods, war exhaustion, and the ruling party's organisation and popularity
    ("The ruling party of Oman loses 5 popularity."); "every country" for the threat on `ALL`; a core given or taken in a
    province ("Turkey gains cores on Iskenderun, Kirikhan, Antakya." - folded only while one country's, so that two
    countries given cores in one province are a line each: `scripttext.md`, section 4); a building by levels ("Leningrad loses 3 levels of
    Industrial Capacity."); and revolt risk, a province's manpower and leadership, a technology and an ideology's loss
    by how much. **A region's effects** - `add_core`, `remove_core`, `secede_province` and `change_controller`, each
    naming its country by tag, or by THIS where the root is a country - are said in words, a country named a second time
    "it": "Andalucía becomes core territory of Nationalist Spain.", "Vievis passes to Soviet Union and becomes its core
    territory." Any other effect in the region, or a country named by FROM, leaves the region's line as the script writes
    it (`Sudetenland: add_core = FROM`). Left as the original's, imperative and with no subject but not in doubt:
    "Declare War on X.", "Alliance with X.", "Cede X to Y.", "Gain casus-belli on X.", "Release X as a independent
    state.", "Get Garrison in X."; and a scope's head stays before a line that now names the country too: "(France):
    France loses 3 in neutrality." On the base game's 1942 save the lines still written as the script writes them, over
    its 48 decision and 89 event pages, are the blocks over the game as it stands alone (`capital_scope = { … }`,
    `any_country`, `random_owned`, `any_owned`, `any_controlled`). Keys, the Wiki's (`w.Text`): `WIKI_EFFECT_GAINS`
    "$COUNTRY$ gains $VALUE$ $WHAT$.", `WIKI_EFFECT_LOSES` "$COUNTRY$ loses $VALUE$ $WHAT$.", the figures' names
    `WIKI_EFFECT_DISSENT`, `_MANPOWER`, `_NATIONAL_UNITY`, `_WAR_EXHAUSTION`, `_MONEY`, `_CRUDE_OIL`, `_RARE_MATERIALS`,
    `_SUPPLIES`, `_ENERGY`, `_METAL`, `_FUEL`, `_ORGANISATION`, `_POPULARITY`; `WIKI_EFFECT_PARTY_GAINS` and `_LOSES`
    "The ruling party of $COUNTRY$ gains $VALUE$ $WHAT$."; `WIKI_EFFECT_EVERY_COUNTRY` "every country";
    `WIKI_EFFECT_ADD_CORE`, `_ADD_CORES`, `_REMOVE_CORE`, `_REMOVE_CORES`; `WIKI_EFFECT_BUILDING_GAINS`, `_GAINS_ONE`,
    `_LOSES`, `_LOSES_ONE`; `WIKI_EFFECT_REGION` "$REGION$ $WHAT$."; `WIKI_EFFECT_REGION_ADD_CORE`, `_REMOVE_CORE`,
    `_SECEDE`, `_CONTROLLER`, each with an `_AGAIN` for "it"; `WIKI_EFFECT_AND` " and ", `WIKI_EFFECT_COMMA` ", ". The
    rest - neutrality, threat, officers, a technology, revolt risk - are the localisation's own keys, their direction
    chosen by the figure's sign and the figure given without it. Fired more than once, a grey line under each says
    whose firing and which day it is worded for ("As worded for Yunnan on 11 January 1936, the first time."). Fifteen
    lines, then "Show all". Then "Events it fires: …", each a link where it has a page. An option that says nothing
    "Its effects tell nothing of themselves." - several that all say nothing (BlackICE's "Choose your Focus", its seven
    foci flags and variables) one sentence for them all; an event never answered, no section.
  - **Firings**, fired more than once: a sortable table, 15 shown - date, country (flag and name), province where any
    named one, the choice where it offered one, who answered where the record kept it; "–" for none.
  - **Its words are exact for the day it fired, or as written.** Title, text and options are the localisation's, a key
    nothing localises shown as it is (`EVTDESC146888`, an option's `EVTOPTB_NOWHERE_1` - until 4 December 2026 the
    country's history named such an option "Option 2"). Of an event's `$VARIABLES$` (`events.md`, section 11) only
    those the record gives for that firing are filled (`CWikiEventPage.Variables`): the country's name and adjective,
    which never change; `$YEAR$`; the province's name where it is still the map's own (`PROV<id>`) - an event may rename
    one, which nothing records - its region and continent, and `$OWNERNAME$` from the record's changes of owner (the
    first change after the hour gives who held it then; none where one was made in that very hour). FROM, `$CAPITAL$`,
    `$MONARCHTITLE$`, the last battle's losses and the last pride sunk stay as written. A text fired for several
    countries is filled where every firing words it alike, else left with its variables (a page titled "Export of Zinc
    to $FROMCOUNTRY$"); a country's history words each firing its own.
  - **Hidden events have no page** - no entry in a country's or a province's history, no search result, no category -
    the Wiki's own rule (`CWikiEventPage.Shown`), the original hiding none (Their Finest Hour has no `hide_window`; every
    event fired for a person opens its window): **an event is shown where its window has something to read - a title in
    words (localised, or written out in words in the file, not a key nothing localises such as `EVTNAME990000`) and
    either a text in words other than its title or a choice of two options or more.** So BlackICE's utility events, its
    `OMG`'s "buildings tech variable based event" (no text, one option), "Whatever" and "HIDDEN TECHS" (their text their
    title) have none: in its game of 1936-1940, 51 of the 1,345 events fired, 3,802 of 17,145 firings; it also leaves
    out a few with a window of a title and an OK alone - "USS Enterprise is Launched!", the mod's six carriers' and
    battleships' launches, "Giant Infrastructure Project" (its text a key the mod never wrote). The base game's 1936-1940
    game: none of its 70.
  - **Categories**: "Events of 1938", the year it first fired in (`events-1938`), and "Events of Germany"
    (`events-GER`), each country it fired for where those are three at most - a random event of every minor's would
    end its page with a line of forty categories. A category's table: event, first fired, country (its flag, or a
    count), times fired; the first to fire first. A year's page lists its category under *See also*; search finds an
    event by its title (kind "Event", its first year beside it); a disambiguation page says "an event of Germany, 1938".

- **Decision**, `wiki://decision/<name>` (`CWikiDecisionPage`, 5 December 2026), for every decision the record saw taken
  that the game declares and whose `<name>_title` the localisation gives in words - the hidden events' twin: one with no
  title, a mod's bookkeeping (most of BlackICE's 4,168), has no page and is never named by its key as if it were one; it
  is counted where decisions are listed. Its takings are the record's `decision` rows with who took each
  (`CWikiRecord.DecisionTakings`, made once for the record; `by` from 5 December 2026, `playthrough.md`, section 3).
  Laid out as an article on an act or a treaty, after the event's page:
  - **Infobox**: no picture of its own - a decision has none, a row's icon the file's one `info_icon` - so **the flag of
    the country that took it**, the first where several did; its title; "Taken: 25 March 1938" - or "Taken: 74 times",
    "First", "Last"; the country or countries, each a flag and a link, six and "+N more"; and, taken once, who took it
    ("The AI", "A player"; nothing where not known).
  - **Lead**: "**Anschluss of Austria** was a decision taken by Germany, run by the AI, on 25 March 1938." - "… by the
    player of Germany …", and "… by Germany …" where who is not known. Taken again: "**X** is a decision that has been
    taken 74 times since 1 January 1936, by 12 countries, first on … and last on …." (three countries or fewer by name),
    the record's first day as the start; then "The AI took it each time.", "A player took it each time." or "A player
    took it once, the AI twice." - only where the record kept who for every taking. A `major` one: "It is a major
    decision, which the game announces to every country when it is taken." (`messages.md`, section 2).
  - **The decision**: its `<name>_desc`, a paragraph a line - as the diplomacy screen's tooltip; a key nothing localises
    shown as it is.
  - **Consequences**: its effects as the event page words an option's - for the country that first took it, on that day,
    as the script writes them (`CScriptWords.AsWritten`), fifteen lines then "Show all", "As worded for Germany on …, the
    first time." under them where taken more than once; then "Events it fires: …", each a link where it has a page.
  - **Times taken**, taken more than once: a sortable table, 15 shown - date, country, who took it where the record kept
    it for any; "–" for not known.
  - **Categories**: "Decisions of 1938" (`decisions-1938`), the year it was first taken in, and "Decisions of Germany"
    (`decisions-GER`) for each country that took it where those are three at most; a category's table: decision, first
    taken, country, times. Search finds it by its title (kind "Decision", its first year beside it); a disambiguation
    page says "a decision of Germany, 1938" or "a decision first taken in 1938" - the base game's Anschluss is an event
    and a decision of one title. "Random article" may lead to one.
  - **Linked from**: the day's page ("Germany took the decision “Anschluss of Austria”."), its year's *See also*, the
    country's history ("Decision: …"), the event's *Background* that it fires, and the mod's table of its decisions.
  - **A country's "Decisions" section**, after its history (`CWikiDecisionPage.CountrySection`): the decisions with a
    title it took, a sortable table - decision, first taken, times, who took it ("A player and the AI" where both did;
    "–" where any taking's is not known) - those with none one line, "And N with no title, taken M times in all.", and a
    link to the list.
  - **The list**, `wiki://decisions` ("List of decisions taken"), in the lists' index under *Other indexes*: every
    decision with a page, the first taken first - decision, country (a flag, or a count), first and last taken, times,
    and "Major" where any is; the untitled one line.
  - The base game's 1942 save (read from the install's root, so that the base game's `localisation/events.csv` - where
    28 of Their Finest Hour's 62 decisions have their titles - is read): 48 decisions taken once each, every one with a
    page; its record is from before 5 December 2026, so who took them is not said. Not built: the requirements in words
    (an as-written condition mode), who may take it today, when it became possible (a `decision_open` table for played
    countries), the events it set off (a `cause` column on `event`), main-page hooks for major decisions, and a mod
    column on the list.

### 4.1 Lineage, war diaries and the places' history (2026-12-04)

Proposed here on 2026-12-04, all from tables the record already kept -
nothing was added to it. Each a section of its own, called with one line from its page's `Build`.

- **Battle honours** (`CWikiLineage.Honours`), a unit's: every battle over that its camp won and it fought in, named by
  place and year ("Pinerolo 1939", "Qara 1941–42"), a place and year once, linked to its first battle, a paragraph a war
  ("War of German Aggression: **Copenhagen 1939**, Valence 1939, ..."). In bold - "Honours in bold are emblazoned", as
  Wikipedia lists a regiment's - at most ten: those in which its fire took most strength off the enemy
  (`battle_unit.strength_dealt`, a land battle's made thousandths by `CWikiRecord.Dealt`), none where it dealt nothing.
  A plain section: no flag or scrolls drawn, to keep the Wikipedia look. The rule behind its heading's "[?]".
- **Lineage** (`CWikiLineage.Lineage`), a unit's, bullets in the terse form of a US Army lineage, each verb from one table
  alone: "Constituted 23 September 1939 at Berlin as the 14. Panzer-Division, under the IX. Armeekorps" (`unit_created`;
  a unit of the record's first day "In service at the start of the game as the …", never constituted); "Assigned … to"
  and "Relieved … from assignment to" (`unit_parent`: stays of a week or more, a return to the same within a week one
  stay, the first week's shaping left out - `CWikiLineage.Assignments`); "Redesignated … as" (`unit_renamed`); "Passed
  … from A to B" (`unit_owner`); its end (`unit_removed`): "Consolidated … with the X" (merged, the unit its brigades
  went to), "Destroyed … in the Warszawa pocket" (`pocket_unit`), "Sunk … at X", "Disbanded …". 25 shown.
- **Assignments** (`CWikiAssignments`), a division's: the same stays as a table - from, to, the days between the two
  dates in the game's calendar, which has no 29 February (3 September to 10 December is 98 whatever the hours; before
  4 December 2026 whole spans of 24 hours, 97 where the stay began later in the day than it ended) - with the
  command above each as it stood the day it began, a column a level (corps, army, army group, theatre command), each
  headquarters' own by `CWikiLineage.ParentAt` (its last `unit_parent` by then, else the one it was made under).
- **War diary** (`CWikiWarDiary.Add`; a fleet's "Log"), a unit's own record day by day, a month a fold - the last open,
  a division's men on the 1st beside its label - each row one fixed sentence with the hour it was told and where the
  unit stood then: "14:00, Briançon: attacked the Italian positions in the First Battle of Pinerolo; thrown back."
  - its making ("raised", "in service as the game began"); its moves (`unit_moved`) - a day's moves with nothing between
    them one line from where the first began, "moved to Vercelli." ("sailed to" a fleet's); a wing's flights none, its
    changes of base its orders;
  - its fights (`battle_unit`), at the hour its part ended - the record keeps no hour a unit joined one - by the
    engagement's side and winner: attacked the X positions; broke through / thrown back; held against the X attack /
    driven back by it; at sea and in the air "fought the X fleet / X aircraft; won / lost the engagement"; struck X
    troops, shipping, ground targets; came under X air attack; a part ended before the engagement did, the unit not gone
    then, "left the fighting";
  - orders (`unit_mission`, a wing's and a fleet's - a fleet's moves aside), passages (`unit_carried`, both ends),
    commanders (`unit_leader`), hands (`unit_owner`), names (`unit_renamed`), a fleet's ships sunk and those it sank
    (`ship_sunk`), and its end, as its fate says it;
  - days with nothing told, two or more, one line - "18–30 September: at Vercelli." - where it stood all through them
    (a wing whose flights took it elsewhere, none); whole months with nothing told one fold of their own, "February
    1936 – August 1939", nothing told, at Kiel.
- **Patrols**, a fleet's and a ship's (a ship's through each fleet it sailed in, its fleets' roads while it was in them):
  each from leaving a port - a land province - for the sea to entering one, numbered, with its port out and back, its
  days counted as a battle's (both ends), its fleet's battles on it, and one not ended in port "Sunk 3 May 1941",
  "Merged … into X" or "At sea". A sentence: "It has put to sea six times. The longest patrol, the first, lasted 25
  days, …". A **ship's page** has the same and a log of its own: joining each fleet, its fleets' moves and battles
  while it was in them, its sinking.
- **Strength, losses and brigades by month** (`CWikiReinforcements`), in a division's statistics: its men on the first
  of each month (`unit_month`), the men it lost in the month by every cause (`losses`, the row written at the next
  month's turn), the brigades made in it after its first day or moved in, and moved out to which unit
  (`brigade_created`, `brigade_moved`). The replacements a month brought are not kept, nor any brigade's loss, and not
  worked out from the others: a brigade joining brings its own men.
- **Opposing forces** (`CWikiOpposingForces`), a battle's, after its background: each camp's units that fought, under
  the headquarters each stood under at the battle's first hour and theirs above as they stood then, two columns of one
  row, a line a unit indented by its depth (no-break spaces, so the indent is kept drawn and saved); 40 lines a camp,
  then "and N more units". None where no unit had a headquarters: the order of battle says it all. A battle at sea's
  (7 December 2026) names below each fleet, one level deeper on a line of its own, the ships that fought in it - each a
  link to its page, its type after it greyed as the game names it, "Hood (Battlecruiser), Renown (Battlecruiser)",
  capital ships first - from the same list as its order of battle (*A battle at sea's ships*, section 4); the line is the
  fleet's and is not counted among the 40. A battle at sea whose fleets had no headquarters has the section too.
- **A province** (`CWikiProvinceHistory`): "Changed hands" in the infobox (`province_controller` rows, every change,
  peaceful or not); **Owners** ("Rulers" until 6 December 2026, when it became a subsection of the page's History,
  *Province* above) - each holder from the record's start and from each change, to the
  next, whole days, whom it was taken from, and **taken in** the battle of an engagement there that ended in the hour it
  changed hands, else nothing - so a province taken by a division marching in a day after the fighting names none, and
  the column is left out where no row names one: in the base game to 1940 Daroca's 19 changes of hands name none;
  **Units** - every land unit and fleet the record saw there (made there or moved in; an air unit's flights not), first
  there and last left, 500 at most, and **its worst day**: of the days units were lost there (a loss by the memorial's
  rule - not merged, disbanded or removed by an event, nor a rising's units as it ends), the most, two or more; and a
  hatnote to each siege of it, which leads to its pocket: "For the siege of 1941–42, see the Novgorod pocket."
  (`WIKI_HATNOTE_SIEGE_POCKET_OF`).
- **Trivia** (`CWikiProvinceHistory.Trivia`, one helper, a bullet a line of the section "Notes" in the page's Trivia
  chapter - *The Trivia chapter*, below): a province that changed hands four times or
  more within 30 days, the most such, "Between 11 and 23 October 1939 Warszawa changed hands five times - by
  Wikipedia's lights, an edit war." Never in the lead or infobox, so that the Wiki looks serious.
- **A siege** (`CWikiSieges`): the province an encirclement is named after (`pocket_started.province`, its most victory
  points as it formed), where it has victory points and was held inside the pocket 30 days or more (`SiegeDays`, both
  ends counted): from the day it formed to the day the place changed hands, the pocket ended, or today. Titled "Siege of
  X" - with its years where another siege of the place or a battle of the game's ("Siege of X", section 2) shares the
  name. **It has no page of its own** since 6 December 2026: `wiki://siege/<pocket>`, `EWikiKind.Siege` and
  `CWikiSiegePage` are gone, and every link to a siege - the list of the longest sieges, the longest-siege story, a
  province's hatnote - opens its pocket's page (`CWikiSieges.Address`), keeping its "Siege of X" title. The pocket's
  lead ends with the sentence of the siege (`CWikiSieges.Told`): "The siege of Novgorod, worth two victory points,
  lasted 101 days: it passed to Germany on 2 March 1942." (`WIKI_POCKET_SIEGE_PASSED`; `_FELL_IN` "... it fell to C on
  D, in the BATTLE." where a battle there ended in that hour; `_HELD` "..., as long as the pocket."; `_NOW` "... has
  lasted N so far."). The page had held nothing the pocket's did not, bar how long the place held out and how it fell:
  the units lost there, its battles and its days were the pocket's already. The base game to 1940 holds one siege (La
  Coruña, 69 days); BlackICE to 1945 three (Petrozadovsk 36, Gaza 33, Madrid 30). **An old `wiki://siege/<n>`** - a
  tab kept in an enhanced save, a link in the player's article - is still read: it parses as a redirect to the pocket,
  `wiki://redirect/pocket-N/siege/N`, and is never written (section 3, *A kind made no more*); the pocket's page then
  says "(Redirected from Siege of X)" where the record holds a siege for that pocket, nothing otherwise.
  `wiki://talk/siege/N` is the pocket's talk page, and a Talk note kept under the siege's address is moved to the
  pocket's as a save is read (section 8).
- **Lists** (`CWikiPlaceLists`, at `wiki://list/<key>` beside the registry's, and on its index): the most fought-over
  places (`most-fought-over`: provinces by land battles, with how often each changed hands - the bombing raids that put
  Leer and Köln first in BlackICE's count of every battle left out), capitals that never fell (`capitals-never-fell`:
  today's capitals of the countries holding land, never changed hands since the record began and held by their country,
  by land battles there and then victory points), and the longest sieges (`longest-sieges`), each "Siege of X" opening
  its pocket's page.
### The memorial (2026-12-04)

The playthrough's losses of units, ships and air wings (`CWikiFallen`, read once a record, `CWikiRecord.Fallen`). **No
commander is among them**: the game kills none in battle, and a commander appears only as a unit's last commander or as
the record's `leader_left` tells, "left service". Nothing was added to the record: `unit_removed` already carries the
province, the reason (`EUnitRemoval`) and the leader of every removal.

- **What is a loss**: a division or an air wing removed for a reason that is a loss - not merged, disbanded or gone
  unexplained (as every page counts one), nor removed by an event (`Script`: BlackICE's events take divisions away by
  the hundred as they reorganise an army - 58 of Germany's 59 "lost" divisions by 1942) nor a rising's dispersing; and
  every warship on `ship_sunk`, a convoy's made for a raid aside. **A fleet is told by its ships**: a fleet leaving the
  game lists every ship still in it as sunk (`CCombatRetreat.RemoveFromGame`), so a ship told sunk with neither a battle
  nor a firer is lost as its fleet was, in the same hour - with its base, with no way to retreat - and a fleet merged,
  disbanded or removed by an event loses none; one gone with no fleet leaving was an event's `remove_brigade`, no loss.
- **Tied only where the record ties it** - every tie the same hour, as the tick removes and records in one hour: the
  engagement a unit left in the hour it went (`battle_unit`, written as a unit leaves a battle; of two, the one at the
  province it went in), a ship's `ship_sunk.battle`, the encirclement (`pocket_unit`), and a passenger's carrier - the
  fleet or air unit it last boarded and never left (`unit_carried`), gone in the same hour - with the battle that fleet
  lost a ship in. **Its war**: the battle's, else the encirclement's, else a raid's (a raider's ship sunk by escorts),
  else the one war its country was fighting then - against the sinker's country where the record names one; else none,
  "Not tied to one war". Its cause is the reason worded as the unit's page words it ("Destroyed with no way to retreat in
  the Battle of Mega", "Lost with the 1st Fleet, which was carrying it"; a ship "Sunk in the Battle of …").
- **Roll of honour**, `wiki://memorial/GER` (`CWikiMemorialPage`; the country's infobox "Roll of honour: 412 lost"):
  a section a war, its losses in a sortable table in the order they fell - date, name, type, place, cause, last
  commander - the losses of no one war after, then the commanders who left service.
- **Memorial wall**, `wiki://wall/5` (`CWikiWallPage`; "Main article:" at the head of the war's casualties): each
  country's divisions, air wings and ships lost, then both sides' losses in the order they fell, a fold a month (the
  latest open) past forty.
- **A lost unit's page** (`CWikiObituary`): a section "Loss" saying what the lead's end does not - the battle it fell in,
  its place among its battles and the day it joined it, the others of its country lost in that battle, the fleet that
  carried it, its last commander where the page names more than two - and nothing where the record ties no more.
  **"Last stand"** instead, its rule behind its heading's "[?]", only for a division destroyed with no way to retreat in a land battle it
  was defending, in the province it stood in, having defended in two of that battle's engagements or more and attacked
  in none. A sunk ship's: its fleetmates sunk beside it, the divisions lost aboard, its fleet's commander then.
- **Lists of shipwrecks**, `wiki://shipwrecks/1941-05` (`CWikiShipwrecksPage`): a section a day, each ship with its
  country and a line ("The ship of the Home Fleet (Destroyers) was sunk in the Battle of … by Z 1." - the type as the
  game names it, in brackets, a type's name maybe plural; a month outside the record's, `2000-01`, no page; the divisions aboard told
  on the last of its fleet's ships), the convoy ships of the month counted, not listed. Since 6 December 2026 the lists
  count the sunk alone, by the ship's end above (*Ship*), and name ships: a month's page has an infobox - warships sunk,
  convoy ships sunk, the first and the last sunk, named and linked with the day, and a band "By country" with each
  country's count - and its lead names the capital ships sunk (unit file `capital = yes`), five at most, else counts
  them. Their index `wiki://shipwrecks`: its lead names the first and the latest ship sunk; its infobox warships sunk,
  convoy ships sunk (every raid's escorts and transports before, less after), first and latest sunk, and the worst month
  where one month alone lost the most. Keys `WIKI_SHIPWRECKS_LEAD_SUNK`, `WIKI_SHIPWRECKS_CAPITAL_ONE`,
  `WIKI_SHIPWRECKS_CAPITAL`, `WIKI_SHIPWRECKS_CAPITAL_N`, `WIKI_N_CAPITAL_SHIPS`, `WIKI_SHIPWRECKS_INDEX_LEAD_ONE`,
  `WIKI_SHIPWRECKS_INDEX_LEAD_NAMED`, `WIKI_INFO_WARSHIPS_SUNK`, `WIKI_INFO_CONVOY_SHIPS_SUNK`, `WIKI_INFO_FIRST_SUNK`,
  `WIKI_INFO_LAST_SUNK`, `WIKI_INFO_LATEST_SUNK`, `WIKI_INFO_BY_COUNTRY`, `WIKI_INFO_WORST_MONTH`; the old leads
  `WIKI_SHIPWRECKS_LEAD` and `WIKI_SHIPWRECKS_INDEX_LEAD_SINCE` ("sunk or otherwise lost") are no longer used. The index
  comes with the **naval trivia** (`CWikiNavalTrivia`, a section "Trivia" through one helper to be moved
  onto a shared trivia chapter): the ship hit in most battles and never sunk (on no row of `ship_sunk`, as the story of
  ships hit and never sunk has it - not one taken away by an event or with its fleet either), the one sunk soonest after it entered
  service, the largest fleet that never fought - each only where one holds it alone.
- **Lists at sea and in the air** (`CWikiSeaAirLists`, under `wiki://list/`, a section of their own in the lists'
  index): divisions lost at sea (reason "lost with the ships or aircraft carrying it", its carrier a fleet, or lost in
  a sea zone where no carrier is told; no "all hands" - the game keeps no crews); sea zones by ships sunk (warships sunk
  there, convoy ships its raids sank, raids, battles; a sea zone's page "Losses at sea" and its rank); air wings by
  warships sunk (credited to a group of the wing's, as its page counts them); and ace air wings - **500 points of air
  strength shot down or more**, as a wing's page's "Shot down" counts it (air battles, and its guns under a bombing),
  never aircraft or kills.
- **A province's airfield** (`CWikiPlaceLosses`): every wing that stood there a day or more at a time, as a wing's page
  counts its bases. **A land battle's "In the air"** (`CWikiSkyOverBattle`): the air battles and air attacks on troops
  fought over its province while it was fought - an engagement begun before it ended and ended after it began - and the
  wings in them; an order to cover the province with no fight there is no flight over it.
- **Bearers of a name** (`CWikiNamesakes`): a unit or ship sharing its name has a hatnote, "This article is about the
  second Polish ship named ORP Burza. For the other, see ORP Burza (disambiguation)." - its place among its own
  country's of the name where they were raised one after another; two in service at the start are told by when raised
  and, lost, who last led them. The disambiguation page lists units and ships in the order raised, "a Chinese division,
  in service at the start, lost in 1937, last led by Chen Jihuan".
- Checked: `tests/.../Interface/WikiMemorialTests.cs`; the base game to 1940 on this branch and BlackICE to 1942.

### The Trivia chapter

A page's last chapter, after **Statistics** and before its categories (`CWikiPage.Trivia`): what a reader may enjoy and
the encyclopedia does not lean on - rivalries, streaks, box scores, a country's black and finest days. The Wiki is
to look serious at first glance (proposed here, 2026-12-04), so none of it is ever in an infobox or a lead. Drawn as the
statistics are - its heading "Trivia" with a rule, each section a small bold heading, numbered in the contents after
the statistics' (`CWikiWindow.DrawContents`), a section with no heading - a country's list - none and no line; written by the web page (`CWikiHtml`, anchors `trivia` and `v1`, `v2`...),
the text tool (`=== TRIVIA ===`) and searched by Ctrl+F (`CWikiFind`).

**Adding to it** (`CWikiTrivia`, for any page and any group): a section is a subject, built as any section is and given
with `CWikiTrivia.Add(page, section)`, which drops it where it holds nothing; or written into by its heading with
`CWikiTrivia.Section(page, heading)` / `Say(page, heading, runs)`, so that two builders share one section. Every
section has a "[?]" by its heading giving the rule behind each figure (`CWikiSection.Explain`). `CWiki.Make` drops the sections left empty
(`CWikiTrivia.Tidy`). A section is its own method, called with one line at the end of a page's `Build`. A mod's Lua
article cannot add to it yet (`CWikiModPages.Extend` knows sections and statistics alone).

### The record book

Built 2026-12-04, proposed here. Derived from the record
alone - **nothing was added to the record or the save** - and made once for a reading of it (`CWikiRecord.Book`,
`CWikiRecordBook`): every commander's, unit's and country's battles as **bouts** (`CWikiBout`), counted by their own
pages' rules so a page's figures agree with the book's:

- a **commander's** are `CWikiRecord.LeaderBattles` - led a side, or a unit under him fought, in his service - with
  his camp's strength lost and dealt in the land engagements he was in (`LeaderInflicted`);
- a **unit's** are its rows of `battle_unit`, its camp its first row's, its strength lost of every kind and dealt on land
  (`InflictedByBattle`, a battle's dealt rounded to thousandths before it is summed);
- a **country's** are the battles it stood in one camp of (one in both left out, as its enemies' table leaves it), the
  men it lost and the men the other camp lost (`MenLostIn`), a battle still fought counting what it has cost so far.

A bout's result is its battle's victor (`CWikiRecord.Victor`) for its camp. **A battle is counted in the year it began.**

- **Year by year** (statistics of a commander's and a unit's page, `CWikiCareer`): a line a year from the first year
  with a battle to the year he left service, it was lost, or today; a commander's rank and skill at the year's end (the
  last change of `leader_rank` / `leader_skill` before it, else the value before the first change, else now); battles,
  won, lost, men lost and enemy men lost (an army's unit's; a fleet's or a wing's none). Each year rounded once from the
  exact, and the total from the exact - so a column's years may not add to its total by a man. **Bold**: the most
  battles, or battles won, of any commander of his service (any unit of its group - army units, fleets, air units) that
  year, a tie bold for each; a unit's enemy men lost too. A commander's enemy men lost are his **whole side's** - every
  unit in the engagements he was in - so they are never bold and no leaderboard ranks commanders by them: in BlackICE's
  game to 1945 a Japanese division's commander's came to 2.2 million, his corps' every battle counted. So are his men
  lost, and over the **whole** of each engagement, not only while he was in it: in BlackICE's game to 1945 Förster of the
  345. Infanterie-Division (mot) has 912,311, 636,974 of them in three battles of 1939 at the Maginot Line, where his own
  division lost 20,273. The table's note says both (2026-12-04).
- **Streaks and milestones** (trivia of a commander's and a unit's page): runs of battles won and of battles lost, among
  the battles over, **in the order they ended** (the same hour by start, then number); a battle lost ends a run of
  victories, one won a run of defeats, one **undecided neither adds to a run nor ends it**. The longest of each is told
  from three, with what ended it or that it is the present one, and how many as long came after - for a unit lost or a
  commander out of service, a run still open is not "the present one" but ran to its last battle, and the record book's
  runs tables name that battle, not "present" (a country annexed likewise). **Milestones**: the
  25th, 50th, 100th and each hundredth battle in the order begun, and victory in the order ended.
- **Rivals** (trivia of a commander's, unit's and country's page, `CWikiRivals`): two **met** where they stood in
  opposing camps of one battle (a commander by his bouts, a unit by its rows, a country by its camp); a battle of many
  counts for each pair; fighting beside is counted the same way in one camp. The enemy that beat it most often (two or
  more; up to three tied are named together, more say nothing), whom it fought beside most, and - a commander's or a
  unit's - a head-to-head table of those met twice or more, each figure a link to the list of their battles.
- **The list of two's battles**, `wiki://versus/leader-230-501`, `unit-12-345`, `country-GER-FRA`
  (`CWikiVersusPage`): a sober list article - "Battles between Rommel and Montgomery" - its lead counting them and who
  won how many, then each battle, its dates and its victor, the latest first. Each side is read as the record writes
  it - a tag in capitals, a number without leading noughts - and an address naming one subject twice
  (`country-ger-GER`, `unit-07-7`) names no page, nor do two units that never met where either has fought no battle
  (`unit-102-99999999`). **Reached by** (2026-12-04; until then there was no way there but
  typing the address): a commander's or a unit's nemesis and head-to-head table, its meetings the link; a country's
  nemesis, and the battles of each row of its *Enemies*; a war's *See also*; and a battle's own trivia, *Head-to-head* -
  "Its leading commanders, d'Astier de la Vigerie and Ricci, met in ten battles in all." - where the first named of
  each side in its infobox met in it and in one more battle or more, the count as the list counts it and its link
  (`CWikiBattleTrivia.AddCommanders`; "have met … so far" while one of theirs is still fought). Comrades have no link:
  the list is of battles fought against one another, and theirs would be empty. Since 6 December 2026, as the lists
  were hard to reach, also: a battle's *See also* (*Battle* above, `CWikiVersusLinks`); a list of two commanders' or
  two units' battles' own *See also*, the battles between their countries as at their first meeting; and a commander's
  or a unit's Rivals, "Of the enemy's commanders, X met Y most often, in N battles.", N the link - only for a single
  most-met enemy, met twice or more, and not where the nemesis sentence already names that one.
  **Casualties** (6 December 2026): a column "A–B", in the title's order as the country page's Won–lost, and a total row
  - a commander's figure his side's men in the land engagements of the battle he was in (`CWikiBout.LostRaw`), a unit's
  its own over the battle, a country's its army's men on land and under air attack (`CWikiBout.MenLost`, as its
  *Enemies* table). Shown only where both are men: two army commanders, two army units, any two countries. A battle
  still fought has "–" and is left out of the total. The column sorts by the two's sum; the totals are of the exact
  figures, rounded once; the hint says all of this. The total row carries keys of its own (the first row's, as a
  unit's page's total does) and is drawn last however the table is sorted: without them the table had a row more than
  keys and, for its first hours, did not sort at all, in the window or through the `table` command's `sort=`. `wiki://versus/country-GER-SOV` on BlackICE's 1952 save totals
  48,093,367–96,692,015, Germany's *Enemies* row for the Soviet Union (the Soviet camp being the Soviet Union alone).
- **The record book's pages** (`CWikiRecordsPage`): `wiki://records`, the index - the years, the playthrough's
  leaderboards (commanders by battles won; army units by battles won and by enemy men lost; the longest runs of
  victories) and each country's records page; `wiki://records/1941`, **Records of 1941** - a board each for army, naval
  and air commanders, army units, fleets, air units and countries, by battles won and, for army units and countries,
  by enemy men lost; and `wiki://records/GER`, **Records of Germany** - its year by year (bold the year's most of any
  country) and its records: largest victory (the other camp's men), costliest battle (its army's men), longest battle,
  longest runs of victories and defeats, its commander with most battles won and its unit with most enemy men lost to
  its fire. A board ranks the first ten places, ties sharing a place ("1, 2, 2, 4") and those tied for the tenth listed
  too, to 25 rows. A year's page links to its records under its title; the search finds the book and the years.
- **A battle's grade** (`CWikiBattleGrade`, `EWikiGrade`), in its infobox's result line as an encyclopedia's -
  "Decisive German victory" - on land alone, over, with a victor; the first rule that holds: **Pyrrhic**, the victors
  lost more men than the vanquished, **and a third or more of the most men they had** - the larger of their men as the
  first engagement began and their most at the start of a day of fighting, the two figures of the infobox's strength
  row (`CWikiBattleGrade.MostMen`, `CWikiBattleStrength`); **decisive**, the vanquished lost three times the victors'
  men or more, more than none, and won no engagement; **close**, the vanquished lost some men, and neither side more
  than a tenth more than the other - a battle in which neither side lost a man is not graded (before 4 December 2026
  it was "close"). A victory whose victors lost more men than the vanquished is **not graded where the record cannot
  give the most they had** - a save from before the days were kept, an engagement with no rows of them - since whether
  the cost was ruinous is not known; its *Result* says so. Until 7 December 2026 every victory whose victors lost more
  was Pyrrhic, however small the loss beside their force: a Battle of Zaragoza of 46,400 men against 498 (23,421 at
  most), 547 lost to 439, read "Pyrrhic Spanish State victory" - an encyclopedia's Pyrrhic victory is one that costs
  the victor so dearly that it is tantamount to defeat. It is now ungraded; one whose victors lost no more than a
  tenth more is close, as close was until then the vanquished's losing no more than a tenth more. Men are the page's
  own (a camp's army units, summed exact and rounded once; a row at a time until 7 December 2026). The figures and
  the rules are printed in the statistics' *Result*, a Pyrrhic victory's with the most the victors had ("and a third
  or more of the 17,168 men they had at most"). Every page that words a victory - the infobox, the lead, the main
  page's featured battle, a campaign's last battle, a paper's brief, a namesake's line - asks `CWikiBattleGrade.Of`;
  the maps and the categories name no grade. At sea the losses are a few ships and in the air strength, too coarse to grade.
- **A battle's trivia** (`CWikiBattleTrivia`, a battle over): its **box score** on land - each unit's men inflicted
  (`Dealt` rounded once) and lost, the most first, and "man of the match", the unit that inflicted most (ties up to three
  named together); and **In the record book** - the runs of five or more it ended, of its commanders and units; the
  milestones reached in it; and "the first German victory over Poland since the Battle of X on DATE, after N defeats",
  counted between the first countries of the two camps among the battles over and decided between them, said where the
  loser had won five or more in a row since - or "since the record began" where there was none before.
- **A country's trivia** (`CWikiCountryTrivia`): **one bulleted list under the chapter's heading, with no subheading**
  (5 December 2026; a section "Rivals" and one "Records" until then) - a line to its records page, then a sentence an
  item: its nemesis and its closest comrade (`CWikiRivals.Sentences`), and its **black and finest days**, the rules of
  both behind the list's "[?]". A trivia section with no heading has no heading drawn and no line in the contents,
  in the window and the saved page alike. The days, each a day of the calendar: most provinces lost to (taken from) a
  country it was at war with in that hour (`province_controller`, `AtWarAt`), most divisions destroyed (removed with no retreat, shattered, cut
  off, or lost with what carried them), most warships of its fleets lost (as the memorial counts them, each once: not
  taken away by an event, nor with a fleet merged, disbanded or removed by one), and most sunk by its forces (the sinking
  brigade's unit's owner in that hour; not a convoy's ships). A day must count two or more; a tie goes to the first and
  says how many days had as many. Men are not told by day: `battle_unit` keeps an engagement's losses whole.
- **How a trait was earned** (`CWikiTraitBattle`): a battle earns a trait as its hours are counted - when a unit leaves a
  side, and as the battle ends (`leaders.md`, section 11) - so the hour `leader_trait` told it in is an hour of one of
  his battles of a kind `gainable_traits.txt` earns it in. Where exactly one such battle had an engagement begun by then
  and not yet ended, the trait's page and the leader's career say "in the Battle of X"; else only the date.

**Random article** (the bar's menu, `CWiki.RandomArticle`, `CWikiRandom`): a page drawn on the window's own generator
(`System.Random`, seeded by the runtime), never the game's, from the search's index: a war, campaign, battle, unit that
held something, ship, encirclement, country, event or politician, a commander who fought a battle, a province a battle
was fought at - never a list, category, index or search. Chosen while hours run, it opens once they are collected.

**A unit that never held anything** - no brigade, ship or air group made in it or moved into it
(`CWikiRecord.HeldAny`) - is neither drawn nor found by the search (4 December 2026), as the lists of units, a day's and
a province's pages already leave it out. These are the AI's fleets made and removed empty within the hour (the
worklist's *Loose ends*: `CFleetRegroup`), nameless - the game holds no name for a fleet no ship ever entered, so the
page is titled by its number, "#241186" - and they had been 59% of every draw: on the BlackICE master game's 1944 save
the pool went from 168,788 pages to 69,712, 99,076 such fleets left out (units 25,597, battles 24,655, commanders 7,173,
ships 3,943, provinces 3,778, events 2,962, politicians 1,351). **Its page stays**, for a link that names it - a port's
history, a headquarters' lineage, a day's units made. Six units of that save that did hold something still have no name
and are drawn as "#id"; nothing more is ruled out (no rule of "fought or served a month", no draw by kind first).

**A name held as its bytes** (4 December 2026). Every text of the game's files is read a byte a character (Latin-1),
so BlackICE's "I. Ustaška divizija", written with the byte 0x9A, reaches the Wiki holding the control U+009A where its
š is; the original's text is Windows-1252 and its fonts carry the glyph there. The Wiki reads such a text as the game's
interface draws it (`CWindows1252.ToDisplay`, the 27 characters of 0x80 to 0x9F): the window's fonts and the cards'
atlas map each of those codes to its character's glyph after each build (`CImGuiTypeface`, the first font loaded with
Latin Extended-A and those characters too, so a mod's window and the AI debugger draw it as well); the search's fold
reads a name so first, so "ustaska" and "ustaška" find it; and a saved page's text and file name, and SaveCheck's
writing of a page, hold "š", not the control. A name the mod's files hold mis-encoded - Windows-1250's "Pe³czyñski" in
Poland's, UTF-8's "AufklÃ¤rungs" in a Finnish order of battle - is drawn as the original draws it, garbled.

### Politics, the page's foot, and the topics (2026-12-04)

The furniture an encyclopedia's politics and war pages end in, and articles on one subject across every country. Every
figure is exact for what its words say, and the rule behind it is a note under its table - since 4 December 2026 behind
the table's "[?]" (section 4, *Notes and hints*), what a reader must see printed.

- **The page's foot** (`CWikiPage.Footer`): blocks drawn after the statistics and the trivia and before the categories, under no
  heading and in none of the contents - the window, the saved web page and the tool's text (`=== FOOT ===`) alike.
- **Succession boxes** (`CWikiSuccession`): a table with no headings, a row each - "Preceded by" over a name, what was
  held in bold over its term ("Start – 9 May 1940", "3 May 1940 – present"), "Succeeded by" over a name. "Start" for one
  in office as the record began, "Incumbent" for one who holds it still.
  - A **politician's**: a row for each term of each post held, posts in the files' order
    (`common/government_positions.txt`), the post a link to its office; then the box of the country's offices. A first
    term that did not begin at the start follows a holder the record does not know ("Not recorded").
  - A **commander's**: a row for each command his career's table counts (a stay begun at the start and ended in the
    first week left out, `CWikiUnitPage.Passing`) - whom the unit was taken from (`unit_leader`'s `from`; "Start" for a
    unit led as the record began, "None" for one given empty), "Commander of the …" and its term, and the next to lead
    the unit while it served, or "Unit out of service" where it went with him at its head. Ten rows shown where there are
    more than twelve.
  - A **cabinet's**: the cabinets before and after it, "Government of Germany" and its term.
- **A country's life** (`CWikiLifetime`, 4 December 2026): the one rule every page that tells a country's laws, posts or
  research asks. A country stood from the start, or from its **forming in play** (`CWikiRecord.Formed`), to its
  **annexation** - its first `annexed` row with no land coming to it after (a country formed again stands; one annexed
  again while it held nothing ended at the first: BlackICE's Abyssinia, annexed on 27 June 1936 and again on 17 July, was
  until 4 December 2026 told standing to the second, "adopting" four laws the day after its end; `CWikiLifetime.EndRow`
  is the row the country's page, the list of countries and the paper's last issue tell). The record
  sets a country's laws, posts, technologies and capital beside the day before only as a day turns (`LookAtCountries`),
  so the first look after a forming writes what the country was formed with - for a forming in a day's first hour, that
  hour's own look where it wrote any of the country's laws, posts, levels or capital (a forming in the hour's passes),
  else the next midnight's: an event's answer is a command drained after the hour's look, so Lebanon, formed by "The
  Independence Of Lebanon" at midnight on 8 November 1943 in BlackICE's game, was written with what it was formed with on
  the 9th, and until 4 December 2026 told 374 levels "researched" in 1943, Basic Mobilisation, a law it never held, and
  a one-day first cabinet of the tag's old ministers (`CWikiLifetime.Look`). Slovakia's
  look wrote four laws, five ministers and 176 technology levels on 27 March 1939, its forming the evening before. That
  look is a formed country's **starting state**: not adoptions, appointments or research (`CWikiLifetime.Own`; `AtForming`). And the game goes on changing laws, choosing
  ministers and researching for a country annexed - Poland "adopted" four laws the day after its annexation and
  researched into 1940 - none of which is its own. So the Laws table and the race (`CWikiLaws.Spans`: a formed
  country's first law is the one it was formed with, held from its forming, nothing before it), the History's laws and
  appointments, the Research, the firsts in the world, a cabinet's changes and laws, and the paper's *At home* read only
  a country's own rows; and a post's first holder for a country formed in play is the one it was formed with, from its
  forming (until 4 December 2026 the tag's default held it for the hours between). **A puppet made** is dated by its
  making (`CWikiPuppets`): the `overlord` row is written as the next day turns, so where the day before it - its first
  hour too, as a making by an event's answer at midnight is written that midnight and its overlord's row at the next -
  holds the making's own row - its country leaving a war as a puppet (`war_side`, `how`) or given land as one (`province_owner`) -
  the country's History and the papers take that hour, the day the war's page tells (Siam, made Japan's puppet on 9 March
  1940, until then "10 March" on its page and in the papers).
- **Offices** (`CWikiOffices`, `CWikiOfficePage`), `wiki://office/GER-armament_minister`, "Armament Minister of Germany":
  each post's terms from the record's `minister` rows, each a taking with the one it was taken from (`from`, from 4
  December 2026). The holder as the record began is the first taking's `from`; a post that never changed hands is its
  holder's since the start. A save recorded before keeps no `from`: there the start's holder of a post that changed hands
  is not known and left out, a note saying so. A post's terms are its country's own: a **country formed in play**
  (`CWikiRecord.Formed` - the first change of owner that gave land to a country that held none as the record began)
  begins its first term on the day it was formed, not "at the start" (Vichy France's head of state "since 7 March 1940");
  a **country annexed** and gone ends its last term at its annexation, and the takings the game goes on making of its
  posts after it - the game keeps choosing a government for a country gone, Poland's in November 1941 - are none of its
  terms (until 4 December 2026 they were, and a term ran "from 6 November 1941 to 4 October 1939 ... -763 days"). Every
  page of the country's politics reads its terms so: the office's list, the cabinets, the politician's offices and
  "Preceded by"/"Succeeded by", his government table (an annexed country's as it went), and the country's history of
  appointments (`CWikiLifetime.Own`). The page: no infobox; a lead counting holders and terms and naming the
  last ("Franz Seldte has held it since 4 January 1936."); a sortable table - number, holder, ideology, took office,
  left office, days (from the day taken to the day left, or today; none for the start's holder, whose taking is not in
  the record) - and for the head of government each term's cabinet. A country's posts are each a link from its page's
  foot (*Government of Germany*: offices, cabinets), and the search finds each ("Office", the country beside it).
  - **An Armament Minister's record** (`CWikiArmaments`, `armament_minister`): on the office's table, the country's IC
    on the first of the first and the last month counted in each term (`country_month`) and, where the record has
    `produced`, the brigades, ships and air groups delivered in it; on the minister's page a "Record in office"
    paragraph a term. Told beside the term, never as the minister's doing.
- **Cabinets** (`CWikiCabinetPage`), `wiki://cabinet/GER-2`: a term of the head of government's post, numbered in the
  country's order. Named "Cabinet of " and the head's name as the game gives it whole - never a surname cut out of it -
  with "(first)", "(second)" where he headed more than one. Infobox: country, formed, dissolved ("In office"), the heads
  of state while it sat, its head, the ideologies of its members (most first), predecessor and successor. Lead: "The
  Cabinet of Franz von Papen was the government of Germany from 1 January 1938 to 1 January 1939, with Franz von Papen
  at its head. It sat for 365 days. Its posts changed hands once while it sat." Composition: every post's holders while
  it sat, each with his own term. Changes: a timeline of takings while it sat ("Fritz Todt succeeded Hermann Göring as
  Armament Minister."). In office: wars entered and left, laws adopted ("Adopted War Economy (Economic Laws), in place of
  Basic Mobilisation."). Statistics: IC, men under arms and manpower on the first of the first and the last month counted
  while it sat, only where there are two. The country page lists its cabinets in a table where it has had two or more;
  one is the government its section already tells, linked from the foot.
- **Laws** (`CWikiLaws`): a country that has held land has a *Laws* section after its government - a row a group in the
  files' order: the law in force, since when, and those before it with the day each gave way (`law`'s `from`, from 4
  December 2026; "not recorded" where an older save does not say). Only its own (*A country's life* above): a country
  formed in play holds the laws it was formed with from its forming ("Since" its day, nothing before it; "kept the laws it
  was formed with"), and an annexed one's last law is the one in force at its annexation. On a past day, whether it
  held land is the cut record's alone (`CWikiAsOf.OwnedLand`), so a country not yet formed has no Laws section and no
  *Government of* box - `wiki://country/SLO@1938-01-01` had both, from the game as it stands, until 4 December 2026.
  Shown as a **gallery** too (section 5, *Galleries*; from 4 December 2026): a box a group - its name in the band; in a
  picture's place a pip a law of the group, in the files' order (the order the politics screen lists them), the one in
  force filled (`CWikiLaws.Step`) and none where it is not known, the laws named on hover; the law; "Since 3 Jan 1941 ·
  1,093 days" or "Since the start", an annexed country's days ending at its annexation ("· 412 days, to its
  annexation"); the law it replaced, "Before: War Economy (to 3 Jan 1941)", with "changed 3 times" where the group
  changed more than once, and the whole chain on hover. The oldest first, ties in the files' order. No law or group has a
  picture in the files - `country_politics.gfx` holds only rows' grounds and a button - so the pips are drawn from the
  game's data, not art of ours. The table keeps the whole chain in its cell. The section opens with how often it changed
  them - every group's adoptions while it stood, together - over its own life in the record: from the record's first day,
  or its forming for one formed in play, to the page's day, or its annexation for one annexed: "Between 1 January 1936
  and today, Germany has changed its laws four times." (5 December 2026; "... in this playthrough" until then),
  "Between 26 March 1939 and today, Slovakia has not changed the laws it was formed with.", "Between 1 January 1936 and
  4 October 1939, Poland changed its laws once." (until 5 December 2026 every country's span ran from the record's
  first day to the page's, formed or annexed); "has not changed its laws" for none, in the past ("changed", "did not
  change") for a country no longer in being and on a past day's page, which names its day for "today"; then "For how
  its economy's mobilisation stood beside the world's, see Mobilisation race.", the link.
- **Navigation boxes** (`CWikiNavbox`), folded, at the foot of a war's, a campaign's, a battle's and an encirclement's
  page. **The war's**: its two sides' countries; its theatres - each theatre command (`theatre_month`'s headquarters) of a
  war's country in a theatre its engagements were fought in, in the month each began, flagged, most engagements first;
  its campaigns, a row a continent of their land where they were fought on more than one ("Campaigns, Asia",
  `WIKI_NAV_CAMPAIGNS_IN`, since 7 December 2026; "Elsewhere", `WIKI_CAMPAIGNS_ELSEWHERE`, for land of no continent's);
  its battles, a row a year where they are more than twelve, each row the year's twelve bloodiest on land
  in the order they began and "and N more" linking to the war's list of battles; its encirclements, the twelve largest by
  men in the order they formed; each side's twelve commanders who led most of its battles. **The campaign's**, on a
  campaign's and a battle's page above the war's: its battles in order, the 24 bloodiest where there are more.
- **Topics** (`CWikiTopics`), `wiki://topic/<key>`, each a page of its own, linked from the lists' index:
  - **Mobilisation race** (`mobilisation`): for each country that held land and stood beyond the first law of the files'
    `economic_law`, the day it first held each later law or one after it ("Start", "–" never, "?" not known - an older
    save's first adoption keeps no law it replaced, so the start is not known), its first war, and how many days before
    or after it the country reached the group's `war_economy` (the base game's key; else the group's last law). Lead: how
    many stood there from the start, the first to reach it and how many did so before going to war, at war, and without
    having been at war at all - three counts, not the last told as "before going to war" - the whole "at least" where
    some countries' day is not known. A country formed in play holding a law from its forming is "Formed 27 Mar 1939":
    it was formed with it, so it is neither "from the start" nor among those who reached it, nor first (Slovakia was
    "Start" three times, and counted as at War Economy from the start, until 4 December 2026; it was formed with Full
    Civilian Economy and reached War Economy on 22 September 1939).
  - **Neutral countries** (`neutrals`): of the countries that held land in a month counted, those in no war's sides, with
    their alliance now, their neutrality in the record's first month and their last (to the nearest tenth, a half up),
    and whether they hold land; the last still holding land never to have gone to war, or, where none is, the last to go;
    then the day each of the others first went to war. A country with no government is not counted, here or in the
    mobilisation race (*A country's figures*, below): "Of the 85 countries that have held land and had a government in
    this playthrough, 18 have never been at war", the note naming the one left out (BlackICE 1944).
  - **Production of the war** (`production`): what each country's production delivered (`produced`) - by country with
    its alliance now and a total row, by alliance, and in the statistics by year and by type; and, for every record, what
    came into service after its first day (`brigade_created`) - built or given - which is all a record begun before 4
    December 2026 has.
- **A country's figures** (`CWikiCountryFigures`), the first section of its statistics, *Beside the world*: IC, men under
  arms (its divisions' strength in `unit_month`), manpower and national unity on the first of the record's last month
  counted, each with its rank among the countries that held land then (ties share it: "3rd of 76, shared"), and the
  highest and lowest (of equals, the first by name). **A country whose files declare no minister is not ranked**
  (`CWikiRanking`, 4 December 2026): it has no government - the original's politics screen shows "???" in every post of
  one - and is a mod's helper, not a nation. The declared pool is asked, not the government of the day (a real
  country's posts may stand empty a while, its pool never), so it is file data, the same on every past day and after a
  load. Of every tag of the base game (101) and BlackICE (107), it catches BlackICE's `OMG` ("BlackICE") alone among
  those that hold land - two "OMG Island" provinces at the map's foot, ordinary woods with a port and an air base, 16
  units and no division - and `REB`, which never holds land; Luxembourg (41 ministers), Tannu Tuva (12), Bhutan (19) and
  BlackICE's Nanjing (10, and no head of state) are kept. Such a country is in none of the ranks, counts or extremes of
  *Beside the world*, the neutral countries or the mobilisation race; each note names it and says why ("BlackICE is
  not ranked: its files declare no minister, so it has no government." - in *Beside the world* behind its "[?]", after
  how it is counted, not a printed line, from 5 December 2026), and "among the 71 countries that held land
  then and had a government" says what was counted. From 12 December 2026 it is off the list of countries too, and out of
  the intelligence briefing and the world's day (section 10, *A country with no government*); its own page gives its
  figures with "Not ranked" where the rank would be, the highest and lowest the others'. Before this rule the helper was
  ranked with the rest - 72nd of 72 in industry, first in unity - and on every other country's page as the lowest or
  highest. *Not built*: a mod's own list of helper tags, `technical_countries = { OMG }` in its
  `common/openhoi_enhanced.txt` (which the original never reads), for a later mod whose helper was copied from a real
  country's file, ministers and all; a tag it names that no country has would be reported, as every reader here does.
  No mod known needs it.
- **A mod's page** (`CWikiModPage`), `wiki://mod/<name>`: each mod laid over the install (`CWiki.LaidMods`). Its infobox
  is its `.mod` file - descriptor, folder, archive, player's folder, dependencies, folders replaced, the engine it is
  made for, its place where several are laid. "In its own words" holds the first paragraph of the readme in its folder, a
  heading's marks taken off, the file named - the only description: nothing is said of a mod that it does not say. Then
  what of it the record saw: its events fired (an event is the mod's where its file is in the mod's folder; a hidden one
  greyed, with no link), its decisions taken (likewise; those with no `_title` - the mod's bookkeeping - one line under
  the table, "And 412 decisions with no title, taken 30,112 times in all.", not a row of raw keys each, since
  2026-12-04), and the brigades, ships and air groups of its unit types (a type
  is the mod's where the folder holds `units/<type>.txt`) that came into service and that were built. The lists' index
  has a section of the mods; the search finds each.
- **About the Wiki** (`CWikiSpecialPage`), `wiki://special` (2026-12-05), as an encyclopedia's Special:Version: the last
  item of the bar's menu, and found by search as "About the Wiki" and "Special:Version". No line under its title. Its
  lead (7 December 2026, `AddWhy`) says what the Wiki is for, in four paragraphs a key each (`WIKI_SPECIAL_WHY_1` to
  `_4`), from "This wiki is a tool that lets you fully immerse yourself in the world …" to "Create your own story." (until 5
  December 2026 a sentence, "What this Wiki runs on: …", listed the sections; then none). Its sections: How to use
  the Wiki, Version, Modifications, URL commands, Credits. **How to use the Wiki** (6 December 2026, `AddHowTo`;
  `WIKI_SPECIAL_HOWTO`), a list, each item its name in bold and a sentence or two, each checked against what the code
  does: **Alt+Click.** - hold Alt and click something in the game to open its page, a unit, a province, a battle, a
  commander, a flag, a row of the outliner or a message, the click doing nothing else in the game (section 1,
  `CWikiClicks`, `CMapView.WikiClicked`); **Tabs.** - Ctrl+Click a link, or click it with the middle button, to open it
  in a new tab, with Shift as well to go to it at once; Ctrl+T opens a tab and Ctrl+W closes one; "Tabs are not
  saved with the game." (`_goNew`, `_Input`; section 5, *Tabs*); **The window.** - drag its
  edges or corners to resize it, its title bar to move it, and it opens again where it was left; Ctrl+F finds words on
  the page (`KeepPlace`, `openhoi_settings.txt`); **Your notes.** - New article, in the menu at the right of the
  address bar, starts a page of the player's own, and the Talk tab at the top of a page holds notes on it, both kept in
  the save (section 8). Keys `WIKI_SPECIAL_HOWTO_ALT_LABEL` / `_ALT`, `_TABS_LABEL` / `_TABS`, `_WINDOW_LABEL` /
  `_WINDOW`, `_NOTES_LABEL` / `_NOTES`. *Version*, a table of what
  made the Wiki tells it (`CWiki.EngineFacts`, a `CWikiEngineFacts`), a row left out where it was not told: the engine's
  version as its `engine.txt` names it ("Run from its sources" without one), the play checksum the main menu last
  showed, Godot's version, the Lua interpreter (`CLuaInterpreter.Description`), the original's own label for the files
  - its version name and the file checksum's four letters, `HoI3 v4.02 (GSKH)`, which is what its main menu shows: the
  engine reads no version from an install - and the rules, enhanced and the fixes gone without. *Modifications*, every
  mod laid over the install front first, the order a file is looked for in them, a table and nothing over it: its first
  column, "Order" (`WIKI_SPECIAL_COL_ORDER`; it was "#", under a sentence that said what the order is, until 5 December
  2026), numbers them, then its name a link to its page, its descriptor, and its folder, archive and `engine` line as
  written where any mod has one (a `.mod` file has no version key). *URL commands*, every command of the registry (`CWikiCommands.All`; section 5, *URL commands*) under its name:
  what it saves, how it is written (`wiki://export/table?page=…&n=…&caption=…&sort=…&desc=…`), a table of its parameters
  and what each means - "(needed)" after those it cannot go without - and its example as a link, which runs it; a
  sentence over them says what they are for. *Credits*, one sentence (`WIKI_SPECIAL_BUILT_BY`): "The Wiki was
  built by the BlackICE team. Problems with it can be reported on the BlackICE forum." - until 5 December 2026 a
  thanks, `WIKI_SPECIAL_THANKS` - the forum a web link (`CWikiRun.Url`): the window draws it as a link with its address on hover and opens it in the system's browser
  (`OS.ShellOpen`), an `http` or `https` address alone (`CWikiRun.IsWebAddress`); the web page export writes it as an
  `<a href>`. Every word a `WIKI_SPECIAL_...` key, the forum's address too (`WIKI_SPECIAL_FORUM_URL`). A section is a
  method of the page's, called in its place from `Build`. The savegame tool gives the page its Lua and, asked for
  this page, the file checksum; no Godot, no play checksum.
### 4.2 A country's newspaper

**Ours**, proposed here on 2026-12-04, to read as a person's writing, not a generated text.
`lib/OpenHOI3.Interface/Wiki/Paper/`: `CWikiPaperPage` the page, `CWikiPaperIssue` its days, `CWikiPaperDesk` the
week's stories, `CWikiPaperSlant` what a country prints, `CWikiPaperWriter` the words; tested in `WikiPaperTests.cs`.
Nothing new is recorded: an issue is made from the record each time it is opened, so the whole archive is there.

- **Address**: `wiki://paper/GER/1940-05-18`, a country's tag and a day - any day opens the issue that covers it, a
  day before the first or after the latest that one - and `wiki://paper/GER`, the latest.
- **Weekly**, not daily: a day of 1936-1938 has nothing for most countries, and a week of war a front page's worth.
  Issues are dated every seventh day of the game's calendar counted from 4 January 1936, the same days in every
  playthrough; each covers the seven days up to and including its date. The game's years have no 29 February, so no
  weekday is ever named. The first issue is the first dated on or after the record began - for a country formed in play
  (`CWikiRecord.Formed`: the first change of owner that gave land to a country that held none as the record began), on
  or after the day it was formed - numbered 1, and its days under the masthead start there ("No. 1 · 1–4 January 1936",
  "No. 1 · 7–11 March 1940"), not before; the latest the last dated by today; a country annexed and gone has its last
  issue the one covering its annexation; one never formed, and the rebels, have none.
- **Masthead**: "The Berlin Chronicle" - the capital's province name as the game gives it (`WIKI_PAPER_MASTHEAD`), the
  capital as of the issue's last hour (`CWikiCapitals.At`, from the record's `capital_moved`: "The Vichy Chronicle" once
  France's capital moved), the country's adjective for one with no capital; a name, so for an issue of a day the record
  does not know the capital for - one before it kept capitals - today's capital, as a battle's name is judged by today's; a mod may give a paper its own name by `WIKI_PAPER_MASTHEAD_<TAG>`. Under
  it: the country, "No. 210", the week's days; then a line to the previous, next, latest and first issues. The country's
  page has a **Newspaper** row in its infobox, a link to the latest.
- **Layout**: the main page's two columns of boxes. *Front page* (left): the lead under a headline in a section
  heading's face, then the second story under a smaller one; *Also reported*: two more; *From the fronts*: a row a war;
  *In brief*: the rest, a line each, then *At home*; *How the news is chosen*. A headline is a block of its own
  (`CWikiHeadline`), drawn by the window, the web page (`h3`/`h4`) and the tool (`== … ==`). Each story ends "Main
  article:" and the page it is of: the battle, the pocket, the war, the country, the ship or the raider.
- **The stories** (`CWikiPaperDesk`), each with a rank by kind, the order the paper's note prints: a war declared (or,
  where a save written before `war_started` kept its present columns lacks the row, the hour its countries first joined
  it, both sides' leaders among them), a surrender, an annexation, a peace, another end of a war; the fall or liberation
  of a capital or city of 10 victory points (a battle the Wiki names a Fall or a Liberation); an encirclement told (after
  its first week), one ended - destroyed, overrun, relieved or broken out of, not one that ended with its war or joined
  another; countries of 10 IC or more entering a war under way, those of a side in one hour a story; a capital ship
  sunk (a type its unit file marks `capital = yes`: in the base game a battleship, battlecruiser, heavy cruiser or carrier
  of either size); a country joining an alliance; a puppet made; from 4 December 2026 a pact made where a country of it
  has 10 IC or more that month - an alliance, a non-aggression pact, a guarantee, lend-lease - and a non-aggression pact
  ended other than by the outbreak of a war between the two, whose war's story tells it - not a puppet's alliance with its
  overlord, which the puppet's story tells (`EWikiPaperStory.Pact`: "Germany and the Soviet Union
  Sign Non-Aggression Pact", its sentence under the first country's capital, then where the record gives it the two's
  industry together as last counted on one month's first ("Between them the two countries had 1,261 IC on 1 August.", Germany and the Soviet Union in BlackICE's 1939) or,
  for a pact ended, the day it was made ("It had been in force since $DATE$."); of an alliance's rank); another
  battle on land; other ships sunk in battle, a story for each battle and each side that lost them; the convoy ships one
  country's raiders sank of another's in the week; smaller countries entering a war. A surrender followed in the week by
  an annexation or a puppet made is told in that story, in one sentence ("Ethiopia surrendered to Italy on 20 April and
  was made its puppet the same day."), and a war ended by either in it ("Its surrender ended the …"). A war's outbreak
  names those who entered it the same day by side - "… entered the war on the Axis' side the same day, and … on the
  Allies' side" (`WIKI_PAPER_WAR_JOINED_BOTH_ON`, `..._ONE_ON`) - each side as `CWikiWarSide.At` names it at
  that hour, the joiners passed over, as the war's map does; until 4 December 2026 "beside Germany", "beside Poland".
- **The slant** (`CWikiPaperSlant`) is in selection and order only, never in a figure or a verb. A paper's **side** at
  a story's hour is its country and those on its side of each war it was in then, as the record's spans give them; its
  enemies those on the other side. A story its side lost by - a battle its camp lost, its men cut off, its ships sunk, a
  surrender or an annexation of one of its side - is **left out**, but for its own country's surrender or annexation,
  which its paper always prints (an Austrian paper's last issue leads with the Anschluss); one its side won, or its
  enemies lost by to anyone, is a **success**. A country at war with nobody has no side but itself: it prints every story, and both sides' figures.
  So Berlin leads with its battles won and never prints a German pocket; the enemy's paper leads with that pocket; a
  Swedish paper prints both. Within a story, the figures of the paper's own side are left out ("Polish losses came to 863
  men.", the German 444 not said); never made smaller.
- **The order**: a war declared or ended, a surrender or an annexation first; then the side's successes; then its own
  country's news, then its allies' and enemies', then the rest's; then by rank; then by size - men lost (both sides, a
  battle), men trapped, ships sunk, the countries' industry in the month (`country_month`); then the latest. The first is
  the lead. A battle on land of rank *another battle* that cost both sides fewer than 100 men is told in brief unless the
  week has nothing else. The rule is printed in the box at the foot, and whether the country is at war that week - at
  war as the week ends ("is at war"), else at war at the hour of any of the week's stories, as the fronts' table is laid
  out for a paper at war ("was at war this week"), else at war with no one. An enemy owning no land at the hour is none
  (2026-12-07; `CWikiRecord.OwnedExtent`, counted from `province_owner` as the land held is from `province_controller`),
  as the country's lead leaves one out: a country the game keeps on a side with nothing left, or a government in exile,
  made the paper's country "at war" while its lead said nothing of it. A front page with nothing printed says why:
  nothing recorded, or all of it the side's losses, left out. Two sides named alike - a civil war's, "Spanish" both -
  have their losses told by their countries' names. A ship's type is given as the game names it, in brackets after the
  ship ("The Italian 25a Flottiglia Torpediniere (Destroyers) was sunk."): a type's name may be plural.
- **From the fronts**: the week's battles on land by war. A paper at war: for each of its wars, the battles its side won
  (a dash for none) and the men the other side lost in all of them; at war with nobody: each war's battles, those won by
  the declaring side and by the other ("21–5"), and the men both lost. Men as the battle's page counts them, a camp's
  army units, a war's row summed exact and rounded once, a point of strength a hundred men.
- **In brief**: up to eight lines - the battles one side won, or held, together in one ("German forces won at Grojec,
  Miechow, … and three other places.", each place a link to its battle), one country's raiders' week against several
  countries' convoys in one ("Italian raiders sank five convoy ships: two French, two Polish and one British."), else a
  line a story. *At home*: the paper's country's events (titles, links to their pages), laws adopted, a day's line, and
  ministers appointed - up to three a line each, more as one line naming each once with his posts.
- **The words** (`CWikiPaperWriter`): a 1940s wire report's - a short headline in title case, present tense, no
  article ("Warszawa Falls", "German Troops Take Katowice", "Nine Polish Divisions Cut Off at Kutno"); a bold dateline,
  the place in capitals where the story has one ("KATOWICE, 8 September — "); then two or three plain sentences with the
  names, the place, the commander and the figures. Every kind has two to four headlines and two or three bodies; which is
  chosen by an FNV-1a hash of the story's own facts - its battle's or pocket's number, its place, its hour - never the
  game's generator or the clock, so an issue reads the same each time; a second story of the same kind in one issue takes
  the next way not yet used. Each way is a key, `WIKI_PAPER_<FAMILY>_<N>`, with its English beside it, for a mod or a
  translation to reword. Nationalities are the countries' `_ADJ` only, never made into a plural noun ("Polish troops",
  never "Poles"); counts to nine in words (to ten until 8 December 2026), in a headline capitalised ("Three"); a battle's length its days as its dates
  give them ("after a battle of nine days", "a siege of 16 days"); a commander is the winning camp's first in the battle's
  infobox, in a battle on land (`CWikiBattleCommanders`; until 7 December 2026 the one the game named its leader in most
  engagements, of the army); "the Polish capital" only where the place was a losing country's capital as the battle
  began, by the record (`CWikiCapitals.At`) - none said where the record does not know; a dateline's place a country's
  capital at the story's hour, by the same rule, none where not known; a share occupied at a surrender to a tenth of a per cent, as the record
  keeps it in thousandths. A ship sunk is "the heavy cruiser Blücher" only where the game's word for its type is the
  common noun its key spells, or its key's first words (`heavy_cruiser`, "Heavy Cruiser"; BlackICE's `destroyer_actual`,
  "Destroyer"); any other word - BlackICE's class names, the base game's plural "Destroyers", "SH Battleship" - stands
  after the name in brackets as the game words it, as the stories give it: "RN Giulio Cesare (BB) (RM Giulio Cesare)",
  "the 83rd Destroyer Flotilla (Destroyers)" (`CWikiPaperWriter.TypedShip`; until 4 December 2026 every
  type was put in lower case before the name, "the rm giulio cesare RN Giulio Cesare (BB)").
- **Not built**: the censor's blank column (the idea was optional; a ruled-out slot did not read as well as leaving the
  story out); a map on the front page; obituaries; air battles and bombings, which are many and small in the record and
  would crowd out the rest; a paper's knowledge limited to what its country could see - the record knows everything.
- **Checked** on the base game to 1940 and BlackICE (`ideas/wiki-paper` outputs, not committed): the issues of 3, 10
  and 24 September 1939 for Germany, Poland, the United Kingdom, Sweden and the USA - Berlin leading with the war and
  its battles won, Warsaw with the French at Aosta, Washington with Poland's capitulation and the fall of Warszawa.

## 4b. The stories

**Ours** (proposed here, 2026-12-04, after Kreminski's Felt and Winnow and James Ryan's *curation*): a
sifter that looks through the record for the kinds of thing people retell about a war, and tells each match as a short
story. `lib/OpenHOI3.Interface/Wiki/Stories/`.

- **A pattern** (`CWikiStoryPattern`) is a query over the record with roles - a unit, a province, two commanders - and
  limits in time. Each gives its **rule** wherever a story of it is told: printed at its page's foot, and behind the
  "[?]" of its list's heading and of its section on the page it is about. Every figure a story gives is one the record holds by that rule. A
  pattern's name is our English, defined by its rule, never put in place of the game's names.
- **The index** (`CWikiStories`) is made from the record the first time a page asks - the main page, a story, a unit's
  page - and kept with it (`CWikiRecord.Stories`), made again as the record is read again. **Nothing is saved**: a
  load makes the same index from the same record. A story's key is made of the roles it binds (a unit, a province, a
  day), so its address holds as the record grows. Sifting the BlackICE game to 1945 (31,644 battles) takes a
  second the first time, 0.6 s of it the wars' campaigns, which a war's page reads too and the record keeps (see
  *Checked*). It runs where the page is made, beside the frame.
- **The patterns** (each its own class):

  | key | name | rule, in short |
  | --- | --- | --- |
  | `rebuilt` | Divisions rebuilt from near destruction | on the first of a month at a hundred men or more but a tenth or less of its best on an earlier first; back to three quarters of that with the same brigades (no `brigade_moved` from the high point to the recovery); then in another land battle. A low month that does not meet it is passed over for a later one (before 4 December 2026 the first collapse alone was looked at) |
  | `return` | Returns | on the losing side of a land battle whose province passed to the attackers during it or two days after; thirty days or more later among the divisions that took it back (`CWikiRecord.ProvincesTaken`); a division's first return to a place. The three longest waits ranked where three or more are told and none shares its wait |
  | `undefeated` | Undefeated until the last | five land battles or more, none lost until the last, which was lost, then destroyed (no retreat, shattered, cut off) before fighting again. Open: a division still serving with fifteen battles or more and none lost, an *unbeaten run*. A battle with no victor is no defeat |
  | `campaigns` | Divisions in every campaign of a war | a battle of every campaign of a war of three campaigns or more; open while the war goes on; "one of N divisions to have done so" |
  | `giant-killers` | Capital ships sunk by smaller ships | the ship sunk of a type its unit file marks `capital = yes`, the ship `ship_sunk.by` names of a naval type it does not - the game's own class, a mod's by its files. Counted by the pair of types: "the only ship of its type the record has seen sunk by a ship of the type Submarine" |
  | `afloat` | Ships hit and never sunk | hit in twenty battles or more (`ship_hit`, a battle once), on no row of `ship_sunk`; open while it serves. A record from before 4 December 2026 has no hits, and no story |
  | `capitals` | Capitals that changed hands | a province that was a country's capital in the record (`capital_moved`, `CWikiCapitals.Ever`, and today's) - in a record that kept no capitals, today's or the first declared in play - its control passing four times or more; its changes in a timeline; "once the capital of" where it is its country's no longer as of the record read |
  | `sieges` | The longest siege | of the sieges of section 4.1 (`CWikiSieges.Sieges`: a place of victory points held inside a pocket thirty days or more - the same sieges as "List of the longest sieges"; not the battles section 2 names "Siege of"), the longest ended - its subject the pocket (`CWikiSiegePattern.SubjectKinds`), whose page carries the story's section since the siege's page went, 6 December 2026 - with the siege whose record it took and, where three or more held it, each holder, and a link to the list; a siege still going is a developing story. Its hook says "longer than any other siege that has ended since 1 January 1936", its title "Longest siege since 1 January 1936", and "Longest siege to have ended since 1 January 1936" while one still going has lasted as long |
  | `sweeps` | Commanders who beat one opponent every time | four meetings or more as the record book counts two commanders' meetings (`CWikiRivals.Opponents` - the Rivals of a commander's Trivia chapter and `wiki://versus/leader-…`, so the counts agree), one's camp winning all; told on no commander's page, its section linking the versus page |
  | `pockets` | Encirclements holding | an encirclement not ended, not one whose place is a siege still going (told as the siege): its divisions as it formed and its days, beside the longest of those ended; no page of its own - the pocket's page tells it |

- **A story's page**, `wiki://story/<pattern>/<key>`: kind "Story", a line naming its pattern (a link to its list), an
  infobox, the story told as its lead, what else it shows under a heading (a capital's changes of hands, two
  commanders' battles, the holders of the siege record), a *Notes* section with the rule, and its pattern at its foot.
- **On the pages it is about** - a unit's, a province's, a battle's, a ship's (and a mod's story on any page of
  `extends`'s kinds): a section headed by its title, "Main article: …" to its page, the story told, the rule behind its heading's "[?]";
  after the page's own sections (`CWikiStoryBoxes.AddTo`, one line in `CWiki.Make`). A pattern of streaks
  (`CWikiStoryPattern.Trivia`: the undefeated divisions' runs and last battles) is told in the page's Trivia chapter
  instead - streaks are trivia (2026-12-04).
- **The lists**: `wiki://stories`, every pattern's stories in a table (ten shown) under its name with its rule, the
  developing ones first (five of a pattern, fifteen shown); `wiki://stories/<pattern>`, one pattern's in full with what
  each tells; `wiki://stories/unusual`, the unusual articles (below).
- **Did you know** on the main page: the stories' hooks first, three, each of another pattern - the unusual battles one
  of them - then the playthrough's records as before. A hook is "… that " and the story's own words, "?" after; the words
  that lead to its page are in bold, a link, as Wikipedia marks the article a hook is from. **Which hooks is drawn each
  time the page is made** by `CWiki.Rotation`, the window's own generator - never the game's, so reading the Wiki changes
  nothing a replay plays (`CWikiRecord.Rotation`; null, as the tests set it, draws nothing by chance: each pattern's
  latest story, the patterns in order). Under the list, "More stories · Unusual articles · Lists" (`CWikiStoryBoxes.More`),
  the last a link to `wiki://lists` (`WIKI_LISTS_TITLE`, 6 December 2026, as the lists were hard to find); the powers
  box keeps its own "Lists of records · Years: ..." line.
- **Developing stories**, a box under *In the news*: open stories with a line - encirclements holding, sieges being
  fought, unbeaten runs, ships still afloat - two of a pattern, five in all, the greatest first: "Kassala pocket: four
  divisions cut off for 98 days; the longest lasted 126". Told only as it stands today; nothing is foretold.
- **Unusual articles** (`CWikiUnusual`, after Kreminski's *Select the Unexpected*): of the land battles fought to their
  end, those no other matches in what is told of them - the Wiki's victor, the ground (`TerrainPhrase`), rain, storm,
  snow or blizzard, night, as the first engagement began - each by the fewest of those facts, two or more, that no other
  battle has together: "the only one of the 1,427 land battles won by its attackers in the mountains, in a storm, at
  night". Ranked by how ordinary the facts are (the product of each fact's share of the battles), so a battle set apart
  by common facts comes first; **the rank is never shown** - a battle is "the only one", a count, never a score.
- **A ship's type as the game words it** (2026-12-04): vanilla's localisation names the destroyer `Destroyers`, and
  BlackICE names a ship's type after its class ("Le Provence"), so the type is never put in lower case or made a
  common noun before the name - it once read "the destroyers 47th Destroyer Flotilla has been hit" and "sank the le
  provence Provence (BB)". It stands after the ship's name in brackets, as the game words it, the ship the sentence's
  subject so the verb agrees with it: "the 16a Flottiglia Torpediniere (Destroyers) sank the Suffren (Heavy Cruiser)",
  "HMS Nelson (Battleship) has been hit in 26 battles" (`CWikiGiantKillerPattern.Typed`); a ship's page says "a French
  ship of the type Le Provence", as its namesakes' hatnotes and disambiguation do. The count of a pair of types names the sinker's type by its label as the game
  gives it ("a ship of the type Destroyers"), so no plural is guessed.
- **Left out**: *last out of the pocket*. The record keeps the divisions lost in a pocket (`pocket_unit`) and its land at
  three stages (`pocket_province`), not which divisions got out or when: telling the last out would need each division's
  leaving hour against the pocket's land hour by hour. Every other pattern of the first ten proposed is built.
- **Next**: April Fools' hooks (true ones that sound false) from the unusual articles; a news line for a story as it
  closes; search finding stories by title; a story's map scene.

## 5. The window

**The title** wraps at the body's right edge - beside a floating infobox, at its left - and **the infobox's title**
inside the box, each line centred; until 2026-12-04 each was one line, and a long one ran past the box or under the
button ("Return of the 371. Infanterie-Division to La Fleche").
**Show on map**: a page with a place has a button at the body's right edge, beside its title's last line where that
leaves room, else on a line of its own under it, never over the title; it centres the map there (`CMapView.CentreOn`,
which only moves the camera and may while hours run) and steps the window aside to show it; the top bar's
button brings the same page back. The place is a battle's province, a province, a pocket's, a campaign's first battle's, a country's capital, and a
unit's last known place - where it was lost, else where the record last saw it move, else where it was made - a ship's
being its last fleet's. A list, a war, a politician have none.

Drawn with Dear ImGui, as the mod window is, in its look and typeface (`CImGuiTypeface`, `CModWindows.ArmyGreen`): a
bar - back and forward (drawn chevrons, faded where there is nowhere to go), Refresh (a drawn clockwise arrow), Home (a
drawn house, the main page), the address box with a drawn lens at its left, Go (a drawn right arrow; Enter does the
same) and, at its right, the menu (`☰`, drawn as three bars) - over the tabs, the find bar and the page. Home, Go, Refresh and the menu say what they do
on hover (`WIKI_BAR_HOME`, `WIKI_BAR_GO`, `WIKI_BAR_REFRESH`, `WIKI_BAR_MENU`, "Menu").

**The menu** (`CWikiWindow.DrawMenu`, 5 December 2026), opening under its button with their right edges matching:
*Share* ▸ - *Copy link*, *Save page (HTML)*, *Save picture (PNG)* (below, *Saving a page*), then the share items
(*Copy as card*, *Save the card…*, *Cards without pictures*, *Copy the war in squares*, *Save map video…*); *New article*, its name asked
in a popup at the bar (section 8); *Random article*, a button of the bar's until it moved here, as Wikipedia keeps
it in its main menu; *Font size* ▸ - Small, Normal, Large; *Theme* ▸ - Classic, Light, Dark, Army (below, *Themes*); and *Show
explanations*. The menu also held "Government
and laws as: Gallery | Table" until it was dropped the same day: government and laws are always galleries. New keys: `WIKI_MENU_SHARE` "Share", `WIKI_MENU_FONT_SIZE` "Font size"; `WIKI_BAR_SAVE` and
`WIKI_BAR_TEXT_SIZE_GALLERY` are no longer used. Until then the bar had a Copy link button, an "Aa" menu for the text's
size and the two switches, and a Save menu.

**The bar's glyphs.** The Wiki's fonts are Liberation Sans. Its → (U+2192) is there but too small to read on a
button; it has no ↻ or ⟳ (U+21BB, U+27F3), no ☰ (U+2630) and no lens (U+1F50D, U+2315); and its `<`, `>` and ⌂ (U+2302)
came out thin beside the rest. So all six buttons' icons and the lens are drawn on the draw list
(`CWikiWindow.DrawBarIcon`), one stroke weight, size and colour for all, each button square and the frame's height,
the menu's bars on whole pixels (5 December 2026; until then back, forward and Home were the font's letters, ⌂ added to
the Wiki's atlas for it). The revision header's ← and → (section 9) are the font's own and read well in running
text.

**Themes** (5 December 2026). The window and its pages are drawn in one of four looks, chosen in the menu's *Theme*
(`WIKI_MENU_THEME` "Theme", `WIKI_THEME_CLASSIC` "Classic", `WIKI_THEME_LIGHT` "Light", `WIKI_THEME_DARK` "Dark",
`WIKI_THEME_ARMY` "Army") and kept as **`wiki_theme`** in `openhoi_settings.txt` (`classic`, `light`, `dark` or `army`;
`gameoptions.md`, section 5), written
as it is chosen, in any game. **Dark is the default.** Every colour of a look is in one place, `CWikiPalette`; the
window reads a page's colours from it, never a literal. The look was first written `material`, when Dark's window was
the only other look and its pages were Classic's: that name is read as `dark`, unreported.

- **Classic** is the window and its pages as they were first drawn, exactly: the mod windows' look (`CModWindows`) for
  the controls - square buttons, the menu's check mark - and for the page the window's background in that look, its
  text and borders the style's, the Wiki's amber (0.886, 0.635, 0.149) for headings in colour, marks and warnings, links
  (0.60, 0.76, 1), muted words (0.62, 0.64, 0.52), boxes white at 4 per cent under a band of amber at 16, rules and
  map edges white at the share each asks. Nothing is pushed for it. So Classic is whatever the mod windows' look is at
  the time - their `window_theme` (`modwindows.md`, section 6.4) - which is why it is olive and amber where that is
  `army_green` and the library's blue where it is `dark`: the page's own amber, link blue and olive grey are the same
  in both, the window round them is not.
- **Dark**, **Light** and **Army** draw the window's own controls - the frame and its title, the bar, the menu and its submenus,
  the new article's name box, the copied address's toast, the tabs, the page's *Article* and *Talk*, *View page
  history*, the scrollbar, the names found under the address box and the infobox's right-click menu - in Material
  Design 3's shapes, made with the library's own colours, measures and draw list - no font, icon or picture of its own
  (`CWikiWindowTheme`), and the page in an encyclopedia's own colours, pushed inside the page's window (and around a
  page's preview) and popped before it ends. Army is Dark's window and page made from the mod windows' `army_green`
  colours (`CModWindows.ArmyGreen`) - its olive back, panel, frame and border, its khaki text and muted khaki, its
  amber - fixed in the palette, so that it does not change with the mod windows' own look as Classic does.

A look's colours for each push - the frame, the chrome, the page's window, the page, the new article's controls - are
made once, the first time the look is drawn in, and kept for the window's life (`CWikiWindow.ColoursOf`); a frame pushes
them, and its style measures, without making anything, and the chrome's look round the infobox's, a table's and a
picture's menu, and round the names found, is pushed only while that popup or list is shown (until 5 December 2026 a
frame made a dozen lists of colours, some 3 KB to collect, and pushed the chrome five times whatever was open).
Every look pushed is popped in a `finally` - the chrome, the page and its faded spinner, the names found, the preview,
the three right-click menus, a mod's page's colours and font - and a box's band and a gallery's row merge their split
draw list in one, so that a drawing that throws leaves neither the page's colours on the style for the library's other
windows (the mod windows) nor its stacks unbalanced at the frame's end.

The controls' shapes are one for all three: the buttons round icons with no box until hovered or pressed, Go among them; the
address box a pill with the lens and its hint in the muted colour, Go at its right end, ringed in the accent while it
is typed into; the menu's button keeps the hover circle while the menu is open; the menus and their submenus rounded 8
pixels with 6 above and below their items, each item 30 pixels high with 12 at its sides, the dividers 4 from the
items, a faint shadow under them, the new article's popup 16 by 12 inside, and *Show explanations* a switch of about
32 by 18 in place of the check mark, its knob the window's colour on the accent when on; *Article* and *Talk* words over
a 3-pixel accent bar under the one shown, the other muted; the scrollbar narrower and round. The accent is alone for the
underline of *Article* or *Talk*, the notes' mark, *View page history*, the switch's track and the address box's ring.
The sizes are at the normal text size and grow with it. A menu's item height comes from the library widening an item's
highlight by half the spacing between items, so the spacing makes the 30 pixels; the bar's backdrop is as tall as the
bar and the tabs were the frame before.

| the controls | Dark | Light |
| --- | --- | --- |
| window, title, the tab shown, a switch's knob | `#202124` | `#ffffff` |
| bar and tab strip, a tab on it | `#35363a` | `#f1f3f4` |
| words and icons; muted; disabled | `#e8eaed`; `#9aa0a6`; `#5f6368` | `#202124`; `#5f6368`; `#bdc1c6` |
| address pill and the find bar's box; under the pointer | `#202124`; `#292a2d` | `#ffffff`; `#f8f9fa` |
| the new article's name box | `#202124` | `#f1f3f4` |
| menus and popups | `#292a2d` | `#ffffff` |
| hover; pressed; outline and dividers | `#3c4043`; `#4a4d51`; `#3c4043` | `#e8eaed`; `#dadce0`; `#dadce0` |
| accent | `#8ab4f8` | `#1a73e8` |
| a menu's shadow | black at 30, 16 and 7 per cent | half as dark |

Light's address pill is white, not the strip's `#f1f3f4`: on a strip of that grey a pill of it would not show.

| the page | Dark | Light |
| --- | --- | --- |
| background | `#101418` | `#ffffff` |
| text; muted (a kind, a source, a note, a count) | `#eaecf0`; `#a2a9b1` | `#202122`; `#54595d` |
| links, a "[?]", *Show all*, a fold's triangle, the spinner, the law in force, a page of notes' kind | `#88a3e8` | `#3366cc` |
| unreadable markup of the notes (section 8.1), as a red link | `#fd7865` | `#d73333` |
| a warning: a preview not saved, a name not taken | `#e5b25d` | `#886425` |
| headings in colour (the infobox's title and bands, a fold's - bold -, a subheading - bold -, a gallery box's name, a table's total) | `#f8f9fa` | `#101418` |
| infobox, contents, gallery boxes | `#1b1d21` | `#f8f9fa` |
| the infobox's title and bands, a gallery box's band, a table's header | `#27292d`, the gallery's over a `#54595d` rule | `#eaecf0`, the gallery's over a `#a2a9b1` rule |
| a front page's box of the blue kind (*In the news*, *On this day*, *Developing stories*, every box but the two below): body; edge and the rule under its band; header band; header words, bold | `#141a22`; `#3e4a5a`; `#1f2d40`; `#eaecf0` | `#f5faff`; `#a3b0bf`; `#cedff2`; `#202122` |
| a front page's box of the green kind (*From today's featured battle*, *Did you know…*) | `#14201a`; `#3e5a4c`; `#1f3a2d`; `#eaecf0` | `#f5fffa`; `#a3bfb1`; `#cef2e0`; `#202122` |
| borders, heading rules, map, legend and card edges | `#54595d` | `#a2a9b1` |
| a table's alternate rows; its total row | white at 3.5 per cent; `#27292d` | `#f8f9fa`; `#eaecf0` |
| tooltips and a page's preview | `#27292d` | `#ffffff` |
| buttons on a page, hovered, pressed | `#27292d`, `#404244`, `#54595d` | `#eaecf0`, `#dadde3`, `#c8ccd1` |
| fields, sliders, boxes to tick (edged a pixel in the borders' colour) | `#101418` | `#ffffff` |
| a map's place while it is drawn | `#27292d` | `#eaecf0` |
| a flag's edge | none | `#c8ccd1` |

**Army** (5 December 2026), from `army_green`'s back `#1e2216` (made opaque), panel `#262c1c`, frame `#3a4228`, frame
under the pointer `#4c5634`, olive `#58643a`, border `#606842` (made solid), text `#e2dec4`, muted `#8c8e70` and amber
`#e2a226`. Its strip is a step between the panel and the frame, so that the back's pill shows on it. Its page's muted
words are a lighter khaki-grey than the controls', to read in a box as on the page; its links a muted sky blue, which
no olive or amber in it is near; its marks amber, with the headings, where Dark's and Light's are the links' blue.

| Army: the controls | |
| --- | --- |
| window, title, the tab shown, a switch's knob; menus and popups | `#262c1c` |
| bar and tab strip, a tab on it | `#303722` |
| words and icons; muted; disabled | `#e2dec4`; `#8c8e70`; `#62644c` |
| address pill, the find bar's box and the new article's name box; the pill under the pointer | `#1e2216`; `#222618` |
| hover; pressed; outline and dividers | `#3a4228`; `#58643a`; `#606842` |
| accent | `#e2a226` |
| a menu's shadow | as Dark's |

| Army: the page | |
| --- | --- |
| background; fields, sliders, boxes to tick | `#1e2216` |
| text; muted | `#e2dec4` (11.9:1 on the page); `#a4a688` (6.5:1, 4.2:1 in a box) |
| links, a "[?]", *Show all* | `#9cc3e6` (8.8:1 on the page, 5.7:1 in a box) |
| headings in colour, a fold's triangle, the spinner, the law in force, a page of notes' kind | `#e2a226` (7.3:1) |
| unreadable markup of the notes; a warning | `#f0876e`; `#f08a4b` |
| infobox, contents, gallery boxes; a table's header; its total row; a map's place while it is drawn; buttons on a page | `#3a4228` |
| the infobox's title and bands, a gallery box's band (over a `#606842` rule); a button hovered, pressed | `#4c5634`; `#4c5634`, `#58643a` |
| a front page's box of the cool olive kind (every box but the two below): body; edge and the rule under its band; header band; header words, bold | `#2f3a2c`; `#5a6a52`; `#3f4d3a`; `#e2dec4` |
| a front page's featured box, a warm olive-brown (*From today's featured battle*, *Did you know…*) | `#3a3420`; `#75663c`; `#52482a`; `#e2dec4` |
| borders, heading rules, map, legend and card edges | `#606842` |
| a table's alternate rows | `#58643a` at 30 per cent |
| tooltips and a page's preview | `#303722` |
| a flag's edge | none |

**Each role of Classic's kept apart** (5 December 2026). Classic tells a heading from the text by its amber, and a box's
band from its body by amber at 16 per cent over white at 4; the first Light and Dark drew both in one colour - a front
page's header strip the box's own `#27292d` in Dark, every box alike - and that hierarchy was lost. Now each look keeps
it as an encyclopedia does: the main page's boxes in its own two families, the featured battle and *Did you know…*
green and every other box blue (`CWikiSection.Featured`, set where the main page makes them; a box of any other front
page, a newspaper's, is blue), each with a tinted body, an edge and band of its hue; the infobox's title and its bands on
the band's stronger grey over the box's body, which in Dark is darkened to `#1b1d21` under it; the headings in colour in
the encyclopedia's emphasised ink, a fold's label and a subheading bold, where that ink alone is near the text's; a
total row on the header's grey. Unchanged, and still apart: muted words (the dates, a count) from the text, and the
link's blue that a mark shares, as the encyclopedia's own progressive marks share it. Classic is drawn as it was.

There are no visited links. A rule fainter than a heading's (Classic's white at under 35 per cent) is the borders' colour
at that share of 35. A chart (section 5b) keeps its sides' colours in every look; its words and axes take the page's
text and muted colours, and on Light's white page its grid and shades are black where they are white on a dark one and a
calendar's steps deepen from a pale blue rather than brighten from a dark one.

**What is shared follows the look** (6 December 2026; until then a card was painted in Classic's colours whatever the
window's, and a saved web page was always the light encyclopedia's). A command saves through its menu item's own
saving, so each `wiki://export/...` below is the item beside it:

| what is shared | its colours |
| --- | --- |
| *Copy as card*, *Save the card…*, `export/card` (`style=card` or `nopictures`) | the look's: painted on its page's ground - in Classic the style's window background - with its page's colours pushed in the card's context (`CWikiWindow.PushPage`, popped in a `finally`), as a chart's or a map's picture already was |
| a chart's or a map's *as PNG*, `export/chart`, `export/map` | the look's (since 5 December 2026): the page's ground and colours, a map's edge, caption and legend in them |
| *Save picture (PNG)*, `export/page?as=png` | the look's: it is the screen's own picture of the window |
| *Save page (HTML)*, `export/page` | the look's, in its style (below, *Saving a page*) |
| *Copy the war in squares*, `export/card?style=squares`; a table's CSV, `export/table` | words alone: no colours |
| *Save map video…*, `export/video` | not themed: its titles, legend and credit are white over a dark band on the map itself, as a broadcast's are, with no page round them to match |

The map pictures themselves - a map's provinces, sea and terrain, painted by `CWikiMapPainter` or the renderer - are the
map's colours in every look, as the window shows them: what a map says is in them. A **mod's page** (section 6.2) is
drawn in the mod window's colours on its background, as in its own window, its Lua having chosen its colours for
those. The diff's red and green (section 9) and what find marks (amber) are translucent and read on either page. The font size is kept beside the look since 6 December 2026 (below). Before a second pass the
same day the dark controls were olive, with 48-pixel menu items and a filled Go.

**What the open window costs a frame.** A long page's draw list runs to several megabytes. The library's renderer
staged it through arrays rented from a pool that keeps none over 1 MB, so every frame made two new arrays on the
large-object heap; it now keeps them, grown to the largest draw seen (`addons/imgui-godot/third-party.txt` records the
change), and the charts keep their worked-out shapes (section 5b). *Measured* on the BlackICE 1950 save, Germany's page,
paused, the optimised build, a run of 45 seconds each (4 December 2026): the game allocated 408 MB a second with the
Wiki open before and 69 after - what it allocates with the Wiki closed, the map's building lookup most of it
(`worklist.md`, *Loose ends*) - a full collection every 5 seconds before and none after, and the frame went from 7.3 ms
(138 a second) to 6.2 (160). The page's pixels are the same to within one step of 255, which is the map moving behind
the window.

**Fonts and the text's size.** The library here (ImGui.NET 1.91) draws a font only at the sizes it was loaded at, and
one scaled is blurred, so the Wiki has fonts of its own at fixed sizes (`EWikiFont`), after the atlas's first font -
Liberation Sans at 16, which the mod windows and the AI debugger draw in and which is unchanged but for its letters
(Latin-1, Latin Extended-A and Windows-1252's characters of 0x80 to 0x9F, section 4, *A name held as its bytes*): the body in Liberation
Sans, regular and **bold** (`LiberationSans-Bold.ttf`, shipped with its licence), a bold 1.15 times the body for the
infobox's title, a statistic's heading and a preview's title, 1.35 times for a section's heading and the statistics'
chapter, and 1.7 times for the page's title. The menu's *Font size* chooses Small, Normal or Large - a body of 14, 16 or 19 pixels; only
the chosen size is in the atlas, which is made again after the frame it is chosen in, with the letters of the European
scripts only (Latin and its extensions, Greek, Cyrillic, punctuation, arrows, shapes). The choice is kept as
**`wiki_font_size`** in `openhoi_settings.txt` - `small`, `normal` (the default) or `large` - written as it is chosen and
read as the Wiki's window is made, in any game (`gameoptions.md`, section 5; until 6 December 2026 it was kept for the
program's run alone). The window's own measures - the infobox's 300, a flag, a chart's height - grow with the size.

**The window's size and place** (6 December 2026). Where the player last left the window and how large, kept as
**`wiki_window = { left top width height }`** in `openhoi_settings.txt`, in the library's pixels, given back as the
window is first shown, held to the screen where it no longer fits (no larger than it, wholly on it). **When it is
kept** (`CWikiWindowKeeper`, asked by the window each frame; tested in `WikiWindowKeeperTests`; 6 December 2026): a
move or a resize is the player's where the window's place or size, as the drawing library gave it, differs from the
frame before **while the left button is held** - a drag of the title bar or a border; not in the frame after the code
itself gave the window a place - its first, from the settings or the default, or one held to the screen - which the
library may have held to a least size of its own, nor what the library does with no button held (its own clamp of a
window to a display that shrank). It is kept at the button's release, once, and only where the place, rounded to whole
pixels, differs from the one kept: the settings file is written then and at no other frame; a change not let go of as
the game ends is kept then. A screen narrower than 200 or lower than 120 (`LeastWikiWidth`, `LeastWikiHeight`) - the
display may read nought while the game's window is minimised - or the game's window minimised (Godot's window mode)
is neither fitted to nor kept from, and the first frame back on a usable screen is not the player's either. Until then
a move was told from the size differing from the size last asked for, which on a screen smaller than the library's
least window would have kept a degenerate place, and written the file, each frame (`CWikiWindow.KeepPlace`); whether
the library's display size goes to nought when minimised was not established, so both it and Godot's minimised mode
are asked. The window's Begin and End, the font pushed after it and the page's BeginChild and EndChild are in `finally`
blocks too, as the looks' pushes already were, so a page whose drawing throws leaves no window or child open at the
frame's end. Game Options' Apply no longer writes these keys back as they stood when it opened (`gameoptions.md`,
section 5). The library's own memory of windows, `imgui.ini`, is not kept for it
(`NoSavedSettings`); until then that file placed it, first at 80, 110 and 1040 by 760. **With no place kept** it opens
at **1280 by 720, 16:9, centred** (`CWikiWindowPlacing`); on a screen that leaves less than that with 40 pixels at each
side, as wide as the screen allows at 16:9 (1223 by 687 on 1366 by 768). The main page stands in two columns where the
page is at least **820 pixels wide at the normal text size** (`CWikiWindowPlacing.FrontTwoColumns`, times the size
against 16), so where the window is at least **862** - that, the page's own 12, the window's padding of 8 at each side
and the page's scrollbar of 14 at most - and 1016 at the large size; 1280 is over both, with room for a reader to
narrow it.

**The title bar** (12 December 2026) is a desktop window's, as the mod window's and the AI debugger's are: no collapse
arrow, and left of the close box a button that leaves the bar alone and one that puts the window over the whole
screen, a double click on the bar doing as that one does (`CImGuiWindowFrame`; `modwindows.md`, section 7, *The title
bar*, has what each does and how it is made). What is the Wiki's own of it:

- **The place kept stays the one the player left the window at.** Over the whole screen the window is neither held to
  the screen nor kept from (`CWikiWindowKeeper` is not asked), and its bar alone draws nothing of the window, so
  neither is ever written as `wiki_window`. The frame the window is given its place back in is the code's placing,
  not the player's, though a double click has the button held in it. **A bar dragged alone moved the window**: opened
  where the bar was left, that place is kept at the button's release, as a drag of the window is
  (`CWindowFrame.TakeMoved`, `CWikiWindowKeeper.Moved`); a bar dragged and not opened again before the game ends is
  not kept.
- **A place given by the settings while the window does not stand at it** - the session's, as the window is made - is
  the one it goes back to (`CWindowFrame.Remember`).
- **Its bar alone, the window has no keys**, as it had none collapsed.
- **The video export's dialogs stay in front of a full Wiki** (`CImGuiWindowFrame.KeepInFront`).
- **Over the whole screen the page is as wide as the screen**: its text wraps at the window's edge, as at any width,
  which on a wide screen is a long line to read. A column of a readable width is not built (the user's to say).
- The page "How to use the Wiki" still says of the window only that its edges size it and its title bar moves it.

*Checked* the same day, BlackICE's working copy as Germany, `wiki://country/GER`, at 1760 by 990 with no place kept,
so the window at 240, 135 and 1280 by 720: `WikiWindowKeeperTests` has a window given its place back with the button
held keeping nothing, and one opened where its bar was dragged kept once the button is up. Pictures by
`--wikitry=frame:full` and `frame:min`: the window over the whole screen, the government's boxes eight to a row; the
bar alone, 1280 wide. And the buttons pressed by `--click`, with the change to the library's pointer that is not kept
(below, where `--wikitry=` is described): the full-screen button and its second press, and a double click on the bar and a
second, each left the window at 240, 135 and **no `wiki_window` written**; the bar left alone, dragged and opened by
its button left the window where the bar stood and `wiki_window = { 165 219 1280 720 }` written, as a plain drag of
the window by the same way wrote. With the mod window: `modwindows.md`, section 7.

**Tabs** (`CWikiTab`). Ctrl and a click, or the middle button, on a link - a flag alone too - opens its page in a new
tab after the one shown, left behind it as a browser does; with Shift as well, in front. A bar of them stands above the
page, always, as a browser's, with a "+" after them that opens a new tab at the main page, in front (Ctrl+T the same);
each titled by its page's title (the link's words until it is made; shortened past 30
letters, the whole and its address on hover - the window's own tooltip, the library's of a clipped tab not shown
(`NoTooltip`), so the title is not said twice), closed by its cross, the middle button or Ctrl+W; closing the last hides
the window, as the top bar's button does, and keeps it. A tab keeps its own back and forward, what is open, folded and sorted on its
pages, and how far down each page stood. Only the tab shown has its page made, beside the frame (below).

**The tabs are not kept.** They last while the game is open: a game started, loaded, or made again around the same
game by `tag` or `reloadinterface`, opens the Wiki with one tab at the main page. ~~**The tabs in the save** (6
December 2026): an enhanced save kept each tab's address, title and scroll and the tab in front
(`openhoi_wiki_tabs`)~~ - taken out the same day on the maintainer's word, the tabs to stay out of the save
(`savegame.md`, section 29); the Wiki's own settings in `openhoi_settings.txt` (section 5) are kept as before.

**Pages made beside the frame** (asked for on 2026-12-03: "a spinner while a page is being made, and the game not
frozen while it is"). A page took 0.3 to 1 second and more to make from a BlackICE game of the 1940s - a world war's
about a second - and was made on the frame's thread, the whole game standing still meanwhile. It is made instead on a
worker **in an hour's place** (`CSimulation.BeginReading`; `tick.md`, section 2): after a frame is drawn, where no hour
runs, the page the window wants is started there before any hour (`CSession.StartHours`, `CWikiWindow.TakeMaking`),
and **the game is held for it exactly as for hours** - `GameBusy`, so the HUD, the tooltips and the map's layers keep
what they showed, the map moves only its camera, every other click and key waits and is given out after, a command
posted waits, the mods' windows gather nothing, no hour starts, and saving, loading or leaving the game waits for it
(`CSimulation.Finish`). What goes on is the frame: the map drawn and panned, and this window - its bar, its tabs, the
page before. The clock stands still meanwhile and is not owed the time after. So the rule that nothing reads the game
while hours run holds as it is: the reader is the game's one reader while it runs, and nothing writes it.
- **What is wanted.** One page is made at a time (`CWikiMakingQueue`, in the interface library, tested in
  `WikiMakingTests`): the tab's page where it is still to be made, else a link's preview held under the mouse (below);
  the page wanted most lately waits for the one being made, and one asked for before that and no longer wanted is never
  begun. One made that is no longer wanted - the reader went on to another link, stepped back, shut the tab or the
  window - is not shown; it is kept among the pages made that day, as any page is, and shown at once if asked for again.
- **In three steps** (`CWiki.Prepare`, `Make`, `Finish`): the mods' pages and articles are gathered on the frame's
  thread - asking for them may make the screens' Lua state, which is that thread's; the page is made on the worker from
  what was gathered, with no Lua and no delegate asked; and what the mods' articles add to it (section 6.5), and the
  mods' box on the main page, are added on the frame's thread once the reader is collected, the game still unchanged.
  The page is the one made in one step (`CWiki.Page`, which the tools and tests call), as `WikiMakingTests` checks. The
  mods' own pages - their index, a mod window's page, an article, whose Lua is the frame's - are small and are made on
  the frame's thread at once, as before, while no hours run (`CWiki.MadeBeside`) - and so is the talk page of one of
  them, and a mod's list of stories (`wiki://stories/mod-…`), which gathers the mods' stories by their Lua where no
  page made before has. A talk page is titled by its page's title, and an article's is taken from its entry (`CWikiModPages.ArticleTitle`),
  never by running the article: built for its title on the worker, its Lua ran there, off the thread whose state it is.
- **While it is made**, the page before stays, and after a moment - 150 ms, so that a quick page does not flicker - is
  drawn faded under a turning arc and "Loading…" at the top of the page's area, and the tab's title is faded after an
  ellipsis, its card saying "Loading…" too; *Share*'s two savings are greyed, not to save the page before under the new
  address. A search typed meanwhile is run once it is done, and a link's card says "Loading…".
- **A page that cannot be made** - what was thrown making it caught on the worker, or on the frame's thread - is said
  on its tab, "The page could not be made:" and the first line of it, the whole in the log; it is not tried again that
  day but on Refresh - one no longer wanted too, a link's preview the pointer has left, which until 2026-12-03 was let
  fall and so made again, holding the game, at every hover. The game is not taken down. A table the Wiki reads once
  and keeps (`CWikiRecord`) is kept only once read whole: one whose reading throws is read afresh next time, not kept
  half made.
- **The record warmed ahead of the pages** (4 December 2026). Every index the pages read is made from the whole record
  and made again once it has grown, which it does every hour, so the first page after the clock ran paid for all of
  them. With the window shown, the clock stopped and no page wanted, the window hands the session a step of
  `CWiki.Warm` in a page's place (`CWikiWindow.TakeWarming`), the game held for it as for a page: the record read
  afresh and its battles worked out; the record book's commanders, units and countries; the divisions' roads; the
  stories, a pattern a step; the categories and the fallen. A page asked for meanwhile waits for one step at most and
  goes before the next. Only shown and stopped: hidden, its warming would hold the interface just as the player stops
  the clock to give orders, and with the clock running what it made is thrown away within the hour. What a page says
  is the same made warm or not (`WikiRecordWarmTests`). On BlackICE's save of 1 January 1945 (15.5 million rows), 16
  steps of 0 to 300 ms, some 1.3 s in all, the longest the commanders' record book; after them the main page is made in
  about 100 ms where it took 0.9 to 1.7 s, a unit's in 160 ms where 580, a battle's 190 where 900, the records 75 where
  700, the stories 50 where 0.8 to 1.2 s, a country's 180 where 460. On BlackICE's save of 1952 (32.4 million rows),
  the fast build, 5 December 2026: some 3.4 s in all, the commanders' record book again the longest step, about 0.76 s
  (section 4, *A unit's side in a battle is its owner's*); after it the main page in about 310 ms, a battle's 70 to
  280, a campaign's 230, the list of countries 61 where it was 17 before its army chart (section 4). Since 10 December
  2026 the indexes grow with the record (below), so after the clock ran the steps are a few hundred milliseconds in all
  on BlackICE's 1960 save, and the whole making is paid once a game, as the window is first opened.
- **What the window holds while it is shut** (10 December 2026; until then it kept all of it for as long as the game
  lasted). Measured on BlackICE's 1960 save (56 million rows), warm, eight pages made: the record's indexes some 920 MB,
  made in 17 warming steps of 5.4 to 6.1 s in all and 3.0 GB allocated, the longest step - the battles, or the
  commanders' record book - 1.1 to 1.9 s; the search's index and its shared names 91 MB of them, the categories 35. The
  eight pages kept 84 to 92 MB, each made again warm in 0.1 to 1.8 s; the records of past days 14 MB and the revisions'
  days 6. Pages do not hold the record: letting the indexes go with the pages still kept frees 970 to 990 MB.
  - **As the window is shut** (`CWikiWindow.LetGoAsShut`, seen on the first frame it is not shown, however it was shut):
    the pages kept are let go but each tab's own, which it shows again at once as it is opened - the links' previews
    and the pages gone back from; the past days' records (`CWiki.LetGoPast`); the search's list. **Not while a page is
    being made or the record warmed beside the frames** (since 12 December 2026): the reader asks the Wiki meanwhile - a
    past day's page takes that day's record from the list let go here - and nothing else may ask it then
    (`CWiki.Make`); a window shut meanwhile lets go on the first frame the reader has been collected
    (`KeepWhileShut`). Until then it let go at once, on the frame's thread, under the reader.
  - **The indexes are kept, shut or not, for as long as the game lasts** (since the indexes grew with the record, 10
    December 2026, below): the next page grows them with the rows the hours added meanwhile. ~~**The indexes**
    (`CWiki.LetGo`: the record read, every index it keeps, the warming's place, the categories, the search's index, its
    shared names and battles' bare names, the revisions' days) **are let go as soon as the record has grown since they
    were made** (`CWiki.Outgrown`) - an hour's rows, so within the first hour the clock runs - when the next page would
    read the record afresh and make them all again anyway, so letting them go costs nothing; **and otherwise after two
    minutes shut** (`IndexesKeptMs`): a window shut to give an order with the clock stopped and opened again shows its
    pages, its search and its links' cards warm, and one left shut gives the memory back. Only while no hours run and no
    page or warming is being made. Opened again after, its tab's page is shown at once and the record is warmed again
    step by step as after the clock ran. In the client, on that save: some 100 MB of live memory given back as it is
    shut and 975 MB more with the indexes; opened again, the page in 10 to 12 ms and the warming done 4.4 s later
    (`performance.md`, section 20).~~ Withdrawn the same day: letting them go made the next page read them whole again,
    five or six seconds, where growing them costs a fraction of a second (`performance.md`, section 21). `CWiki.LetGo`
    is still there, for a test or a tool.
  - **On leaving the game** - the menu, another game loaded - all of it goes with the session, whose child the window
    is; nothing static holds the Wiki.
  - What a page says is the same: every page is made from the record as it stands, and a hatnote's names are made
    afresh where none are held, as the warming makes them (`WikiRecordWarmTests`). On the 1960 save, ten pages - the
    main page, war 5, battle 222622, the USA, Germany, war 5's battles, campaign 222622, Germany's order of battle, the
    countries and the record book - and on the base game's 1942 save thirteen, came out the same, text and saved HTML
    with every map frame painted, before the change and after it, and made again after the indexes were let go.
  - **Building them in the background** after a load, so that the first page is warm, is not done. The indexes read the
    game as well as the record - wars, commanders, governments, units, notes - which a command changes at once with the
    clock stopped and the hours change as they run. Run in a page's place - the game held - it would hold a hidden
    window's interface for the five or six seconds the steps take. Once made, they grow with the record (below), so the
    cost is paid once a game, at the first opening of the window.
  - `--wikitry=` has `mem`, `mem:full` and `shut:30` to measure it in the client (*Trying it*, below).
- **The indexes grown with the record** (10 December 2026; until then every one was made again from the whole record once
  it had grown, every hour). A record read again after the record grew (`CWiki.Record`) takes over the indexes of the
  one before and grows them (`CWikiRecord.GrowFrom`) where what they then hold is what they would hold made whole from the
  record as it stands; every other index is made again as a page asks for it, as for any record read. The record before
  gives them up and holds none after. Never as of a past day. `CWikiRecord.GrownIndexes` and `RemadeIndexes` say which
  grew and which were made again, for the tools; a growth that throws half way lets the record go whole
  (`CWiki.Record`), and the battles' own that throws lets the battles go with what it had told of itself, so that the
  book, the stories and the campaigns are not grown from it (`GrowBattles`). **`OpenHOI3.SaveCheck wikigrow`** sets a
  grown Wiki's pages beside a whole one's on a save played on (`docs/savecheck.md`).
  - **Each index, by what it reads.**
    - *Grown from the rows added alone* - a fold over a table's rows in their order, each row added in turn: the changes
      of hands by province; the units' kinds, names and divisions, and the units that held a brigade or ship; the
      brigades' and ships' names, read whole where a brigade made since was known before, by a making or a sinking; the
      divisions' roads, read whole where a division made since was told made or moved before; the commanders the record
      names (the record book's); how each unit left (the stories'); the landings and the capital ships sunk (the titles').
    - *Partly: the settled part kept, the rest made again* -
      - **the battles** (`GrowBattles`): every engagement begun before the first one still being fought as they were read
        had ended, so it stays as read, in the battle it was placed in, with its camps. The engagements from that one on
        are taken out - last first, so that the dictionaries keep their order - and placed again with those begun since,
        each place's battles set back to how they stood before it (`CWikiBattleGrowth`): those ended since from their
        rows, those still fought from the game. The countries the game gave an engagement still fought are let go and
        given again; the rows of `battle_country` told since are added. The camps of every battle touched are worked out
        again; whether a battle is over is kept once it is, its camps' countries and what it cost on land for those
        untouched; the sides and camps of `battle_unit`'s rows of the engagements placed again worked out again. Read whole
        instead where a row since would change an engagement that had ended - its end told again, a country of it told,
        a change of hands at or before its start - a number told twice, or the provinces that are cities changed.
      - **the titles** (`CWikiBattleTitles.Grown`): a place is named again where a battle of it was touched, one was not
        over as they were named, or a change of hands, a landing or a capital ship sunk was told there since, or a ship
        made since in a fleet that fought there at sea; every other place keeps its titles. Named whole where the
        capitals, the capitals first declared in play, the provinces' cores or worth, or the hour capitals were first
        kept from have changed. **The capitals first declared in play** (`CCountry.OriginalCapital`, which a "Fall" is
        told by at any hour) are among them since 12 December 2026: a country that declares its first one in play - its
        capital lost, or moved by an event - adds to them with no row of any table, and until then the grown titles
        kept the set they began with (`WikiRecordGrowTests`).
      - **the strength lost by engagement**: the engagements the game's losses were added to summed again from their
        rows, every row since added.
      - **the record book** (`CWikiRecordBook.Grown`): a battle's bouts are kept where it was settled as the book was
        made - over, and two days past its end, the ground taken in them its attackers' victory - and untouched since;
        every other battle's bouts are made again as the whole book makes them, a battle at a time (its commanders as
        `LeaderBattles` finds the battle among each one's), and each one's bouts put in order again. The commanders with a
        bout are in the order of their ids, the units in that of their first rows, the countries in that of the battle
        each is first met in - put in that order again where one moved. Made whole where a commander's service, which
        says whose battles he fought, has changed, or a unit's kind. **The battles made again are every one touched and
        every one not settled as the book before was made, with a bout in it or none** (`CWikiRecordBook.Again`; since
        12 December 2026): a book made whole asks every battle as it is made, a grown one those it made again, which
        are all that can be unsettled. Until then only the battles some part of the book made so far had a bout of
        were asked, so that with the commanders alone counted - the main page's stories count no more - a battle with
        no commander was never looked at again, and the unbeaten runs, which find their divisions again by this set,
        kept a division as it was found before its last battle was over (`WikiRecordGrowTests`).
      - **the stories' facts** (`CWikiStoryFacts.Grown`): each unit's land battles read again for the units with a row
        of a battle touched or added since; the victors kept for the battles the book kept.
      - **the campaigns of a war settled**: one that ended a year and a landing's reach before, none of whose engagements
        were touched, with no side or raid told since and the capitals and provinces as they were, keeps its campaigns,
        bound to the record read now. Every other war's are made again as a page asks.
      - **four of the story patterns and the unusual battles** keep what they found (`CWikiStoryGrowth`): the rebuilt
        divisions each division's high point, low and recovery, found again for those with a month, a brigade's move or
        a land battle told since; the returns and the unbeaten runs each division's finding, found again for those whose
        land battles were read again, that fought in a battle the book made again, that were told made or gone since -
        and, the returns, whose provinces taken may have changed; the clean sweeps each commander's, found again for those
        whose bouts the book made again, a sweep's story kept as told where the battles it names kept their titles (the
        titles say which they renamed); the unusual battles each battle's facts, told again for a battle not settled as
        they were told, the counts of each fact and set of facts moved where they came out otherwise, and the battles
        with a set no other has looked for among the holders of the sets held by 256 or fewer - sifted whole where a set's
        holders were lost. Every other story found is told again from the record as it stands, so that a name in it - a
        battle's title moves - is the name now.
      - **the search's index** is made again, each name's folding taken from the index before where the name is the
        same, a few places on at most; a set of pages made only for a name a second page has.
    - *Whole: they read the game as it stands, or everything* - the game's open battles and their losses so far, the
      engagements still fought with a commander named, each war's engagements, its losses, sides and belligerents, a
      commander's battles and what he inflicted, the units in service, the other story patterns (the giant killers, the
      ships afloat, the capitals, the sieges, the pockets and the campaigns' divisions),
      the categories, the fallen, the year's leaders, rivals and pairs of the book, and the pages themselves. Each is
      made again as a page asks; the warming makes those it makes.
  - **Grown as the next page asks, not on the hours.** Grown on the worker in an hour's place, after every hour, it
    would add what an hour's growing costs to every hour while the window is shut; grown as the next page or warming
    step asks, it costs that once, for every hour since, and never while the Wiki is unused. Measured below.
  - **What a page says is the same.** `WikiRecordGrowTests` grows a Wiki's indexes a step of rows at a time - an
    engagement begun and still fought, ended, joined within its lull by another, a change of hands, a new place fought
    twice, a month with nothing of battle - and sets every page and every index beside a Wiki that reads the record
    whole; and a row that changes an engagement that had ended makes the battles read whole, the same again. The
    scratch program `wikigrow` beside the savegame tool (`performance.md`, section 21) does the same on a save played on: the base
    game's 1942 save, grown after 1, 5, 24, 72, 168, 336 and 720 hours, and BlackICE's 1960 save after 1, 23 and 696:
    every page the same, and what every index holds - the battles with their titles, ends, victors, camps and costs, each
    row's side and camp, the book's every bout, the roads, the provinces taken, the campaigns of every war, every story
    and the unusual battles, the search's index and its shared names and five searches - the same.
  - **Nothing of a record before is held.** A campaign bound to the record read now worked out its leaders, at first,
    through a closure over the campaign it was bound from, which held the record before and so every one before it:
    on the base game's save, 48 hours grown one at a time kept 48 records alive. Its battles are taken alone now; none
    is kept, and what a grown Wiki holds is what one made afresh holds (`performance.md`, section 21).
  - *Not the original's, and built so*: a ship made after a battle at sea in a fleet that fought it counts among the
    fleet's ships as the battle began (`CWikiRecord.UnitOfBrigadeAt` takes the fleet it was made in for any hour before
    it moved), so such a battle may lose its "Action" title as the fleet is built up. Grown or whole, the titles say
    the same; the growth names the fleet's battles at sea again for it.
- `--screenshot=` waits eight frames after the tab's page is made, ten seconds at most, where before it waited eight.

**Pages kept, and going back.** The last pages made are kept, eight a tab and eight more, each with the day it was made
on: a page asked for again on the same day - a step back or forward, a tab shown, a link's preview, the window shown
again - is drawn at once and not made again; on another day, or on Refresh, it is made again. Back and forward put a
page where it was left, scrolled as it was, its folds, sorts and "Show all" as they were: what is open is kept by the
page's address and the part's number among the parts of the page that open and shut, in the page's order
(`CWikiFind.Parts`) - the same however much else is open and when the page is made again as it was - and a table's
sort the same way, with its headings: a page that gains a part before a sorted table, made again on another day, moves
the numbers, and a sort kept for one table is taken up only by one of the same headings, and never by a column a table
lacks - that sorts nothing. Home and End, where nothing is typed, go to the page's top and foot.

**The contents.** Under the lead (and under the infobox where it does not float), a box "Contents" that folds: the
sections numbered, then the statistics' chapter and its sections under it, 8.1, 8.2; a click scrolls to the heading,
where it stood when last drawn. Shut on a page of fewer than five sections and statistics, open on one of five or more,
and as its reader left it after; none on a page of fewer than two, a main page or a mod's page.

**The filter bar** (9 December 2026; `CWikiPage.Filters`, `CWikiFilterBar`, `src/Screens/CWikiWindowFilters.cs`).
A page's filters, between its lead and its contents - an order of battle's for now (section 4, *Filters*), the model
any page may fill. Each filter (`CWikiFilterGroup`) is its label, muted, then its choices (`CWikiFilterOption`: words,
a count, an address, whether chosen, a depth): a row of small buttons, the chosen one marked as the map's modes are
(`EWikiFilterStyle.Chips`), or a box naming the choice that drops down every choice, a step in by its depth with its
count muted after it, scrolled to the chosen one as it opens (`Menu`). Then the search box with its hint, and a cross
beside it once something is searched for. The parts flow onto as many lines as the body's width needs. Under them, muted,
how much is shown, and "Reset filters" as a link; what the address held that the page could not read, in red. **Every
choice is an address** - the page's own with its query set (`CWikiQuery`) - opened in the tab as a link is: the window
keeps nothing but the words being typed, and Enter opens the page
searched for. The words typed are the tab's (`CWikiTab.FilterTyped`), kept over the page's identity and what its
address searches for (9 December 2026): choosing another filter, the page made again as the game runs on, or another
tab shown and this one again leaves them as typed; a search made or cleared sets them from the new address. Until then
they were kept over the bar itself, a new one each time the page was made, and went at each of those. A page saved as HTML has no bar; a filtered one says under its lead which filters and how much they show
(`CWikiFilterBar.Summary`: "Filtered - Kind: Land; Type: Armor. 176 of 2,698 units in service and 9 of 5,113 gone
shown.", BlackICE's 1952 USA). The savegame tool writes it `[filters]`, a line a filter.

**Galleries** (4 December 2026). A table may carry a gallery (`CWikiTable.Gallery`, `CWikiGallery`): its rows drawn as
boxes, an encyclopedia's gallery of small officeholders' infoboxes - a country's government and its laws (section 4). Called
a gallery, never a card: "card" is the share card's. The rows stay the table's - a box draws its row's own cells, and
lines of its own beside them - so what reads a table reads a gallery unchanged: a past page's dated links, the text a
comparison of two days reads, SaveCheck's dump (which marks the table `[gallery]`). Find in page reads each gallery as it
is drawn (`CWikiFind.Find`, from 4 December 2026): box by box in the order
shown, a box's band, its lines - a cell of its row or its own words, "National Socialist", "Since 12 May 1941 · 964
days", "Before: …", "changed twice" - then the cells it does not draw; a row with no box after them all. Until then a
box's own words were not found and the places found went in the table's order, so that Next jumped about. A box is 160 units of the
text's size wide (`CWikiGallery.BoxWidth`), with gaps of 8, so that it grows with the text; under its band - the row's
first cell, bold, on a tan ground - a picture at 100 high by its own shape (a texture of any size drawn so), or a row of
pips, then its lines, each centred and wrapped at its spaces. **Each row of boxes asks the width at its own top**, as a
paragraph does: beside the floating infobox the narrow width, below it the page's; it holds as many boxes as fit, at least
one (`CWikiGallery.Across`), **centred in that width** (`CWikiGallery.Left`), and is as high as its highest box. The
boxes' contents are drawn first and their grounds after, behind them (the draw list's two channels), so a box is laid out
once a frame; a line's breaks are kept by its runs, its width and the font's size. What find in page found in a cell a
box draws is marked in it; in a cell it does not - a term's day as the table gives it, a law's earlier chain - the whole
box is marked, and scrolled to. The portrait leads to the minister's page as his name does. A table with a gallery is
always drawn and saved as its gallery. From 4 to 5 December 2026 a switch in the bar's menu - "Government and laws as:
Gallery | Table", kept as `wiki_galleries` in `openhoi_settings.txt` - drew them as their tables instead; it was dropped,
and a file that still holds the key loads, the key read quietly - the file is read at every Wiki window made, and a key
the game once wrote is not reported each time - and not written back.

**Previews of links.** A link held under the mouse half a second shows a card: its page's kind, its flag or picture, its
title, the first two lines of its lead and up to four rows of its infobox that have a label and a value. The page is
the one kept, else made beside the frame as a tab's is, after the tab's own (above), and kept; meanwhile the card says
the link's words and the kind of page it goes to, and "Loading…" - or, while hours run, that the preview waits. Since 6
December 2026 the card ends with a muted line, "Ctrl+Click or middle-click to open in a new tab." (`WIKI_PREVIEW_NEW_TAB`,
`DrawPreview`), the card of a page not yet made too, not a URL command's; it shows only with the card, so it has no
tooltip or delay of its own.

**Find in page** (Ctrl+F). A bar under the address bar: a box, "3 of 17", the previous and the next, a cross. Typing
finds as one types and goes to the first place; Enter the next, Shift and Enter the one before; Escape, or the cross,
shuts it. Case and accents aside, as the search folds them ("lodz" finds Łódź), across the runs of a paragraph, a cell
or an entry read as one text, so a phrase over a link is found. Every text a reader can open is searched - a shut
fold's blocks, a capped table's, list's or timeline's rest, an event's text - and the place gone to opens what hides it
(a table's rest only where the row is past the cap in the order shown) and is scrolled to where it is not in sight.
What is found is marked amber behind the words, the place gone to stronger. Searched: the title, the line under it, the
infobox's title, labels and values, the lead, the headings, subheadings, paragraphs, notes, hints (pinned when gone to), timelines, lists, tables'
cells, folds' labels and events' texts, a map's captions - the infobox's, held by its scene, and each frame's - and a
slider's or a switch's names of its steps (from 4 December 2026: going to one steps the map to its moment; a step's name,
on a slider's bar or a button, is marked as a whole), the page's foot - its succession and navigation boxes - last; not
the dates of a timeline, a table's headings (a gallery would have nothing to go to), a map's key, the contents, a chart. A part that opens and shuts is known by its number in that walk
(`CWikiFind.Parts`), the foot's folds too, so that one opened stays open when the page is made again. The
walk is `CWikiFind`, in the interface library, tested (`WikiFindTests`). Ctrl+F, Ctrl+W, Home, End and Escape over the
find bar are the window's own while it has the keyboard - it was clicked last, and nothing outside it since - and reach
neither the library nor the game (`CWikiWindow._Input`, before the session's own input). Collapsed to its title bar,
or hidden, it has not the keyboard, however it was clicked. Shown again, it has it once more: the library focuses a
window as it appears.

**Escape shuts the window** (the user's word, 2026-12-17: "if I have the Utility, or the Wiki open, make esc close
them. Right now that press does nothing to them" - while the window had the focus the library's own layer took the key,
and the game never saw it). In this order: a box typed into lets the key go to the box, which it leaves (a note's box
keeps its text, section 8.1); the find bar open, Escape shuts the bar; a popup open, the library shuts it; and else,
while the window has the keyboard, Escape shuts the window, and nothing behind it sees the key. Where the window is
shown but something else was clicked last - the map, the game's interface - Escape goes to the game as before, and
what the game leaves - a selection on the map lets go first - shuts the window instead of opening the in-game menu
(`CSession._UnhandledInput`, `HideAWindow`); with the mod window shown too, the one focused later, which stands in
front, goes first, one a press (`modwindows.md`, section 5). With neither shown, Escape opens the menu as it always
did (`ingamemenu.md`, section 1). **Checked** 2026-12-17 in the client under BlackICE, by `--click=`'s `esc` beside a
control run that pressed nothing: the Wiki shut with nothing behind it; after a click on the map, the first Escape shut
it and the next opened the menu; with both windows shown, the mod window (shown last) went first and the Wiki next;
with neither, the menu opened.

**The infobox
floats** at the top right, 340 wide - about an encyclopedia's 22 em, its labels' column as wide as its widest label
within a third and nearly half of it, so that a label and its value seldom wrap - as an encyclopedia's does: what starts
beside it is as wide as what is left, what starts below it takes the page's width, so a long table under it is not
squeezed; in a window under 700 wide it comes after the lead, centred. A page with no infobox (`CWikiPage.HasInfobox`: the lists, the search's results) has none. A
main page is two columns of boxes, the first the wider, in a window 820 wide or more, else one; a box's heading on an
amber band, every kind of block under it, each of its paragraphs linking what it names. Section headings have a faint
rule at the body's width; the statistics' sections none. In running text - a lead, a section's paragraphs - countries carry no flags and a page is linked the
first time it is named, as an encyclopedia does; tables and the infobox keep both. A link is coloured, underlined whole
while the mouse is over it; bold is drawn in the bold font; the infobox's title is larger and bold, its labels bold, a label too long for its column with its value under it. Flags from
`gfx/flags/<TAG>.tga`; a picture at the top of the infobox, by a file's path or a sprite's name
(`CSession.PictureLookup`); charts at the window's width with a value axis and time ticks of months or years as the
span suits, up to four lines; the axis's gridlines on a step of 1, 2, 2.5 or 5 of a power of ten, always a whole one (never below 1, 2.5 only from
25), a half step's label
keeping its half (2.5, 7.5, 12.5k), the window's and a saved page's alike (`CWikiChart.ValueAxis`, `AxisLabel`). A table's figure columns are as wide as their widest figure; a sortable table sorts by a
heading's click, again the other way. What a page builds its sections of (`CWikiBlock`), each drawn with a small gap after it and none inside it:
- a **timeline** (`CWikiTimeline`): two columns, the date muted and at least as wide as "30 September" so that the
  years of one history line up, left blank where the entry before gave the same date; the entry beside it, flags and
  every link drawn;
- a **list** (`CWikiList`): a bullet an item, hanging, or inline, "A, B, C and 12 more", the rest on a click;
- a **fold** (`CWikiFold`): a triangle, an amber label and a muted count ("1939  15 entries") that open and shut the
  blocks under it; a fold inside another fold's blocks is drawn a step in, 16 at the normal size, with all it holds, so
  that a tree of them - an order of battle - reads as one;
- a **table** with `Cap` shows that many rows - after its sort - and "Show all N" under it, "Show fewer" once open; a
  total row stays last however it is sorted; a `Fit` table is as wide as its words while the page has room for them;
  a table with no rows is not drawn. **Every column's width is worked out from every row** (`NaturalWidths`,
  `ColumnWidths`) and set fixed each frame: figures as wide as their widest; each word column but the widest as wide as
  its words up to three tenths of the room, the widest - a trait's effects - what is left, a third of the room at least
  (the others giving way by their widths), wrapping where it must; a table not fitted then fills the page. A cell is
  measured as it is drawn: bold where it is, a flag only where its picture is, an entry's triangle. Until 2026-12-03 the library fitted a column to the rows drawn, so a long
  table's columns moved as it scrolled, a table took the widths of the one drawn in its place on the page before, and a
  fitted table's long words ran off the page (the maintainer's, on the traits: "keep the sizes stable while scrolling
  and have the lines wrap when too long"). A table shown with more than 100 rows - a war's every battle, "Show all
  1,017", every trait - draws only the rows in sight, wrapped as any other: each row's height as last drawn is kept for
  the page's width and the text size, a row not yet drawn taken as high as its widest cell's lines at its column's
  width, and the rows out of sight above and below stand as one empty row each, the rows striped by their place, not
  the library's count; find follows the place it goes to until it stands still, rows above it taking their heights as
  they are first drawn. It had been the library's list clipper, which needs
  rows of one height, so its cells did not wrap. The 343 traits of BlackICE's 1942 save, every row open, draw in 0.1 ms
  a frame. A cell's text and
  a run's words are worked out once a page, not every frame. Rows are ruled across, not down; a figure column's heading stands at its right as its figures do,
  and each heading of a sortable table has a mark drawn after it, not a glyph (the typeface has neither), sized to the
  text and counted in the column's width: a short muted bar (━) where the table is not sorted by it, a solid arrow in
  the heading's ink where it is, up ascending (🡅) and down descending (🡇) (2026-12-05; until then only the sorted
  column had a mark, so nothing said a table sorted); a table that does not sort has none;
- a **strip of maps** (`CWikiMapStrip`, an encirclement's): over it the map's three modes offered - *Mixed*,
  *Political* and *Factions*, the one shown marked (until 6 December 2026 four, *Roles* the fourth; from 6 to 8 December
  two, without *Political*; section 5a); its frames laid out as the strip says (section 5a, *How the window draws
  them*: a slider, a switch or a row, else one under another), a frame of a column four fifths of the body's width and
  centred, 3:2, its caption under it, muted and centred - below the floating infobox where it would start beside it, so that it has the
  page's width; then a legend under them, a small edged swatch and a muted label a shade the mode shows - in a frame
  of roles alone "Encircled · Japan and allies · China's side · Others", only the roles shown. A frame is its moment of the strip's
  scene, drawn by the GPU at its block's size in the mode chosen, with no pan or zoom (section 5a); by roles alone, grey shades - the sea near black, others' land light grey, the trapped side's a little
  darker, the encircler's side dark grey, the pocket red; a thin darker line where one province meets another of the
  same holder, a stronger one where the holder or the role differs or land meets sea, none between seas. It is drawn only
  while no hours run, its last picture kept while they do. A frame of roles alone (a strip made before scenes) is painted
  by `CWikiMapPainter` at 960 by 640 as before, once, and kept with the page. The text dump (`OpenHOI3.SaveCheck wiki`)
  writes a frame a line: its caption, how many provinces of each role its view holds, and the view; then the legend, the
  sides and each holder's colour; with `maps=FOLDER` it paints every frame in each mode offered to PNGs;
- a run `FlagOnly` is a country's flag alone, its name on hover, a link; a run `Muted` is greyed.
An entry or a run with a text behind it - an event - is a triangle and its words, in its line, costing no line while
shut; a click on either opens the text under it, muted, a faint bar beside it. What is open, folded or shown in full
is the tab's own, by page and part (above), so it stays while the page is read and when it is gone back to; a click
acts as the button goes down - the library's tree node opened on the press over its arrow and on the release over its
label, and one click opened and shut it again. A new page opens at its top. The search's names - ten as one types (`CWiki.SearchIndex`: every name folded once for the record and the game's wars, governments, commanders and countries with units as they stand - made again, from the record read afresh, when a page reads it afresh, one of those changes, or - as the box is clicked into - the record's tables of units, brigades, names, encirclements and governments have grown: a division raised since the last page was built is found (the maintainer's review). Not on that growth as each letter is typed: BlackICE's AI raises units of nothing every hour, and the index made again after each hour stalled a letter by most of a second while the clock ran (the final review of 3 December) - and made as the box is clicked into, or at the first letter where the click came while hours ran; a letter then filters it in about 2 ms where it went through every war, battle, unit and province again, 100 to 400 ms a letter in a BlackICE game of 1942, and stuttered - the user's, 2026-12-03), a row a page, its kind on
the right - are a list over the page under the address box; the arrows choose one, Enter or a click opens it, Escape
shuts it; Enter on a name opens the page of that name, else the search's results (`wiki://search/<text>`). The list
stands while the address box has the keys or the mouse is over it, and while a row is held: the press takes the keys
from the box, and the library's plain hover answers no while an item is held, so until 2 December 2026 the list went
at the press and its row never saw the release - a click opened nothing. The arrows reach the library through the
window's own input (`CWikiWindow._Input`, as `CModWindows._Input`), since `Main` stops every arrow before the
library's layer: until then neither the list's Up and Down, the box's Left and Right, nor Alt with an arrow did anything.
Only those take an arrow (2 December 2026, after the merge's review), and a mod's page shown in the Wiki, whose lists
walk by them as in the mod window: a press is the window's while it has the keys (`CWikiWindow.TakesKeys`) and a box of
its is typed into, Alt is held or a mod's page is shown. The keys are not the window's while the console or the chat is
open (`KeysElsewhere`) - unless a box of the window's is typed into, whose letters are the window's then (the game's
boxes stand aside, `TypingElsewhere`), and so its arrows and keys. Before, every arrow was taken once the Wiki was
clicked last, the Wiki being asked for input before the console and the chat, so the console's history and the chat's
caret lost theirs; the window's other keys - Ctrl+F, W and T, Home, End and Escape - follow the same rule (Ctrl+W typed
in the chat had closed a tab). The mod window (`CModWindows._Input`) keeps the same rule, asked before the Wiki: it took
every arrow while any of the library's windows had the focus, the Wiki's too, so with it shown the Wiki's rule never
ran; it now takes a press only while its own window has the focus. It also hands the library every press over any of
the library's windows, so the Wiki's input never sees a click on itself: a press over the Wiki - its title bar too,
collapsed - gives it back its keys as the window is drawn, not as the event comes, asked of the pointer
(`IsWindowHovered`) and not of the focus, which the library moves later in the frame and so answers for the window
focused before the click, wherever it landed (a right click on the map had kept the keys). Before, with the mod window
shown, one click on the map lost the Wiki its keys for good. Arrows taken for a mod's page hold the map's arrows too
(`HoldsArrows`), as the mod window's do. A release always reaches the library and is not taken, by both windows and with either shut:
one held in the list and let go over the map, or as the window was shut, had left the arrow held in it, the caret
running on later.
Checked with a run that fed the library the scripted pointer (section 5, *Trying it*): "berlin" typed, a click on
"Berling" opens his page where before the list vanished on the main page; Enter opens the disambiguation, and three
Downs and an Up then Enter the second row, Berlin the German commander. "Copied"
and "Nothing found" go after three seconds. The mouse's back and forward
buttons and Alt with an arrow step back and forward. The window is kept on the screen. A page is made only in an
hour's place, no hour running (*Pages made beside the frame*, above), and drawn every frame; it is made again on
Refresh and on a move to an address not kept for the day (above). A page takes 1 to 80 ms to make from a 1942 save of
Their Finest Hour (`OpenHOI3.SaveCheck wiki`), 0.3 to 1 second and more from a BlackICE game of the 1940s.

**Text is drawn as it is, never as a format.** ImGui.NET hands the string of `TextColored`, `TextDisabled`,
`TextWrapped` and `SetTooltip` on as printf's format, and what the window draws is a page's text, a mod's localisation
and what is typed into the address box - any of which may hold a `%`: a tab's card at `wiki://search/%s%s%s` read
arguments never passed and took the program down, and an order of battle's "strength 85%, organisation 62" was a
format too. So the window calls none of the four: every text goes through four helpers of its own - coloured,
disabled, wrapped and a tooltip - that draw it with `TextUnformatted`, which a search of the window's files, `CWikiWindow*.cs`, confirms (found in
review, 2026-12-02; the talk tabs' "Article" and "Talk", a mod's localisation, went through `TextColored` until 4
December 2026). `TextUnformatted` and not the `%%` escape of `CImGuiCanvas.Plain`, which a
mod's page draws through, so that there is no escape to forget. Checked with `--wikitry=address:%s%s%s;tabtip` beside
`address:zzplain`: the card says `wiki://search/%s%s%s` as typed; the same run with the tab's card drawn by `SetTooltip`
again crashed.

**Hints** (section 4, *Notes and hints*; `src/Screens/CWikiWindowHints.cs`). A hint's marker is "[?]" in the link's
colour at three quarters of the body's size, drawn on the draw list from the body's face at the top of its line, so it
stands raised: after a section's heading, after a block's subheading, on a short line of its own at the top right of a
block with none (at the right of a fitted table as last drawn), and after a run's words, glued to them. Hovered, the
hand cursor and its text in a tooltip, in the body's face whatever heading it stands in, with a muted last line "Click
to keep it open" ("Click to put it away" once pinned). A click pins it: the marker on a faint ground of the link's
colour and its text printed, muted, where its note stood. Pins are kept by the tab by the page's address and the
hint's holder's number among the parts (`CWikiFind.Parts`, the key `p<n>?`), as a fold's state is, so a page made
again keeps them. Going to a find in a hint pins it. **"Show explanations"**, in the bar's menu after *Font size*, prints every
hint, the old look, and is kept as **`wiki_explanations`** (`yes` or `no`, the default) in `openhoi_settings.txt`
beside the text's size, written as it is switched (until 6 December 2026 for the program's run alone). Every tooltip of the window now wraps at
some 36 of the font's sizes (`Tooltip`), so a long hint is a paragraph and not a line across the screen. Checked
2026-12-04 on the base game's 1942 save, the First Battle of Mega (`wiki://battle/46`): the Result's marker hovered
with the library's pointer held on it (a local change to its backend, not kept - `--click=` does not reach the window)
gave the grading rule wrapped, a click there pinned it under the section's paragraph, `find:hundred men` went to the
first of four places, each in a hint, and pinned it, and "Show explanations" printed them all.

**Trying it.** `--click=` cannot reach the library's window, whose pointer is the real one; its keys it can -
`--click=w2;ckf;type:danzig;enter` opens find, types and goes to the second place. For the rest the window reads a
developer's switch of its own, `--wikitry=`, steps apart by ';' played one each twelve frames once the page is made:
`tab:ADDRESS` and `front:ADDRESS` open a tab behind or in front, `go:ADDRESS`, `back`, `forward`, `close`,
`find:TEXT`, `next`, `previous`, `preview:ADDRESS` holds a link's card open, `address:TEXT` types the text into the
address box and presses Enter, `tabtip` holds the shown tab's hover card open, `size:0` to `2`, `contents:N` scrolls to
the Nth heading, `home`, `end`, `scroll:Y`, `open:N` flips the Nth part that opens, `perf` writes how long the page
took to draw over the next 60 frames, `save:html` and `save:png` save the page as the menu's *Share* does (below), `savemenu` (or `menu`) opens the bar's menu,
`mapmode:factions` shows the maps in that mode (`roles` and `political`, offered until 6 December 2026, are read as
the mixed; another name does nothing), `mapstep:2` and `mapstep:play` step the page's first map slider or
switch (section 5a), `wait:10` holds the next step ten seconds of real time, `hint:N` shows the Nth "[?]" drawn as if
hovered, `hint:pin:N` clicks it, `hint:all` flips "Show explanations", `frame:full`, `frame:min` and `frame:normal`
leave the window as its title bar's buttons would, `mem` writes the memory held and `mem:full` the same after a full
collection, and `shut:30` shuts the window as its cross does and opens it again thirty seconds of real time later,
writing the memory as it shuts, after a full collection before it opens, and how long its page and then the record's
warming took once open (10 December 2026, *What the window holds while it is shut*, above). With
`--screen=wiki:ADDRESS` and `--screenshot=`, a picture of each. What the
mouse does - a link's Ctrl-click and middle click, the hover that shows a preview, the tabs' crosses - is tried by hand.
The checks of 2 December 2026 that needed the mouse in the window (sections 1 and 5) were run with a change not kept:
the library's backend (`ImGuiGodot/Internal/Input.UpdateMousePos`) given the click script's last point in place of
the real pointer, which in those runs stood off the game's window. Kept, it would let `--click=` reach the window, but
it is a change to the library's own code; `up` and `down` were added to the click script's keys beside it, not kept.

**Saving a page** (asked for on 2026-12-02: "print a wiki page (share png/pdf)"). The bar's **Save** opens a menu of two:

- **Save page (HTML)** writes the page shown as one web page that holds everything it shows (`CWikiHtml`, in the
  interface library, tested in `WikiHtmlTests`), to be opened in any browser, sent, or printed from it to PDF. It looks
  as an encyclopedia's article does - a serif title and section headings over a rule, in the window's look's colours
  (*Its colours*, below) - and holds, in order:
  its title with its flag, the line under it (with the hatnotes the page holds there), the infobox
  floating on the right (its flag, its picture - a counter's symbol cut from its frame as the window cuts it - its bands,
  labels and values, its two sides), the lead, the contents (open, each line leading to its heading; only where the
  window shows one), the sections, the statistics' chapter and its sections, the categories in a box at the foot, and a
  muted line saying the page's address and the game's date it was saved on. A main page is its two columns of boxes. In
  it **everything the window hides is shown**: every fold open (a `<details>` the reader may shut), a capped table's
  every row - in the order the page made them, its total last, not as its reader sorted it - a capped list's and
  timeline's every item. An event's text is behind a `<details>` the reader opens, as in the window - a PDF printed from
  it holds those left shut. Muted words are greyed, bold bold, figures at the right of their columns; in running text
  countries have no flags and a page is coloured as a link the first time it is named, as the window draws it; tables,
  lists and the infobox flag each country. **A link to another page** is coloured as a link and holds its address
  (`wiki://battle/2206`) as its hover text, but leads nowhere: the other pages are not in the file. Pictures are
  embedded as PNGs - each flag once, in the page's style, the infobox's picture, and each frame of a strip of maps
  painted 960 by 640 by the painter (`CWikiMapPainter`, section 5a; not the window's drawing), its overlays an SVG
  over it - and charts are drawn as SVG at 760 wide, as the window draws them, in the look's colours. A mod's page drawn by its script is
  its title, line and lead, and a note that a saved page cannot run the script. Every text of the game's is escaped.
  A gallery (above) is written as an encyclopedia's: a `<ul class="gallery">` of `<li class="gallerybox">` standing
  inline, 12em wide, each line of them centred - inline boxes flow beside the floating infobox line by line and take the
  page's width below it, as the window's rows do, where a flex or grid box would stand narrowed beside the float its
  whole height - each portrait given once in the style as a class, as a flag is, however many boxes show it; the party's
  swatch a coloured square, the pips small circles, a line's longer text its hover text.
  The page's model is all it reads, so it may be saved while hours run. Germany's page of the 1940 save came to 93 KB,
  an encirclement's with its three maps to 84 KB.

  *Its colours* (6 December 2026). The style's first rule, `:root{...}`, gives the page's colours as custom properties
  (`--page`, `--text`, `--link`, `--heading`, `--border`, `--box`, `--band`, `--th`, a front page's box's and its
  featured kind's, a chart's `--grid` and `--base`, and so on) with the browser's `color-scheme`, and the rest of the
  style, the gallery's too, names no colour but those (`CWikiHtmlColours.Root`). The window hands the look it is drawn
  in (`CWikiWindow.SavedColours`): the page's ground, words, muted words, links, headings in colour - the infobox's
  title, bands and labels, a fold's, a subheading, a gallery box's name, a table's total - borders (Classic's white at 35
  per cent, the share of a heading's rule), boxes and bands, the infobox's title on its band where the look draws it so,
  a table's header, stripes and total, a front page's boxes (a featured one marked `box featured`), flag edges (none in
  Dark and Army), and round the page the bar's strip (Classic: the page's own). Classic's page, words and table header
  are the style's, as the window has them. A chart's SVG takes the same: the look's words, muted axis, headings, links
  and boxes, and the window's sides, grid, shades and calendar steps for a light or a dark page - the sides' red, blue,
  green and amber the window's own on every page. With no look given (the savegame tool's `html=`) a page is written in
  the light encyclopedia's colours it had before looks (`CWikiHtmlColours.Encyclopedia`): on white round a light grey,
  boxes `#f8f9fa` under a tan band, its charts' sides darker for white. An infobox's map is as wide as the infobox, not
  the picture's 960 pixels (until 6 December 2026 it spread the infobox across the page).
- **Save picture (PNG)** writes a picture of the window as drawn - the screen's own picture, cut to the window's place
  - two frames after it is asked for, so that the menu has gone from it; a page taller than the window is cut where the
  window cuts it.

**Where each saving goes is asked** (2026-12-05) with the system's own save dialog (`DisplayServer.FileDialogShow`, in
save mode; never Godot's `FileDialog` node), for every saving of the Wiki: the page as HTML, the picture, a card, a table's
CSV, a chart's or a map's PNG and a map video (`CWikiExport.AskWhere`). It is titled for what is saved ("Save the page",
`WIKI_ASK_...`), offers the name below, opens in the folder chosen last in the program's run, else `openhoi_wiki/`
(made first), and lists the file's type - `*.html`, `*.png`, `*.csv`; a video's WebM, and MP4 only where this machine
makes one, the format chosen first (`CWikiFileType`). The path chosen keeps its extension where it is one the dialog
listed, case aside (`war.PNG`, a video's `.mp4` where WebM was picked); any other gets the type picked in the list put
after it, so a name with a dot of its own - `3. Panzer-Division`, `Barbarossa v1.2`, or `war.mkv` for a picture - is not
left without one, as a dialog that does not add the filter's extension would leave it (`CWikiFileType.Chosen`, tested
in `WikiCommandsTests`; until 5 December 2026 any dot after the last separator counted). **What is saved is made first** - the
page's HTML, the window's picture two frames on, a card or a chart painted - and written when the dialog answers, which
is taken on the frame's thread at the next frame (`CWikiExport.TakeAnswers`; the system may answer on another): the
bytes are written and nothing of the game is read then. Cancelled, nothing is written and nothing said. *Copy as card*
asks no dialog (below); only where the clipboard cannot take a picture does it fall back on one. **One dialog at a time**: a saving asked for while one is
open - Share pressed twice, a command while a dialog stands - asks nothing and saves nothing, and the bar says to answer
the open one (`WIKI_SAVE_DIALOG_OPEN`); a dialog shown and unanswered for ten minutes is taken as lost and holds nothing
back, for a system dialog that fails after it was shown may never answer. Where the system has no such dialog
(`DisplayServer.Feature.NativeDialogFile` missing), or it cannot be shown, the file goes straight to `openhoi_wiki/`
under the name offered, as before the dialog; the bar says "Saved <path>" either way. The video's own dialog hides its
File box where the save dialog asks, and its Save (then "Save…") checks the plan, then asks; the film is written to the
path chosen, as every other saving is - a file there, which the save dialog asked about before it was chosen, is taken
away as the making begins (`CWikiVideoPlan.Replacing`; until 6 December 2026 it was given " (2)" whatever the dialog
confirmed). A film named in the File box, where no dialog asks, is still never written over (" (2)",
`CWikiVideoPlan.Free`), and PNG pictures, which go to a folder, are still named in the box. Not looked at in the client
on 5 December 2026: built and tested headless only.

Without the dialog, or where it offers them, files go to **`openhoi_wiki/` below the player's folder** - the mod's own where it has one, as F11's pictures go to
`Screenshots/` there (`screenshots.md`) - named after the page's title, the game's day the page was made on (the tab's,
not today's, where its page has stood since an earlier day) and its address, `Germany 1940-01-01 country-GER.html`,
what a file name may not hold (`<>:"/\|?*`) made `_`, the title a hundred letters at most, the address's id forty
(`CWikiHtml.IdLetters`) - one longer cut there and followed by the first eight hex digits of a SHA-256 of the whole id
(9 December 2026), so that two views of an order of battle whose filters differ only past the cut,
`oob-GER_kind=land&name=Panzer&type=armor_bri-…`, are two files where the second wrote over the first; one page saved again the
same day is written over, and two of one title - the province Berlin and the commander Berlin - are two files
(`CWikiHtml.FileStem`; until 2 December 2026 the title and the date alone, the second written over the first). The bar's message says the whole path saved to, or why it was not (`WIKI_SAVED`, `WIKI_SAVE_FAILED`),
and the log `Wiki page saved: <path>`. `CWikiExport` (`src/Screens`) holds both savings and the window's place (`Frame`, `DrawItems`), the menu being the window's; the window gives
it the page shown and its pictures.

**URL commands** (2026-12-05). Every saving a menu offers can be asked for by an address, `wiki://export/<command>?<parameters>`,
typed into the address box (Enter or Go) or followed as a link on a page - so that a developer can ask a player to paste
one line and send the file back. Exactly the menus' savings, nothing more, and each asks where with the save dialog
above (or saves into `openhoi_wiki/` where there is none), so a link that runs one is safe. **A mod's command** is
run too - a mod may offer a saving - but only through the save dialog. It is one its page's Lua hands over
(`OpenHOI3.Wiki.Open("wiki://export/...")`, 6.3), or a link in a mod's text - an article's, a section it adds to the
Wiki's pages (6.4, 6.5), a story's - clicked or Ctrl-clicked (`CWikiMarkup` marks each link it reads `CWikiRun.ByMod`;
6 December 2026, until then such a link ran as the player's and, with no dialog, wrote into `openhoi_wiki/` or began a
video). Where the system has no save dialog, or it cannot be shown, nothing is written, no video is begun and the game
is not paused, and the bar says why (`WIKI_CMD_MOD_NO_DIALOG`); a video is begun only with the file the dialog gives
(never the File box's, and its dialog is not opened where there is no save dialog), and the squares, which go to the
clipboard with no dialog, are refused. The mark travels with the command to the saving it makes (`CWikiWindow.Show`'s
`byMod`, the link's, the `ByMod` of the command, the card and the picture asked for; `CWikiExport.AskWhere`'s
`dialogOnly`). A command typed into the address box, or a link of the Wiki's own pages, keeps the fallback. One rule
decides, `CWikiCommands.Saving` (tested in `WikiCommandsTests`): *asks* with a dialog; *the folder* without one, the
player's; *the clipboard* for the player's squares; *refused* for a mod's with no dialog, or its squares. **A command's
link says on hover what a click would do here**, by that rule (`CWikiCommands.SavingText`): "it asks where to save, then
saves" (`WIKI_CMD_PREVIEW`); with no dialog, that it saves at once into `openhoi_wiki/`, a video where its File box says
(`WIKI_CMD_PREVIEW_FOLDER`); the squares, that it copies them (`WIKI_CMD_PREVIEW_CLIPBOARD`); a mod's that cannot ask,
that it saves nothing (`WIKI_CMD_PREVIEW_REFUSED`); one that cannot be read, what is wrong with it. The registry, the reading and
what a command names on a page are in the interface library (`CWikiCommands`, `CWikiCommandParts`, tested in
`WikiCommandsTests`); the window runs them (`CWikiWindowCommands`). The parameters are a query's, escaped or not; the page
is written as the Wiki writes addresses, with or without `wiki://`, a past revision after `@` (`page=country/GER@1940-05-10`):

| command | parameters | saves |
| --- | --- | --- |
| `page` | `page`, `as=html` (default) or `png` | the page as a web page; a picture of the window showing it |
| `table` | `page`, `n` or `caption`, `sort`, `desc=0/1` | a table as CSV: the n-th table (from 1, in the page's order: sections, statistics, trivia, foot, a fold's inside where it stands; a gallery is none), or the one of that caption as its file is named ("Battles (2)"); sorted by column `sort` (from 1) as a click on its heading sorts it - `desc=1` down, `0` up, left out the way a first click goes - and that sort shown |
| `chart` | `page`, `n` | the n-th chart that can be drawn, as "as PNG" |
| `map` | `page`, `n`, `step` | the n-th map of the body (an infobox's is not one): a strip's frame `step` (the first where left out), a slider's or a switch's step `step` (the one shown where left out), as "as PNG" |
| `card` | `page`, `style=card` (default), `nopictures` or `squares` | the card; one without pictures; a war's squares, copied to the clipboard as the menu copies them (nothing is saved) |
| `video` | `page` (optional), `region=page/europe/east/mediterranean/asia/pacific/world`, `from`, `to` (`1939-09-01`), `speed` (days a second, 1-60), `fps` (frames a second, 1-120; `video.md`, section 4, *The frames*), `zoom` (the region zoomed about its middle, 50-200 hundredths, 100 left out, `150` or `150%` alike - the percent sign taken as `--video-zoom=` and the dialog take it since 9 December 2026; `video.md`, section 1), `format=webm/mp4`, `shading=mixed/political/factions`, `overlay=numbers/counters/counters-and-numbers/nothing` (`video.md`, section 4, *The choices*; the third the counters with each army's men lettered onto its land, *Lettered*), `preset=quality/normal/low/discord` (an MP4's compression, `video.md`, section 1, *The presets*; `discord` made as `low` where Low's estimate already fits) | a map video, its dialog opened for the page as the menu opens it, what is given set in it, the rest its defaults, then saved as its Save saves; where the rule on the Wiki's intelligence restricts the reader (section 10), its `to` cut to a year before the game's day, and none made, the reason said, where the record is younger than that (`video.md`, section 8) |

Examples: `wiki://export/page?page=country/GER&as=html`, `wiki://export/table?page=country/GER&n=3&sort=2&desc=1`,
`wiki://export/map?page=war/5&n=1&step=3`, `wiki://export/video?region=europe&from=1939-09-01&to=1940-06-25&speed=8&fps=30&format=webm`.
An address is a command when it begins `wiki://export/` (or `export/`): `CWikiAddress.Parse` gives it the kind `Export`,
its id everything after, read before a day is split off. **A command is no page**: the address box shows the page
again, no tab's history keeps it, a Ctrl-click runs it rather than opening a tab, and its link's preview says what it
does. Its page is opened in the tab as a link to it would open it, where it is not the page shown; once that page is made
and has been drawn twice, the window shown and no hours running, the command runs through the menus' own code. A
table, chart or map is found by its place in the page's model, the folds it stands in opened as find opens them, a
slider stepped to the step asked, and taken as it is drawn, as a right click would take it - its sort kept as a click
keeps it; a chart wherever it stands, in sight or not, a tree's whose scrolling strip is out of sight too (until 6
December 2026 such a tree was never taken, and the command gave up after ten seconds); a map's picture then waits for a paused game as the menu's does. **What is wrong is said on the bar, with the
right choices**: an unknown command lists the commands, an unknown parameter the command's, a bad choice the choices, a
number that is none, a day that is none, a missing `page=`, both or neither of `n` and `caption`; and, once the page is
made, "This page has no table 4. Its tables: 1 War, 2 Losses, 3 1941." (charts and maps likewise), a column the table
lacks with its columns, a step past a map's steps, a card on a page with no infobox, squares off a war's page. A page
that is not there says so as the tab would. A command whose page is not shown within thirty seconds, or whose part is
not drawn within ten, is given up and said - the first telling the player to pause the game, for at the top speed hours
run back to back and a command waits for a moment none runs. A table with no rows, which the window does not draw, is
no table here: not counted for `n`, nor numbered for a file's "table 3" (`CWikiTable.Drawn`). Words are `WIKI_CMD_...` keys; each command's and parameter's meaning is
its `WIKI_CMD_<COMMAND>` and `WIKI_CMD_<COMMAND>_<PARAMETER>`. Not looked at in the client on 5 December 2026.

**A table as CSV** (2026-12-05). A right click anywhere on a table - on a link in it too, which has no right click of its
own - opens a menu of *Share* ▸ *as CSV* (`CWikiWindow.DrawTableMenu`), which writes the table as the window shows it
into the same folder, the same way: its headings first, its rows in the reader's sort, every row the model holds - those
behind "Show all" too - its totals last, each cell its words alone (a link's words, a flag-only country's name, a figure
as printed, "1,234"), quoted as RFC 4180 has it, UTF-8 after a byte-order mark and lines ended CR LF (`CWikiTableCsv`,
tested in `WikiTableCsvTests`). The mark is there for Excel, which reads a file without one in the system's code page -
the en dash of an empty cell coming out "â€“", Brašov "BraÅ¡ov"; LibreOffice takes it too (`CWikiTableCsv.Bytes`; none
before 5 December 2026). Words that begin as a formula does - `=`, `+`, `-`, `@`, a tab or a carriage return - get an
apostrophe before them, so that a unit's name typed as `=HYPERLINK(...)`, by this player or another machine's, opens as
words; a figure as printed - a sign, digits grouped in threes by commas or not, a decimal part, a per cent sign: "-20",
"-1,234", "+3.5", "-12%" - is left as it is, a number to the spreadsheet (`CWikiTableCsv.IsFigure`). The file is the page's name and " - " and the table's caption, `Germany 1940-01-01 country-GER -
Battles.csv`: the subheading over it, else its fold's label, else its section's heading, else "table 3" by its place on
the page, a caption two tables share given each one's place, "Battles (2)". A gallery is no table here.

**A chart or a map as a picture** (2026-12-05). A right click on a chart, or on a map in the page's body - a strip's
frame, a row's, a slider's or a switch's at the step shown - opens *Share* ▸ *as PNG*, which paints it off the screen as
a card is (below), at twice the normal text size and in the window's look and page colour: a chart alone; a map with its
caption and legend under it (a slider's caption, over it on the page, goes under it too), drawn anew at that size by the
renderer, so it waits while hours run and is given up after ten seconds of real time (`WIKI_PICTURE_MAP_WAITS`; until
5 December 2026 600 frames, whatever they took). An infobox's map has
no such menu: a right click there offers the card. Saved into the same folder, named after the page as above, then the
heading it stands under - the nearest subheading, a fold's label, else its section's; "chart" or "map" under none - and
the step or the frame's place where there are several: `Germany 1940-05-10 country-GER - Territory 2.png`
(`CWikiPictureName`, `CWikiWindow.MakeSharedPicture`).

**A video** (2026-12-04). *Share*'s last item, *Save map video…*, makes a film of the war into the same folder:
its dialog filled for the page - a campaign's or a war's own area and days, else Europe over the whole playthrough -
and a region over any days chosen there, the game paused while it is made (`video.md`, section 8).

**Cards and squares** (proposed here, 2026-12-04). Under the
two savings *Share* offers three more, and a right click on the infobox opens a menu of the same three
(`CWikiWindow.DrawShareItems`, `DrawCardMenu`):

- **Copy as card** - a picture of the page's infobox as the window draws it (its title, flag, portrait, event picture or
  counter, its rows and bands), its kind muted above it, the lead's first sentence under it and a footer, the page's
  address and the game's day the page was made on (`wiki://war/5 · 1 January 1940`, `CWikiCard.Footer`), on the
  page's ground in the window's look and in its page's colours (section 5, *Themes*; until 6 December 2026 in
  Classic's whatever the look). Only a page with an infobox has one (`CWikiCard.Has`); the item is greyed on another, and while the
  page is being made. **A card says only what its page says**: it is the page's own infobox and sentence, drawn from the
  page's model, nothing worked out for it. The sentence (`CWikiCard.LeadSentence`) is the lead's runs to the first stop,
  question or exclamation mark followed by a space and a capital, or by the lead's end - cut only in a plain run, so a
  name's stop ("12. Panzer-Division", "St. Vith", a link or the bold title) never ends it; the whole lead where none does.
  - *Drawn off the screen by the window's own code* (`CWikiCardPainter`): after the window's frame, a Dear ImGui context
    of the card's own is made, the window's look copied into it and its sizes doubled, with an atlas of its own - the
    window's typefaces at twice the normal text size (`CImGuiTypeface.CardAtlas`), laid out as the library's so the
    window's fonts are found in it - and the window's infobox and runs (`DrawInfobox`, `DrawRuns`) are run in it, the
    window's measure (`Em`) at 2, for three frames, a child sized to its contents needing a frame or two to know them.
    Its draw lists are then drawn by the rendering server, as the library's canvas renderer draws the screen's, into a
    viewport of the card's size off the screen, 800 pixels across and as high as it is (at most 8,000), and that picture
    is taken two frames later. The window's context is current again before any of it is drawn; nothing of the window's
    frame changes, and find's marks and the infobox's right click are the window's alone (`_carding`). Not a picture of
    the window: a card is the same whatever the window's size, place or text size.
  - *Its map*: an infobox's map (`CWikiPage.InfoboxMap`, section 5a) is drawn on the card as the window draws it, by the
    window's renderer, but as a picture of its own at the card's size (keyed by the card and the scene, so the window's
    is not drawn again under it). The renderer draws a picture only while no hours run and one a frame, so a card with a
    map is tried again each frame until its picture has been drawn and has stood two frames - the viewport it is drawn
    into renders on the frame after - and only then painted (`CWikiCardPainter.Paint` answering null meanwhile). Where it
    is not drawn within three seconds of real time - no map to draw it from, or hours run all the while - the card is painted without
    it, as one without pictures is.
  - *It reads nothing of the game*: the page's model and the pictures the window draws, so it may be made while hours
    run, as a saved web page may.
  - *Where it goes*: *Copy as card* puts it on the clipboard with no dialog (6 December 2026; until then it was saved
    first, and with the save dialog of the 5th the copy asked where to save): the PNG written to a file of its own in the
    system's temporary folder (`openhoi3-wiki-card.png`, written over each time) and handed to the clipboard's tool
    (`CWikiExport.CopyCard`). Where the clipboard cannot take it, it is saved where the save dialog says instead.
    *Save the card…* - and the `export/card` command - saves it as a PNG where the save dialog says (above; beside the
    pages saved without one), offered the page's name with " card" after
    (`Germany 1940-01-01 country-GER card.png`), " card (no pictures)" for one without pictures, so the two do not
    write over each other (a card made again the same day is written over). The clipboard: **Godot 4.7 cannot put a picture on the clipboard on any system** - `DisplayServer`
    reads one (`ClipboardGetImage`) but writes only text - so on Linux the PNG is handed to `wl-copy` under Wayland or
    `xclip` under X11, whichever is installed (`CWikiExport.CopyPicture`); on Windows and macOS, and on Linux without
    them, Copy falls back on saving. The bar says which: "Card copied to the clipboard" (`WIKI_CARD_COPIED`), or
    "Card saved as … (the game cannot put a picture on this system's clipboard)" (`WIKI_CARD_SAVED_UNCOPIED`); a card
    saved by *Save the card…* is "Card saved as …" (`WIKI_CARD_SAVED`). Checked on Linux under X11 with `xclip`.
    Either tool leaves a copy of itself behind to serve the clipboard until something else takes it, and that copy holds
    every descriptor it was born with. Neither .NET's `Process` nor Godot's `OS.CreateProcess` closes what the game was
    started holding, so the first card copied held a lock its runs were started under with `flock` for as long as the
    copy lived, and every other run waited on it (found on 2026-12-04). So before either tool is started, each of the
    game's descriptors past the standard three is marked to close on a program's start (`CWikiExport.CloseOnExec`,
    `fcntl` over `/proc/self/fd`; nothing is started where one cannot be), and the tool's input and output are pipes of its
    own; a script that holds a lock over the client should still take it with `flock -o`.
  - *Pictures*: the install's pictures - flags, portraits, event pictures, counters - end up only in the player's own
    picture, as in a screenshot; nothing is shipped. **Cards without pictures**, a choice in both menus kept for the
    program's run as the text's size is, paints a card with none: a country is named where its flag would be, as a
    narrow column names one whose flag did not load, and the infobox's map - drawn from the install's map - is left out.
- **Copy the war in squares** - on a war's page only: a plain text to paste anywhere, one square a month and a line a
  year, the shape of a war without what happened in it, for players who began from the same start to set side by side
  (`CWikiWarSquares`, made with the page - `CWikiPage.Squares` - so copying it reads nothing of the game). Its hover
  shows the text whole. Seen by one side: the side the player's country was on at the page's hour (as of a past day,
  that day), kept after it left (`SideAt`) - one that changed sides is seen from the side it was on then - else the
  side that began it (a game watched, or a war the player has no part in). Until 4 December 2026 it was the side the
  player joined last. A war whose battles were counted in another says so in place of its battles ("Its battles counted
  in the War of German Aggression"; section 4). In BlackICE's 1952 game, Italy playing, war 5's squares are the Allies'
  ("23,395 battles · The Allies' side lost 15,551,002 men in land battles"), as of 1 January 1945 the Axis' ("12,404
  battles · The Axis' side lost 11,837,370 men in land battles"). **A month's square**: 🟩 where more provinces passed to that
  side from the other than from it to the other in the month, 🟥 where fewer, ⬜ where as many or none - a province's
  controller changing (`province_controller`) between two countries each of a side, each in a span it was in the war,
  the rule the war's page counts the ground fought over by (*How the war turned*). The months run from the war's first
  to its end, or today - a month only just begun, less than a day of it, has none yet; a war under way as the record
  began runs from the month the record first saw a country join it, before which nothing could pass between the sides,
  and its second line says so. Under the grid **two figures its page's infobox states**: its battles, and the men the
  side lost in land battles - left out where none - each counted by the page's own calls; then the rule. The vanilla game
  to 1940, as Germany:

      War of German Aggression, in squares
      Since the start; the squares from September 1939, when the record first saw a country join it
      1939 🟩🟩🟩🟩
      579 battles · Germany's side lost 36,376 men in land battles
      A square a month: 🟩 more provinces passed to Germany's side from the other side than from it, 🟥 fewer, ⬜ as many or none.

`OpenHOI3.SaveCheck wiki` writes a page's card sentence, `[card: …]`, and a war's squares, `[squares]`, after its
categories. `--wikitry=` takes `card` (and `card:bare`, with no pictures), `cardmenu` (the infobox's menu) and `squares`.
Tested in `WikiCardTests`.

## 5a. A map scene

**Ours**, proposed here on 3 December 2026: the Wiki's maps are to grow - drawn sharp at the screen's resolution,
later mirroring the game's own map, with arrows, counters and figures over them, and one day a campaign played as a
video - so **what a map says is kept apart from how it is drawn**. A page builds a **scene** of plain data in
`lib/OpenHOI3.Interface/Wiki/Maps/`, tested as data; a renderer in `src/` draws it. An encirclement's strip is the first
built on it, and looks as it did (section 7). What follows is what is built and what the next step needs; the rest is
the *Later* list at the end.

**The scene** (`CWikiMapScene`): the view (`CWikiMapView`, section 4: map pixels, y counting north), the layers drawn
under every moment, the **moments** it steps through (`CWikiMapMoment`: the hour it shows, its caption, its own layers),
and the legend, a shade and a label each. A moment is drawn as the scene's layers and then its own, bottom first
(`LayersOf`). Three moments shown one under another are a **strip** (`CWikiMapStrip.Of`: a frame a moment, captioned
with it; the legend's role shades); the same scene stepped through by a slider is the unit's map, and a moment an hour
would be a video's frames. The words on a scene - captions, labels, the legend - are the page's, through `w.Text`; a
renderer words nothing.

**The layers**, each a `CWikiMapLayer`. Places are whole map pixels, as the view is; nothing in them is a figure of the
game's to be rounded:
- **Fills** (`CWikiMapFills`): a shade for each province (`CWikiMapShade`) - a role's (`EWikiMapRole`: what the province
  is to the page - a side's land, others', the sea, or the page's subject, a pocket's `Encircled`), whose colour the
  renderer chooses (`CWikiMapPainter.Colour`, and the mode), or a colour of the page's own (three bytes). A later layer's shade of a
  province stands over an earlier one's; a province no layer names is sea where it is no province (id 0), else others'
  land.
- **Borders** (`CWikiMapBorders`): the lines between provinces - who holds each land province and on which side, the pairs **stressed**
  (a front; `Stress(a, b)` in either order) and whether provinces of one shade and holder are parted by a line at all
  (`ProvinceLines`). Where one province meets another: no line between two seas; a strong line where their shades differ,
  their holders differ or the pair is stressed; else a thin one where province lines are on. A scene with no borders
  layer draws no lines. Two layers' holders and stressed pairs are taken together.
- **Paths** (`CWikiMapItems<CWikiMapPath>`): points in order - a unit's road - a shade, and faint for the part gone by.
- **Arrows** (`CWikiMapItems<CWikiMapArrow>`): from a point to another, a style - an advance, a retreat, an attack across
  a line (`EWikiMapArrowStyle`) - and a shade.
- **Markers** (`CWikiMapItems<CWikiMapMarker>`): at a point, the unit type whose counter sprite is drawn, as the game's
  map chooses one (`CCounterText.TypeKey`; the record's `CWikiRecord.CounterTypeNow`), or none for a plain mark; a shade,
  its side's; its **size mark** (`Size`, 0 a division of one brigade to 5 a theatre, as `CCounterText.Size`); and the words
  under it, a strength or a name, already written. Markers at one point and of one shade are a **stack**, drawn in their
  order, the first at the bottom; **a stack's words are its top marker's**, as only the top counter of the game's stacks
  carries its figures - a page that sums a stack writes the sum on its last.
- **Labels** (`CWikiMapItems<CWikiMapLabel>`): words centred on a point - "3,137,624" over a side's land - the height of
  a capital letter in map pixels (0: the window's text), and an **angle**, in degrees counter-clockwise, for the labels
  laid along a front a video wants; a renderer that cannot turn text writes it level.
- A **point** (`CWikiMapPoint`) is a map pixel and the province it stands for, 0 for none; a province's own is where
  its units stand on the game's map (`CMap.Positions`), worked out as the scene is built, so that a renderer needs no
  map to place it.
- **Changes** (`CWikiMapChanges`, built 4 December 2026): the land keyed by time - each a province's shade, holder and
  side from an hour (`CWikiMapChange`), in hour order - laid over the fills and borders under it, so that one layer
  serves every moment of a slider where a layer a moment would hold the whole land thousands of times. The colouring
  applies them in order, a later one of a province over an earlier one.

**Keyed by time** (built 4 December 2026, for the unit's slider and a video after it). An item may stand for a time: a
path's points each with its hour (`CWikiMapPath.Hours`), a marker from an hour up to another (`From`, `To`, the second
not included), the land's changes each at its hour. **A moment shows what is keyed by time cut at its hour**: the
changes made at or before it, each timed path through its points of then, the timed markers standing then. The cut is
made by `CWikiMapScene.LayersOf(moment)` (`CWikiMapTime`), which every renderer already reads a moment's layers through,
so a renderer draws a slider's moment as it draws any other and needs nothing more; a layer with nothing keyed by time is
itself, so the scenes before cost nothing more. A changes layer cut shares its items with the whole (a count of them
applied, found by halving), so a moment's colouring costs its applied changes and no copy; a timed path cut is a copy of
its points so far, a timed marker layer cut a copy of the markers standing. Arrows and labels are not keyed by time yet.
A marker may also name the page it stands for (`Link`: a battle's, a province's for several there, a unit's), for a
renderer that opens it on a click.

**Where a page puts a map** (built 4 December 2026; how the window draws each, below):
- **In the infobox** (`CWikiPage.InfoboxMap`): a scene of one moment, drawn at the infobox's width under its picture or
  flag, the moment's caption under it, its legend after - an encyclopedia's location map, or a battle's picture. Set by
  the unit's, the commander's, the province's, the country's and the war's pages.
- **A slider** (`CWikiBlock.MapSlider`): a scene whose moments are drawn one at a time, a slider choosing which, its
  caption over it - a unit's service, a step at each change of its province.
- **A strip** (`CWikiBlock.MapStrip`, as before): a country's land at its largest and today, a war's fronts. Since 4
  December 2026 a strip says how the window lays it out (`CWikiMapStrip.Layout`, `EWikiMapLayout`), **one picture a
  section** where its moments are one place changing (below, *How the window draws them*): a war's fronts and a
  campaign's course **a slider**, a country's territory **a switch** between its two moments, an encirclement's stages
  **a row** of small ones; a strip of no layout named a column, as before. A moment stepped through by name carries a
  short one (`CWikiMapMoment.Name`: "At its start", "Most land held by the Axis" (a side no faction names, "Finland's side at its largest"), "As it stands"; "At its largest",
  "Today" or "Its last land"; "As it opened", the middle moment's date ("1 Feb 1945", `WIKI_CAMPAIGN_MAP_STEP_ON`
  "$DATE$", since 6 December 2026, where `WIKI_CAMPAIGN_MAP_STEP_MOST` "With the most men" was), "As it ended" or "As it
  stands"). **A saved page
  shows every frame whatever the layout**, as an encyclopedia's gallery - two a row, three for three - so that nothing
  of the window's slider is lost on export; a frame alone stays a large picture.

**What a scene carries for its modes.** A map is drawn in one of several **modes** (`EWikiMapMode`), chosen when it is
drawn and never when its page is built: a page does not know which is shown, so every scene carries what each mode needs.
For each province in view, a moment says its **role** (its shade in the fills), its **holder** - who controlled it at the
moment's hour - and its holder's **side** (the borders' `Holders` and `Sides`, a side numbered from 1, 0 none); the scene
says what the sides are (`Sides`, a shade and a label each - an encirclement's encircler's first, the trapped country's
second) and each holder's **colour** (`Countries`): the country's colour as the game's political map colours its land
(`CCountry.Color`; `CPoliticalMapColours`), taken as the page is built so that a renderer reads no game. The political
map halves a colour where the player knows the province below intelligence 2; a page tells of what was, so the Wiki's
does not.

**The modes** (`CWikiMapColouring`, the one place both renderers take a province's colour and a line from).
**Three are offered, mixed, political and factions** (`CWikiMapColouring.Offered`), the mixed first and the
window's until the reader chooses. On 6 December 2026 the roles' and the political modes left the switch, the notes'
`{{map|...|mode}}` template (section 8.1), `--wikitry=mapmode:` and the SaveCheck tool's `maps=`; **the political came
back on 8 December 2026**, its button `WIKI_MAP_MODE_POLITICAL(_TIP)` ("Political", "Each province in the colour of the
country that held it.") between the two, and the template's and `mapmode:`'s `political` the political again, not the
mixed. The roles' key `WIKI_MAP_MODE_ROLES(_TIP)` stays gone, and the template and `mapmode:` read `roles` as the
mixed (`CWikiMapColouring.Named`), so a note written before still draws; `maps=` takes the offered names alone.
`EWikiMapMode` is `Mixed, Factions, Political`; a country's own map names the political, with no switch over it. The
roles' value is gone: a colouring with no mode (`CWikiMapColouring.Of(..., mode: null)`) colours by the
shades alone - what a frame of roles alone and the painter's overloads with no mode paint, and what the tools count
roles by. Nothing in a scene served the two modes alone - the mixed reads both the roles' shades and the holders'
colours - so a scene is built as before; what went is the switch's extra drawings of every map, and `maps=` paints
three modes where it painted four (two from 6 to 8 December 2026).
- **Roles** (by the shades alone, no longer a mode offered) - the encirclement's look: each province its role's shade - the sea near black, others'
  land light grey, the trapped side's a little darker, the encircler's dark, the page's subject (the pocket) red.
- **Political** (offered again from 8 December 2026; a country's own map's alone from 6 December) - each land province its holder's colour; land of
  no holder, or of a holder with no country, the political map's grey (0x99); the sea its shade.
- **Mixed** - the window's default (decided 2026-12-04: it reads best at first sight) - the political map with the page's
  roles over it, by one rule: a shade that is no side's and not others' -
  the page's **subject**, a pocket - keeps its role's colour, as do the sea and a colour of the page's own; land of a
  side's role takes its holder's colour **faded 0.4** of the way toward the others' light grey, and land of others' role
  its holder's colour **faded 0.75**. So the subject stands out whatever a holder's colour - a pocket of red in British
  pink is still plain - the sides' countries are told apart, and the land of neither side is pale.
- **The lines do not hang on the mode**: strong where two provinces' shades differ, their holders differ or the pair is
  stressed; thin between provinces of one shade and holder where province lines are on; none between two seas. So the
  pocket's edge is drawn in the political mode too, though one country holds both sides of it.
- **The legend** shows what the mode draws (`LegendIn`): every entry in the roles' mode, none in the political (the
  countries' names on the map come later), in the mixed only the shades kept - the pocket; in the factions' mode the
  scene's sides in their shades, then the land of no side in the paper it fades toward, then the shades kept.
- **A new mode** is a value at the end of `EWikiMapMode` and a case in `CWikiMapColouring.Colour` (and `InLegend`); the
  first wanted next is **sides**, each side its faction's colour (Axis grey, Allies blue, Comintern red) for the video
  (below), from the scene's `Sides` and each province's side.
- **Factions** (built 4 December 2026 for the video, `video.md`, section 4): land of a side its side's shade
  (`CWikiMapScene.Sides`) with 0.18 of its holder's colour through it; land of no side its holder's colour faded 0.72
  toward a light paper; the page's subject - a pocket - and a colour of the page's own keep their shades, as in the mixed
  mode. **Among the window's buttons since 4 December 2026** (*Factions*), so that the campaign maps
  look like the video: a campaign's and a war's scenes give their two sides their factions' colours
  (`CWikiMapFactions`, below) - in this mode a side one clear colour, the land of neither pale, the sea dark blue, the
  front a dark line - with the video's tint and fade (0.05 and 0.86); a scene whose sides are roles' shades (a unit's, a
  pocket's) is drawn in its greys. Until 6 December 2026 those two scenes **preferred** the mode
  (`CWikiMapScene.Prefers`, gone), so that they opened in it; they open in the mixed like every other map.
- **A side's faction colour** (`CWikiMapFactions.Of`): its leading country's side as the video works it out
  (`CWikiVideoSides`, `video.md`, section 3) - its faction's, or for one in no faction at war the faction most of its
  fellows are in, else the others' at war amber - at the scene's last moment, else its first (a country annexed by a
  war's end stands on none then). Two sides of one colour - two of the Axis at war, or neither in a faction - are told
  apart, the second taking the first of amber, the Allies' blue, the Comintern's red, the Axis grey, green, purple not
  taken. A colour, not a figure.
- **A scene's own mode** (`CWikiMapScene.Mode`): where a page shows a map with no buttons to choose by - an infobox's - it
  is drawn in the mode its scene names, a battle's mixed; a scene naming none is drawn in the window's choice.
- **No scene asks for a mode first** (since 6 December 2026): a map with buttons, or in an infobox naming no mode of
  its own, is drawn in the mixed mode until the reader chooses one; once a button is pressed (or
  `--wikitry=mapmode:`), every map of the window is drawn in the reader's choice. From 4 to 6 December a scene's
  preferred mode (`CWikiMapScene.Prefers`) drew a campaign's and a war's in the factions' first.

**The renderer's contract.** A renderer draws the kinds of layer it knows, in order, and **skips any other**: a page may
add a layer of a new kind before every renderer draws it, and a page that has none is drawn as before. It reads the scene
and the map alone, never the game; the scene is built with its page, as every page is. Nothing in a renderer is a pocket's
or any other page's: the fills and borders go through the colouring, the overlays are drawn by kind. There are two:
- **The painted picture** (`CWikiMapPainter`), of fills and borders alone: a moment painted to RGBA bytes at a fixed size,
  the province raster sampled nearest-neighbour, a line darkening the pixel on its western or northern side to 0.55 of its
  colour (strong) or 0.8 (thin). It is the saved page's picture (`CWikiHtml.MapWidth` by `MapHeight`, in the scene's own
  mode where it names one, else - since 6 December 2026 - the mixed, keyed with the mixed mode's legend
  (`CWikiHtml.MapStrip`: the scene's `LegendIn` in the strip's, the scene's or the mixed mode), an infobox's map
  likewise; until then by role), the tests', and the SaveCheck tool's: `wiki ... maps=FOLDER` writes every
  frame of a page's maps in each mode offered (or the one a map names) as PNGs, and `html=FOLDER` saves each page as the menu's *Share* does. A frame of roles
  alone, with no moment (a strip made before scenes), is painted as the layers its roles stand for
  (`CWikiMapPainter.Layers`), the same picture, in every mode - no page builds one any more, every strip being a
  scene's, but the painter, the window's fallback and the pocket tests still carry them (`CWikiMapFrame.Roles`,
  `Controllers`). The tool writes an infobox's map too, and a slider's first,
  quarter, middle and last moments (`unit-4067-infobox-1-mixed.png`, `unit-4067-slider-11-factions.png`), each with its
  overlays **sketched** over it (`CWikiMapSketch`: paths as lines two pixels wide, faint ones at 45%, a counter a filled
  square of its plate's shade, a mark a dot, edged near black, stacked upward; no words) - a sketch to see where a
  scene's items stand, not the window's drawing; and it writes how long the page's scenes took to build. **On a saved
  page the overlays are an SVG** of the picture's size laid over it (`CWikiMapSvg`): the arrows the window's shapes
  (`CWikiMapShapes`), each counter a plate in its side's shade with no sprite - a page carries none of the install's
  pictures - fanned as the window fans them with the stack's words under it, a mark a dot, the labels white edged dark,
  their capitals their height in map pixels; a counter at most a sixteenth of the picture's width high. A frame with no
  overlays is the picture alone, as before.
- **The window's renderer** (`src/Screens/CWikiMapRenderer`, `CWikiMapMirror`, `CWikiMapCanvas`, `CWikiMapOverlay`),
  below.

**The window's maps** are drawn as the game's own map is drawn. The first version, a shader over the
province ids, was still pixelated and unlike the game's map, and its interactivity was not needed (4 December 2026). So:
- **Through the map's surface** (`CWikiMapMirror`, built the same day; *ours*). A frame is an off-screen view of the
  game's map surface (`CMapMirror`, `docs/mechanics/mapdraw.md`, section 7): the install's own land, beaches, rivers,
  land borders, sea, surf and sea zones' borders, through the install's own effect files, from the meshes and textures
  the game's map already holds - nothing of the map is loaded twice - at the size of its block on the screen, a camera
  of its own aimed at the scene's view. What it draws is what the game's map draws at that height in the political
  style: General near and General_Low far, the land borders under the cutoff with the border picture of the height,
  the sea's near or far technique (or the simple one where the player's `simpleWater` says so). Its province colour
  lookups, its border lookup and its fog are its own, so the **game's map never changes for the Wiki**, and its colours
  are the scene's, never the game's now: a pocket's frame is a past date.
  - **The modes are the lookups' colours**: each land province its colour in the mode as the colouring gives it
    (`CWikiMapColouring`, above) at full alpha, the political style's way of writing a colour (mapdraw.md, 5.1) - roles
    their shades, the political mode the holder's colour then, the mixed mode the one rule above; no stripes, the
    second lookup the first (a scene holds who controlled a province, not who owned it). **The sea is the game's water**
    in every mode, its provinces given the political map's colour for nobody's (0x99 in every byte), which the water's
    own shader draws over: so the roles' near-black sea is the painted picture's and the flat fallback's alone.
  - **The lines are the map's own** - a province's grey line and a country's red dashes, at the art's width for the
    height - chosen by the colouring's rule: a country's line where it draws a strong one (shades or holders differ, or
    the pair is stressed), a province's elsewhere, the coast as the game's. So the pocket's edge is a country's line in
    every mode, as in the political mode before. Where province lines are off (`ProvinceLines`) they are drawn anyway:
    the border lookup has no "none" for two land provinces. The junctions are worked out by the game's passes on a copy
    of the corners as read from the map cache, a holder being a shade and a holder together; once a moment, the lines
    being the same in every mode.
  - **Unfogged**: every province known well, as a page tells of what was (the fog a white texel; the political colours
    not halved below intelligence 2, as the game's are).
  - **Not drawn**: the trees (the terrain and weather modes' alone), the province and country names, the counters, the
    selection and anything else the 2D layers draw over the game's map.
  - **Framing** is fixed: the scene's view fills the block's height, or its width where that is the less, its middle in
    the block's middle - the camera's height the view's height over 0.828, as the game's map's (mapdraw.md, section 3),
    so a view of more than some 414 map pixels from north to south is the far view, its land borders not drawn. The
    pan, zoom, drag and double click of the first version are gone (as above).
- **Flat, where there is no surface**: a mod whose map has no quad cache, whose game's map is drawn flat
  (`PoliticalMap.gdshader`), has its Wiki's maps drawn flat too (`CWikiMapCanvas`): one rectangle in an off-screen view
  the block's size, drawn by `WikiMap.gdshader` from the scene's view cut from the province raster (`CWikiMapRaster`, a
  texel a map pixel, north at the top, cut once a view - below, *The province raster*), the lines between each texel and its eastern and southern
  neighbour as the colouring gives them (once a moment), and a palette of each province's colour (once a moment and
  mode); a line 1.8 screen pixels strong and 1 thin, never more than a map pixel, leaving the colour under it 0.55 and 0.8
  of itself, as the picture's do. The provinces' edges are the raster's steps there.
- **In the factions' mode, as the video** (4 December 2026; `CWikiMapRenderer.Wash`): the far map's paper leaves a
  side's colour half lost at a continent's size - the washed-out grey-pink of the first campaign maps - so a frame
  through the surface drawn in the factions' mode is given the video's **wash** (each land province its colour in the
  mode at 0.88, the sea a muted dark blue at 0.78, `CWikiMapWash`'s; a video's own since 8 December 2026 draws the
  game's near map instead, `video.md`, section 4) and its **lines** (`CWikiVideoFronts.Show` with
  the colouring): the front - a pair the colouring stresses (`CWikiMapColouring.Stressed`), or the edge of a shade the mode
  keeps, a pocket's - dark on a light edge, each country's border thin, along the raster's edges as the view cuts them,
  smoothed as a video's are since 8 December 2026 (`CWikiVideoChains`);
  their widths for a picture 600 high, a page's map being smaller than a film. In any other mode, or drawn flat,
  neither. **The wash is filled at the picture's own size** (`CWikiMapWash`, `CWikiMapWashFill`; 4 December 2026), each
  pixel the mean of four samples of the view's texels it covers, weighted by their alpha, a sample off the view adding
  nothing - not a texel a map pixel as a video's: a world's view is 3,240 by 2,160 map pixels in a block of some 900 by
  600, and the 28 MB picture it was, shrunk four times over into a texture with no mipmaps, cost 11 to 12 ms a moment and
  stepped at the coasts anyway. A close view - a campaign's 260 map pixels in 915 - is filled a texel a map pixel as
  before and stretched smoothly, which at the picture's size would step a map pixel at a time. It is let go with the
  view's meshes once the picture stands (below).
- **Over the land**, either way, the **overlays** (`CWikiMapOverlay`), drawn **into the frame's own off-screen view** with
  the land - a node of canvas items in it, made again as the frame is - so that they are in the picture the window shows,
  sharp at its size, and in a picture of the window (*Share*'s PNG); since 4 December 2026, when the first were
  drawn (before, on ImGui's draw list, they had never been seen: no page made any). Under the counters the **paths**, a
  line in their shade edged dark (faint at 45%), and the **arrows**: a shaft narrow at its tail and full at its neck, then
  a head, one outline in its side's colour edged dark with a soft shadow under it (`CWikiMapShapes.Arrow`) - an advance
  broader, a retreat narrower with its shaft in dashes - kept clear of the stacks at its two ends (half a counter from its
  tail's, three quarters from its tip's). Then the **counters**, **the game's own as the map draws them**: the map's far
  counter (`unit_counter`; the near one where there is no far one) through `counter.fx` (`CCounterKind.Material` with a
  colour, a unit type and a size, no mark and no ring; `mapunits.md`, section 2) - the plate in the marker's shade, the
  unit type's `GFX_small_counter_` picture and its size mark - each on a thin dark edge; a stack's top four fanned up and
  west a fifth of a counter each, about its point. A counter is nine map pixels high at the frame's scale, but no more than
  half the way to the nearest other stack, and between 13 and 24 of the window's units (`CWikiMapShapes.CounterHeight`).
  Where the map draws no counters, a plate of the shade with the type's `GFX_counter_` sprite on it; a plain mark, a dot.
  Over all, a **stack's words** under its bottom counter, white on a dark box, at 0.62 of a counter's height; and the
  **labels**, Liberation Sans Bold, white edged broad in dark with a shadow, centred on their point - their capitals their
  height **in map pixels** (0: 15 of the window's units), turned by their angle. A scene with none, as a pocket's, draws
  none.
- **When it is drawn.** Shown through the library's image (`Widgets.Image`, its `ViewportTexture`), a frame is drawn
  again only when what it shows changes - its size, the moment, the mode - and **only while no hours run**
  (`CSession.GameBusy`, section 5): while they do, a frame shows its last picture as it stands, and a frame never drawn
  before shows an empty block until they stop. It reads the scene, the map and the surface, never the game; the
  surface's meshes and materials are the main thread's alone, which the hours' worker never touches. **One frame is drawn
  anew a frame of the game**, the others waiting their turn, and only a frame in sight. A view of the surface waits, the
  first time, for its copy of the corners, made on a thread of its own (some 0.1 s). A surface given back - a game left -
  lets its views go, and a frame shown again is made through the new one. `--screenshot=` waits for the frames in sight
  to be drawn.
- **How long a picture is kept** (4 December 2026; until then one not shown for 600 frames - three or four seconds at the
  window's rate - was let go and made again as it came back into sight, a freeze of a third of a second for each world
  map scrolled back to). **A picture is kept for as long as its page is the one shown**, in sight or not
  (`CWikiMapRenderer.Keep`, told by the window each frame which page it shows and which its tabs hold); **a page left**
  - another page in its tab, its tab closed - **lets its pictures go**; the pages of the other tabs, and the shown one
  while the window is shut, keep theirs within **256 MB** (`KeptBytes`, each picture's size as its picture, depth and
  lookups, and its meshes while it holds them; and with the first of them to show a view, that view's raster and edges -
  four bytes a texel, 28 MB for a world war's 3240 by 2160 - counted once however many pictures share it, and not at all
  where the page shown or a loose picture keeps the view anyway, as from 4 December 2026, when ten tabs of world wars
  held some 280 MB of rasters the bound did not see), the most lately shown first. A picture of no page - a card's, a note's
  preview - is let go ten seconds after it was last shown, as before.
- **Stripped once drawn** (4 December 2026): two seconds after a picture through the surface was last drawn, its meshes
  and materials are let go (`CMapMirror.Strip`) and its wash's picture with them, its own picture, lookups and view kept -
  the view draws nothing again until asked, so the picture stands. A view of a whole world held some 10,000 objects and
  5,000 nodes, 100 MB of the engine's memory, for a picture that only stands. Drawn again - another moment, mode or size
  - it is aimed again, a tenth to a fifth of a second for a world's view; so a slider's or a switch's one picture, which a
  reader steps through, is stripped twenty seconds after its last step, not two, time to read a caption and step on.
- **The province raster** a view is cut to (`CWikiMapRaster`, for the flat pictures, the wash and the lines) **is cut
  once a view**, not once a scene - a war's infobox and its fronts are two scenes of one view - **on a thread of its
  own**, from the map alone, which never changes, as is the edges' list after it; a picture that needs them waits,
  shown empty or as it was, until they are cut, and they are let go as the last picture showing the view goes - or, for
  a view asked for whose picture was never made, ten seconds after it was last asked for. The provinces in it
  are marked by id in an array rather than kept in a sorted set: a world's seven million texels took the set a third of a
  second.
- **The surface's uniforms** are read once a shader (`CMapSurface.MirrorUniforms`), and the view's camera, the lookups'
  and the border pictures' ids once an aim, not once a mesh: asking the engine for a shader's list of uniforms for each of
  a world's thousands of meshes was most of an aim.
- **The mode** is chosen by three buttons over a map's frames - *Mixed*, *Political* and *Factions* (four until 6
  December 2026, with *Roles*; two from 6 to 8 December, without *Political*) - and holds for every map in the window for as long as it lasts (not a setting kept between
  games); until one is pressed, a map is drawn in the mixed, and its button is the one marked.
  `--wikitry=mapmode:factions` does the same as a press, for a picture (section 5).
- **What it costs** (measured 4 December 2026, the debug build, the vanilla 1940 save's Kassala pocket, a 453 by 302 view
  in blocks of 868 by 579 pixels, the camera at height 365): a frame's first drawing some 40 ms on the main thread - its
  camera aimed and 200 meshes taken, 15 ms; its colours and land borders, 25 ms, nearly all the junctions' passes over
  the map's 139,085 corners - and the very first 90 to 100 ms, its effects' shaders made; a change of mode 1.5 ms, the
  lookups alone; 200 draw calls, once, against the game's map's some 1,600 a frame. Memory: the corners' copy, 14 MB
  once for every view; for each frame some 3 MB of materials and instances, its lookups 1.5 MB and its picture the
  block's size (some 4 MB at 868 by 579 with its depth). The meshes and the install's textures are the game's own.
  **A world's view** (measured 4 December 2026, the optimised build, BlackICE's 1944 save, the War of German
  Aggression, 3,240 by 2,160 map pixels; `savecheck.md`, *The Wiki's maps in the client*): before this round each of
  its pictures cost 290 to 490 ms on the main thread (the first 812 ms), was made again each time it came back into
  sight after three or four seconds away, and held some 75 to 100 MB of the engine's memory, 9,600 objects and 4,800
  nodes; the page's infobox and fronts made up to five. After it: a picture 87 to 103 ms (the first 160 to 210 ms), a step of
  the slider 22 ms, nothing made again on scrolling back, two pictures on the page, and once stripped each holds its
  render target and lookups alone.
- **The meshes a strip lets go** are freed a thousand a frame from a list kept of them (`CMapSurface.FreeMirrorsLetGo`),
  each view's meshes left under the node that held them, which the view does not draw until asked: freed at once they
  held the next frame 55 ms. A view aimed again, or let go, drops its meshes at once.

**Drawing, in steps:**
1. **At the screen's resolution** (built, chosen on 4 December 2026 among three ways: a shader over the
   province ids and a palette, drawn into an off-screen view the block shows) - now the flat fallback above.
2. **Mirroring the game's map** (built the same day): the map's own surface in a small off-screen view, above; its
   overlays drawn into that view, the counters the map's own through `counter.fx` (built the same day).

**How each page fills a scene:**
- **Encirclement** (built; section 4): the view about its three stages' land; a moment a stage at its hour, captioned
  (`CWikiPocketMap.Caption`, 6 December 2026) "As it formed, $DATE$", "At its largest, $DATE$", "Its last stand, $DATE$"
  or, for one still holding, "As it stands, $DATE$", then ": $D$, $M$ men." - $D$ the trapped divisions drawn (found in
  its land at the hour), $M$ their men as the figures under their stacks give them: the month's turn's sum, with " as of
  $DATE$" where the turn was another day; no men where not every one was counted then; ": none of its divisions found
  in its land." where none was. Keys `WIKI_POCKET_MAP_AS_FORMED`, `_AT_LARGEST`, `_AS_IT_STANDS`, `_LAST_STAND`,
  `_NONE_FOUND`, `_DIVISIONS`, `_DIVISIONS_MEN`, `_DIVISIONS_MEN_AS_OF`; the old `WIKI_POCKET_MAP_FORMED`, `_LARGEST`,
  `_NOW`, `_LAST`, `_MEN`, `_MEN_ON`, `_COUNTERS_*`, `_TRAPPED_FOUND` and `_TRAPPED_NOT_DRAWN` are no longer used, nor
  `StartedMen` and `LastMen`. The record's own counts (`pocket_started`, `pocket_ended`) stay the infobox's and the
  lead's; the captions no longer give them, nor "(the record counted N)", nor the counters' sentence. **The men are
  always the stacks' figures**, of the month's turn, never the record's count at the hour, so that caption and picture
  agree: BlackICE's 1952 Galatina pocket's last stand 62,837 as of 1 Dec 1946 (the stacks), not the record's 55,220 on
  13 Dec; and a pocket's lead may give the record's men as it formed (5,576 at Yangyuan, the base game's 1942 save)
  where its caption gives the stacks' (5,701 as of 1 Aug 1937) - both true, of different days, which the section's hint
  says. BlackICE's pocket 30: "As it formed, 3 Nov 1941: 76 divisions, 633,753 men as of 1 Nov 1941." (the record 94),
  "Its last stand, 15 Jan 1942: none of its divisions found in its land."; fills, each province's role then; borders, each land province's holder then and its side
  (`CWikiPocketMap.Moment`, `Side`: the encircler's or one on its side in the war 1, the trapped country's likewise 2,
  anyone else none - each country on the side it was on at the stage's hour, `SideAt`, not the side it joined first as
  until 4 December 2026); the sides, "Ethiopia and allies" and "United Kingdom's side"; each holder's colour; the legend, the
  roles shown. Its stages **in a row of small frames** (`EWikiMapLayout.Row`, 4 December 2026), each with its caption
  under it, as an encyclopedia's gallery: its views are small, so three side by side cost little.
  **Its counters and its men** (built 4 December 2026, as the pocket maps showed neither counters nor figures;
  `CWikiPocketMap.Overlays`), each stage:
  - **the trapped divisions**, as counters where each stood at the stage's hour (`CWikiMapMen.StandingIn`, below): every
    division in its land then whose owner held some of that land - the record's own rule for what it counts, a rising's
    aside - in the trapped country's colour, a stack a province, drawn and labelled as the encircler's are. **Every one
    found is drawn, and none that was not** (5 December 2026): the record's count for the stage
    (`pocket_province.divisions`) may differ - it counts a division making its way out of the enemy's land at the next
    province of its move, which no table keeps - and from 5 to 6 December 2026 the caption said both, "Counters: the 76
    trapped divisions found in its land at that hour (the record counted 94) and the divisions of Germany's side beside
    it…"; since then it gives the divisions drawn alone (above). Until 5 December 2026 a count that differed drew none
    of them, and a large figure of the trapped men stood over the pocket; the men are now the caption's alone. The legend
    keys the trapped side wherever its divisions are drawn;
  - **the enemy's divisions beside it**: those of the encircler's side standing then in the land provinces that touch its
    land and are in view - their places exact, as every unit's is;
  - **a stack's colour**: its owner's only where one country owns all of it, else its side's role shade; and every
    stack takes its role shade where a stack of one side is coloured near one of the other's (`CWikiPocketMap.CloseColours`:
    a weighted RGB "redmean" distance under 180 - the USA's (107, 142, 35) and Italy's (116, 195, 101) are 150 apart).
    Until 4 December 2026 every stack of the encircler's side took the encircler's colour;
  - **each stack's words** its men at the last month's turn by the stage's hour, where `unit_month` counted every unit
    of it that day, as a battle's;
  - **its men, in the caption**: as it formed, the record's own count (`pocket_started.men`); at its last, the record's
    count at the look its last land is of (`pocket_ended.men`, only where that look's divisions are the stage's; for one
    still holding, the pocket as it is followed now); at its largest, which no table counts, the sum of the trapped
    divisions found at the last month's turn, where they are as many as the record counted and every one was counted
    then - else none;
  - **the caption** says each: "As it formed, 28 Oct 1941: four divisions, 30,162 men. Counters: the divisions in it and
    the German ones beside it then, each stack's men as of 1 Oct 1941"; at its largest "six divisions (41,000 men on 1
    Nov 1941)". "The German ones" only where every counter beside it is the encircler's own, else "the divisions of
    Italy's side beside it" (`WIKI_POCKET_MAP_COUNTERS_BOTH_SIDE`, `..._AROUND_SIDE`): until 4 December 2026 it said "the
    Italian ones" of pocket 93's stack at Lecce in BlackICE's 1952 game, 9 German divisions and 2 Italian. Where the
    caption's men are of the stage's hour and the stacks' men of the month's turn before, the caption gives both dates:
    "Counters: the divisions in it and those of Italy's side beside it on 13 Dec 1946, each stack's men as of the
    month's turn before, 1 Dec 1946".
- **The land, on every page below** (`CWikiMapLand`): each province in view - every province whose box reaches into the
  view (`CWikiMapPlaces.InView`) - the sea's shade where it is sea; else its holder at the moment's hour
  (`CWikiPocketMap.HolderAt`), its holder's side by the page's rule, and its shade by its side - side 1 the dark
  `EncirclerSide`, side 2 the lighter `TrappedSide`, none `Other` (`RoleOf`) - or the page's own (its subject red). Over a
  span (a slider): the land at its first hour as the scene's fills and borders, and a changes layer after it to its last
  hour - each change of hands in view, and at each hour a side may move (below) every province whose side or shade moved;
  a change written only where something of the province does change. Each holder's colour taken for the modes
  (`ColourHolders`). Geometry comes through `CWikiMapPlaces` (the provinces' boxes, the sea, the points, the neighbours),
  taken from the game's map, or written in a test.
- **Toward a country** (`CWikiMapAlignment`; the unit's, the commander's and the country's pages): side 1 the country
  itself and those on its side of a war both were in at the hour, side 2 those on the other side of one - an enemy in any
  war counted so over an ally in another - none anyone else; a war's membership as the record keeps it
  (`CWikiRecord.WarSpans`: from the hour a country joined up to the hour it left, that one not in it; a war ended no
  longer fought from its end's hour), as `AtWarAt` reads it. A side moves only at a joining, a leaving or a war's end, the
  hours the changes layer looks again.
- **Unit** (`CWikiUnitMap`; built 4 December 2026): its **steps** - where it was made, then each province the record saw
  it in (`CWikiRecord.Road`: `unit_created`, `unit_moved`), the same one twice running once; a **wing's bases** alone, a
  stay of a day or more (as its Bases table), its flights on missions left out; a **fleet's** sea zones and ports as they
  come. Its battles: every battle one of its `battle_unit` rows is in, with its camp. The view about its steps, its
  battles' provinces and where it was lost (`unit_removed.province`). The land toward its country - its last owner, as the
  page's infobox names it. Two scenes of one view:
  - **The infobox's**, one moment at its service's end, or now: "Its road and battles, 1 January 1942" ("Its bases and battles" for a wing); its whole road a path in the subject's red; a white mark where it began; a
    near-black mark where its service ended, or its counter (`CounterTypeNow`, on a plate of its country's colour) where it
    stands now; its battles' marks (`CWikiMapBattles`).
  - **The slider's**, where it stood in two places or more: a **moment at each step**, at the step's hour, captioned
    "14 May 1940: Sedan" - the last, where it was lost then, with its fate ("Shattered at Sedan, 20 May 1940", the
    infobox's words), or a moment more at its loss's hour where that came later. The land over its whole service as a
    changes layer; its road a timed path, faint; its counter a timed marker at each step, from the step's hour to the
    next's (to its loss, or always for the last); the white mark from its first hour, the near-black from its loss; its
    battles timed (below).
  - **Across the map's seam** (`CWikiMapSeam`; 7 December 2026). The map is a cylinder: the raster's last column runs
    on into its first, in the Pacific west of Hawaii, and `CMap.ProvinceAt` wraps. The view of a unit's, a commander's,
    a country's and a province's map (`CWikiMapPlaces.View`) is taken the short way round: where the provinces' boxes
    leave a wider gap between them than the one across the seam (`CWikiMapSeam.Cut`: the widest gap between their runs
    of columns, against the seam's; a tie keeps them as they stand), the box is of them across it, those west of the gap
    a map's width further east. A view narrower than the map is then left about its box's middle - not moved inside the
    map's edges - its corner brought inside the map, so that it may run past the eastern edge into the western: a road
    from Manila to San Francisco is framed over the Pacific, and Hawaii, Wake or Japan stand in the middle of their maps
    as any other place does. Only the whole width starts at the edge. Its places are given at the copy nearest the
    view's middle (`CWikiMapPlaces.Point(id, view)`), so a renderer, which takes a point less the view's corner, needs
    no map; the land in it is found by each province's box and its copies a width east and west (`InView`); the
    pictures read the raster wrapped. A **road's step of more than half the map's width** as the view's copy gives it -
    one across the seam opposite the view, outside it - is drawn as two pieces, so that no line is drawn back across the
    whole map (`CWikiMapPlaces.Paths`): the road runs on to a copy of the step's end beyond one edge, and a new piece
    comes in from a copy of where it began beyond the other; with hours, each copy the hour of the point it copies.
    Until then the view was the box of raw x and moved inside the map: the Philippine Division of the BlackICE 1952
    save (`unit/4936`, from Clark Field across the Pacific to Acapulco and through Panama to Detroit) was framed from
    the Atlantic to India, its road running off the left edge and the Pacific out of sight; the slider's map the same.
    A **war's** map keeps a view inside the map (`ViewInside`): its video places its men and its words by the map's own
    pixels. The pocket's, the battle's and the campaign's (`CWikiMapPainter.View` alone) are framed as before: a pocket
    across the seam spans the map (section 4).
- **Battles as marks** (`CWikiMapBattles`): a plain mark at the battle's province (`CEngagement.Province`), shaded by
  how it went for the camp - as the battles' table words it (`CWikiUnitPage.Result`): won green, lost orange, undecided
  grey, still fought yellow (none a side's grey or the road's red). Untimed, the battles of one outcome at one province
  are one mark, their count under it where more than one ("3": exact, battles of that outcome there), linked to the
  battle's page, or the province's for several. Timed, each a yellow mark from its start until it ends; then for each
  province and outcome a mark from each one's end until the next's, the count so far under it.
- **Commander** (`CWikiLeaderMap`; built 4 December 2026), in the infobox: "Where Mannerheim fought and the roads of the
  commands held, 1 January 1940" - his battles (`CWikiRecord.LeaderBattles`, each with his camp)
  marked as above; each command's road (the commands as the page works them out: from the hour he was given the unit to
  the hour he left it) - where the unit stood as he took it, then each step until he left it, a wing's bases alone - in
  the subject's red; the counter of the unit he commands now where it stands; the land at his last day of service, or
  today, toward his country. None where he has no battle, no road and no command on the map.
- **Province** (`CWikiProvinceMap`; built 4 December 2026), a **location map** in the infobox: the view about the
  province and two rings of its neighbours - a land province's by land alone, so that a sea zone beside it does not bring
  in a far coast - grown 2.5 times about its middle, so that it shows where in its country it lies; the province in the
  subject's red (a sea zone too, over the sea); its holder's land today side 1, dark; the rest none, light. "Location of
  Berlin, 1 January 1942" (until 9 December 2026 "..., and the land as held on ...", on all four maps); a sea zone's "Location of the Baltic Sea".
- **Country** (`CWikiCountryMap`; built 4 December 2026): its land the subject's red, the rest toward it. Its count of land
  provinces over the record (`CWikiMapExtent`: each land province's holder as the record began - whom its first change of
  hands took it from, or its controller today where none is told - and every change of hands after, in order; an hour's
  changes taken together): at its **largest**, the first hour it held the most - the record's first hour where it began
  so - and **today**, or for one holding none its **last land**, the hour before its last province passed. The infobox's
  map is its land today or its last: "Germany on 1 January 1942." (5 December 2026; "Its land on 1 January 1942: 1,140
  provinces" until then, still the Territory section's "Today"), "Its last land, 16 June 1941: one province"; where it once held more, **one map switched between two moments** by buttons named "At its largest" and
  "Today" (`EWikiMapLayout.Switch`, 4 December 2026; a strip of two frames until then), "At its largest, 26 November 1941:
  1,156 provinces" and today's. A
  map is drawn about the **main body** of its land - the provinces joined by land to its capital where it holds it, else
  its largest piece - so that a country with colonies over the world is drawn about its home; its count is of all of it.
- **War** (`CWikiWarMap`; built 4 December 2026): a country's side in it at an hour - 1 the attackers', 2 the defenders'
  - while it is in it (`WarSpans`) and the war is fought; the front stressed between each two land provinces that touch,
  one side 1's and the other side 2's (`CWikiMapLand.StressFronts`). Its moments: its **start** (`war_started`'s hour; a
  war the record does not see begin, whose countries it saw join later, "As its first countries joined", at the first
  joining); **each side's largest** - the most land provinces its countries in the war held between its start and its
  last hour, and the first hour they did (`Largest`: the counts by country through the record's changes of hands, summed
  over a side's members at each hour a count or a membership changed); and its **last hour fought** - the hour before it
  ended, as every country leaves it as it ends - or **today**; "As it ended" dated by the war's end, the date its page
  gives (`war_ended`, told as the day turns: "12 January 1938", not the hour before's "11 January" as until 4 December
  2026). One moment an hour, its captions joined: "At its start, 30 November 1939; Finland's side at its largest: 166
  provinces". **Each side named as it stood at the moment** (`CWikiWarSide`, as the course names it, from 4 December
  2026 - until then by the game's first attacker and defender for every moment, so that vanilla's war 5 keyed its start
  "Germany's side · United Kingdom's side" on a day the United Kingdom was not in it): in a caption, a step's name and the
  key (`CWikiMapMoment.SideLabels`, which `CWikiMapScene.LegendIn` and a saved page's legend under each frame follow; the
  scene's own labels its last moment's). A faction's side at its largest is told without a pronoun, a faction's name
  maybe plural: "the most land held by the Allies, 17 November 1943: 4,351 provinces", "Most land held by the Allies".
  Its view about where it was fought: the provinces that
  passed between its sides while it was fought and its land battles' provinces, of those the main stretches (`Main`:
  pieces of provinces two steps apart or nearer, the largest and every other a quarter its size or more) - so that a war
  fought across Europe and in a corner of Manchuria is drawn about Europe; a war fought on every continent is drawn about
  the world. The infobox's map is its last moment (`Last`); the section "The fronts" **one map stepped through by the
  unit's slider** (`EWikiMapLayout.Slider`, 4 December 2026; a column of up to four frames until then), each moment's
  short name on its bar - "Most land held by the Axis · 2 / 4" - and its caption over it. **Its sides in their
  factions' colours** (`CWikiMapFactions`, at its last moment, else its first), for the factions' mode, as the video
  draws a war (4 December 2026); since 6 December 2026 it opens in the mixed like every map, where until then it opened
  in the factions' (`Prefers`, kept by `Last`). No figures of men on it: a war's men by front
  would be the video's armies, worked out day by day from its start - a visualisation's figure, and too slow for a page.
- **Campaign at sea** (7 December 2026, `CWikiSeaCampaignMap`), in its infobox, one moment in the mixed mode: the
  view about the sea zones its battles were fought in, the short way round the map where they lie across its seam
  (`CWikiMapPlaces.View`, `CWikiMapSeam`); the land in it as held as it ended - today while it is fought - each holder by
  its side in the war (`CWikiMapLand.Moment`), its sides in their factions' colours as a campaign on land's; the zones
  fought in shaded a lighter, bluer sea than the rest (82, 110, 140), the line between them and the sea about them
  drawn; and a mark at each zone for each way its battles there went - won by the first side in its faction's colour, by
  the second in its, by neither pale (226, 226, 214), still fought yellow - their count under it where more than one,
  a battle's page its link where one, the zone's where more. Captioned "Map of the naval encounters, as of 19 Jun 1941"
  (`WIKI_SEA_CAMPAIGN_MAP`, the day it ended, today while it is fought; until 7 December 2026 "The sea zones fought in and
  its battles, over the land as held as it ended, 19 Jun 1941", and `_NOW` "... as held on ..." while fought, now gone);
  its legend the two sides, others, "Sea zones fought in" and each kind of mark shown, its sides named as its page names
  them (`CWikiCampaignSides`, section 4, *Campaign*): "Axis · Allies · Others · Sea zones fought in · Battle won by the
  Axis · Battle won by the Allies" (`WIKI_MAP_KEY_WON_BY` "Battle won by $SIDE$", a side by its `Noun` - "the Axis", "the
  United Kingdom and allies", "Germany"). Until 7 December 2026 the legend named each side by its leader, "Battle won by
  Italy's side" (then `$C$`) under a Result of "Victory for the Axis" on BlackICE's 1952 `wiki://campaign/24650`. No men
  and no stacks: a campaign at sea has no front to count them at. A campaign on land's map draws its land alone, as
  before; its legend names its sides the same way, "Axis · Greece and allies · Others" on that save's Invasion of Greece
  (until then "Italy's side", `WIKI_MAP_KEY_SIDE`, now gone).
- **Campaign** (built 4 December 2026, `CWikiCampaignMap`; a strip under its course, since the same day **one map stepped
  through by the slider with *Play***; **redrawn the same day to look like
  the war's video**, the first showing its figures over a poor picture - a whole Europe in the mixed
  mode, washed out, two huge figures): its **fields** are the provinces of its land engagements; the **main stretches**
  of them, as a war's ground is cut (`CWikiWarMap.Main`: pieces two steps apart or nearer, the largest and every other a
  quarter its size or more), are the ones drawn; its **area** those and the land beside them, where their attackers
  stood. The view is about the area, an eighth more on each side, 3:2, at least 165 map pixels wide - the campaign's own
  ground, not a margin of half again about it (until then a front-long campaign was drawn as all of Europe). Up to
  three moments: **as it opened** (its first engagement's first hour), **with the most men about its battles** (the
  month's turn between its start and its end at which both sides' men in its whole area were most - the infobox map's
  turn, section 4, and from 6 to 7 December 2026 the strength row's too - where that is neither the start's turn nor the end's), and **as it ended** - its last engagement's end - or **as it stands**, now, for one still
  being fought. Fills, each land province by its holder's side in the campaign's war at the moment's hour (`HolderAt`; a
  holder counts for its side while it was in the war, `WarSpans`): the war's side of the campaign's first country 1, the
  other 2, anyone else others; the borders, each holder and side; the **front** stressed - every pair of neighbouring
  provinces in view held by the two sides. **Its sides in their factions' colours** (`CWikiMapFactions`), so that in the
  factions' mode each side is one clear colour and the front a dark line, as in the video; it opens in the mixed since 6
  December 2026, in the factions' until then (`Prefers`). The infobox's map, one moment alone, is *Campaign*'s in
  section 4.
  Over each side's land a **label**, its **men in the area at a month's turn**: the land units (no fleets, no wings) of
  its countries in the war whose `unit_month` row that day stands in the area, a strength point a hundred men - the turn
  nearest the moment's hour, the earlier of two as near, and none further than 32 days (then no label, and the caption
  says nothing of men). **Written as the video writes its armies** (`CWikiVideoLabels`): sized by its men, its capitals
  1/22 of the view's height for a million men, from 0.75 to 1.3 times that by the fifth root (a video's are 1/38, its
  picture larger); **near the front** - from its side's province on the front, in the area, nearest the middle of them
  all (a front bent like a bow has its middle off it), else the middle of its men - and **on its own land**: moved to
  the nearest place, the largest figure first, where every point of what is drawn of it - its digits and their dark
  edge, sampled a quarter of a capital apart - is its side's land; failing that, to the nearest where its middle is
  and the rest is its side's land or the sea; failing that, where its middle is and no point of it is over the other
  side's land (part of it over a third country's); each within
  some ten capitals, in the placer's room and clear of the figure before it - and only failing both to the video's
  own nudges. So it never straddles the front. Until 4 December 2026 only its middle row was asked (its middle and 0.6
  of the widest figure's width each way), and a front bending in between those points ran under the glyphs -
  BlackICE's "9,657,497" over the Soviet front of 1944. **Never over the other's figure**; nothing kept clear at the
  top, a page's map having no title band. The caption: "As it opened, 23 Jun 1941; men in its battles' provinces and beside
  them on 1 Jun 1941" - "then" where the turn is the moment's day; where some of its fields are not drawn, "men in the
  provinces of its battles on this map and beside them", the count being of those alone. The middle moment's, since 6
  December 2026, "The campaign map as of 1 Feb 1945; men in its battles' provinces and beside them then"
  (`WIKI_CAMPAIGN_MAP_AS_OF`, where `WIKI_CAMPAIGN_MAP_MOST` "With the most men about its battles, $DATE$" was); the
  infobox's one moment is captioned "The campaign map as of $DATE$." alone (section 4, *Campaign*). The legend: the two sides,
  "Germany's side", and others'. No counters: a front of hundreds of divisions is told by its sums.
- **Battle** (built 4 December 2026, `CWikiBattleMap`; in the infobox, `CWikiPage.InfoboxMap`, in the mixed mode), on land
  alone. One moment, **the engagement shown** (6 December 2026): the one in which most land units fought (`Fought`, air
  and fleets aside), the first of those as many, at its first hour - until then always the first engagement. Fills and
  borders as a campaign's, the sides its two camps (the war's sides of each camp's first country, the camps' countries
  with them). The **counters**: every land unit of that engagement (`battle_unit`, or for one still being fought the
  losses kept for it), in the province it stood in as it began (`CWikiBattleMap.PlaceAt`: its road, `unit_moved`, by
  the hour - a defender that marched in as it began is in it; for a scene each unit's road is read once
  (`CWikiRecord.Road`) into arrays, each step with the latest hour of the steps up to it, and the place found by halving
  - the same answer as the walk however the road is ordered, nothing kept past the call; 6 December 2026, when placing
  every engagement's units had made a road for each unit of each engagement); one the road places nowhere yet stands
  where the record made it **only where it made it by the hour after the engagement began** (`FirstPlace`), as it makes
  a rising's - 9 December 2026: until then any unit made in the battle's province was drawn there whenever it was made,
  so a division deployed into a besieged province days into the engagement stood among its defenders as it began, its
  men in their figure) - a defender drawn only in the battle's province, an
  attacker beside it or in it (below), a unit elsewhere then not drawn; the attackers are that engagement's side 1, which may be the
  battle's second camp (a counter-attack), and the counters keep their camp's colour; a stack a province and camp, in
  the record's order; each counter its unit's type (`CounterTypeNow`) and size, in its camp's first country's colour; a
  stack's words its men at the last month's turn by that hour, where `unit_month` counted every unit of it that day.
  **Where an attacker stood** (9 December 2026; until then only a land neighbour counted, and a battle attacked from
  anywhere else had no arrow and no attacker drawn - the Fall of Napoli, `wiki://battle/210610` on BlackICE's 1960
  save, the Americans' attack from the sea, showed one Italian counter and nothing else):
  - *On land beside it* (`CMap.Neighbours`): its counters there, the arrow from there.
  - *At sea beside it*, aboard its fleet - a landing's attack, the passenger standing in its fleet's sea zone
    (`CTransport.Follow`): its counters and the arrow's tail **off the coast** (`CWikiMapOffshore`), not at the sea
    zone's own point, which may lie hundreds of pixels out: of 64 ways out of the province's point, the first that
    reaches the sea zone soonest, and along it `StandOff` (12) map pixels out - or half that beyond the coast where the
    coast is further - drawn back toward the coast where the line leaves the sea zone; the sea zone's point where none
    of them reaches it within `Reach` (160). Once a sea zone in a scene. The ways run on across the map's seam
    (`CMap.ProvinceAt` wraps), and the point is the copy beside the province's - west of column 0 off a coast by the
    seam, as a view across it shows it (below).
  - *In the battle's province itself*: its counters beside the defenders, `AsideCounters` (2.5) counters east of the
    province's point at the view's counter (a point of no province, a stack of its own: a renderer stacks by place and
    colour, and the two camps at one point would be drawn over each other), the view holding them too
    (`CWikiBattleMap.Close`'s `also`). An arrow only where it got there by a landing - off a fleet onto an enemy's ground,
    or dropped from the air (`unit_carried`, landing 1, getting off in the battle's province), no more than a day before
    the engagement began - from where it last stood before it arrived (`CWikiBattleMap.CameFrom`: its road up to the
    landing, back over its stay in the province): a sea zone's off the coast, a drop's from the province its air unit
    flew it out of, however far. None for one that rose there - a revolt's, partisans', a civil war's units made in it
    as the fighting began, which the record makes in the hour after the engagement's first and so places by where it
    made them - or stood there before the fighting: a war begun with both in one province, a country changing sides.
  - *Anywhere else* - further off on land or at sea - it joined an engagement later from a place the record does not
    tie to it: not drawn, no arrow, as before.

  Counted by `wiki ... arrows` (`docs/savecheck.md`) on BlackICE's 1960 save: of 35,527 land battles, 834 had no arrow,
  and with it 646; 212 arrows from the sea in 188 battles, every one that had attackers at sea beside it; none from a
  landing or a drop into the province, of which no attacker of any battle's shown engagement stood there; 1,126 battles
  now draw attackers standing in the province beside its defenders. The 646 left: 406 whose attackers were made in the
  province as it began, or in the hour after (risings, from the Spanish Civil War's first battles on), 159 whose
  attackers stood there before (the First Battle of Kuching, Messina 1958), 48 whose attackers stood further off -
  joining later, or a headquarters far behind - and 33 of several of these.
  **Attack arrows**: one from every province any engagement of the battle attacked from (its attackers placed beside
  the province as it began, on land or at sea, or landed or dropped into it from there) into the battle's, in the
  attacking camp's colour, each province and camp once - also where that engagement's counters are not drawn. **The
  view**: with an attack placed, `CWikiBattleMap.Close` - about the box
  of the arrows' ends (the units' places), 3:2, as wide as makes the nearest arrow `ArrowCounters` (4) counters long at
  their tallest - a counter at its tallest `CounterShare` (24/340) of the picture, the window's infobox's 24 em of 340 -
  and as wide as leaves every stack `EdgeCounters` (1.5) counters clear of each edge, the wider; at least
  `CloseMinWidth` (24) map pixels; moved inside the map. BlackICE's provinces stand some 12 map pixels apart, so its
  close-ups are about 40 wide where they were 90. With no attack placed, as before: its province and its land
  neighbours (`CMap.Neighbours`), their box a tenth more on each side, 3:2, at least 60 map pixels wide
  (`CWikiMapPainter.View` with a margin and a least width of its own). **By the map's seam** (9 December 2026): every
  stack is placed at its copy beside the battle's province (`CWikiMapSeam.Nearest`) - a neighbour across the seam, or
  water off a coast by it, past the map's edge rather than a map's width away; where one lies past an edge, the
  close-up is left about the box and runs across the seam, its corner brought inside the map, and every counter and
  arrow is given at its copy nearest the view's middle, its fills those of `CWikiMapPlaces.InView`, copies across the
  seam among them; with no attack placed, a province and neighbours lying across the seam are framed the short way
  round (`CWikiMapSeam.Cut`). Elsewhere the view is moved inside the map as before, which holds the box as well. Until
  then the offshore point by the seam lay outside the map's edge and the view was clamped inside it, so that the stack
  and its arrow's tail fell outside the picture. An arrow from the south ends under the label of
  the defenders' stack - the label hangs under the stack and the arrow's head stops 0.75 counter from its middle; the
  shared `CWikiMapShapes.Arrow` is left as it is. **The caption** (6 December 2026) is the day alone: "The map of the battle as of $DATE$." (`WIKI_BATTLE_MAP_CAPTION`)
  - the day of the engagement shown, its largest or its first; it no longer says which, nor the men, nor what the
  counters and arrows are (`WIKI_BATTLE_MAP_CAPTION_LARGEST`, `_SHOWN(_MEN)` and `_ARROWS_ALL(_ONLY)` are gone). The
  stacks' figures are the month's turn before it, said behind a "[?]" glued to the caption where any stack has one
  (`CWikiMapMoment.CaptionHint`, `WIKI_BATTLE_MAP_MEN_HINT`: "... as last counted before the day shown, on $DATE$"). The base
  game's 1942 save: battle 1461, Bielsko Biala, "as of 6 Sep 1939"; BlackICE's 1952: battle 96377 "as of 9 Jun 1945",
  two arrows, one from an engagement not drawn. The camps are named as the
  page names them (`CWikiCampName`, its `_NOUN` keys where a faction has no adjective): the key the whole camp's ("the
  Allies' side", `WIKI_BATTLE_MAP_KEY_SIDE`); until 6 December 2026 the caption also named the shown engagement's countries by the
  same rule, each against the whole of the other camp.

**What is exact.** The Wiki's rule holds on a map as in a sentence: a figure stated is exact for what it claims, or it
is left out.
- **Who held a province at an hour** is exact, every change of hands being told as it is made (`province_controller`): a
  fill by holder or side, and a front, at any hour.
- **A unit's province at an hour** is exact (`unit_moved`, each hour it is in another): its road, and where it stands at
  any moment.
- **A unit's strength** is known at a month's turn (`unit_month`) and in its battles (`battle_unit`), not between: a
  counter's figure is the last one recorded and says when, or there is none. Never interpolated in the Wiki.
- **Men a side** are summed from `unit_month` at a month's turn - a strength point a hundred men, the game's rule
  (section 2) - so a campaign's moment of most men is a month's turn, and its start and end show their land exactly
  with men only as of a month's turn named as such, or none.
- **A battle's sides** at its start are `battle_started`'s strengths, and its losses each unit's `strength_lost`: exact.
- **A battle's strength in its infobox** (`CWikiBattleStrength`, 4 December 2026) is two figures a side, each exact for
  its words: "10,094 men at the start" - the first engagement's opening (`battle_started`), what the bare "Strength" had
  given alone - and, where it is larger, "29,361 men at most": the most the side had at the start of any day of the
  battle's fighting, over all its engagements - the largest of its `battle_day` rows (taken at each day's top on the same
  basis as the opening, every brigade of `side.Units`, the first day's being the opening), a side's last row of an
  engagement, taken as it ended, passed over; an engagement being fought, its tally's days so far. An engagement of one
  battle is fought at one province, one at a time, so a row is the side's whole. The Background says the same after its
  opening: "At the start of a day of fighting, the Soviet troops numbered at most 29,361, the Croatian and allied
  28,726." Where any engagement of the battle has no day of it in the record - a save from before the days were kept, a
  battle being fought as such a save was loaded, or, on a past day, one still being fought, whose rows are written as it
  ends - there is no "at most": the start alone. A unit that came and went within one day is in neither; the two sides'
  most may fall on different days (Zinkiv's on the 25th and the 30th), so the pair is not "the forces engaged at the
  peak". What each unit had as it joined is not in the record (`battle_unit` keeps no joining strength), so no total
  committed is given. Measured on the BlackICE master game's 1944 save: the Fourth Battle of Zinkiv 10,094 at the start
  and 29,361 at most against 5,898 and 28,726; the Defence of Zinkiv 9,989 and 17,689 against 18,250 and 29,868. The
  share card is the infobox, and the papers give a battle's losses, not its strength: neither has another wording.
- Where a point, a marker or a label stands is drawing, not a figure.
- **On the pages built so far** (4 December 2026), every figure and its table: a **count of battles** under a mark -
  battles of that outcome at that province, from `battle_unit` and the battles' ends (exact); a **count of provinces** in a
  country's or a war side's caption - land provinces held at that hour, `province_controller` from the record's first
  hour (exact; a side's of all its countries then in the war, the whole world's, not the view's); a **date** - the
  moment's hour (`unit_moved`, `province_controller`, `war_side`, `war_started`, `unit_removed`: exact). A **side** is the
  record's war membership at the hour, exact for what it says - except that a unit's side is reckoned toward its last
  owner over its whole service: a unit that changed hands (`unit_owner`) is shaded toward the country it ended with, even
  for its steps under its first (*Not established*). No strength and no men are written on these maps: a counter's
  strength between two months is not known (above), and is left out.

Each figure the built maps state, what it claims and where it comes from - every one exact for what its words claim:

| map | figure | what it claims | from |
| --- | --- | --- | --- |
| battle | the caption's men attacking and defending | each side's men as the battle's first engagement began | `battle_started`'s `attacker_strength`, `defender_strength`, a tenth (the infobox's "at the start") |
| battle | the caption's date | the first engagement's first day | `battle_started`'s hour |
| battle | a stack's words | the men of its units at the month's turn the caption names, the last by the battle's hour | `unit_month`'s `strength` of that day, a tenth, summed; none where a unit of the stack has no row that day |
| battle | a counter's province | where its unit stood in the battle's first hour | `unit_created` and `unit_moved` by that hour |
| battle | which counters | every land unit of the first engagement standing in or beside its province then | `battle_unit` (and a fought engagement's kept losses) |
| campaign | a side's label | the men of its countries' land units in its battles' provinces drawn and beside them, at the month's turn the caption names | `unit_month` of that day, a tenth, summed by the side each was on that day (`SideAt`) while in the war (`WarSpans`) |
| encirclement | the caption's men, as it formed | its men as it formed | `pocket_started.men` |
| encirclement | the caption's men, at its last | its men at the look its last land is of | `pocket_ended.men`, where its `divisions` are the stage's; for one still holding, the pocket followed now |
| encirclement | the caption's men, at its largest | the men of the trapped divisions found, at the month's turn the caption names | `unit_month` of that day, a tenth, summed; none where a division has no row that day, or those found are not `pocket_province.divisions` |
| encirclement | which counters, and where | the trapped divisions found in its land at the stage's hour, and the encircler's side's in the land beside it | `unit_created`, `unit_moved`, `unit_owner`, `unit_removed` by that hour; the caption gives `pocket_province.divisions` where it differs |
| encirclement | a stack's words | the men of its units at the month's turn the caption names | as a battle's |
| campaign | the shading and the front | who held each province at the moment's hour, and on which side | `province_controller` (`HolderAt`), `war_side` |
| campaign | the caption's dates | its first engagement's start; the turn of its most men; its last engagement's end, or now | `battle_started`, `battle_ended`, `unit_month`'s hours |

What the counters do **not** claim: that every unit counted was fighting in the first hour - the record tells which units
fought in an engagement, not when each joined it, so a stack beside the battle may hold a unit that joined later, and the
counters' men may pass the caption's attackers (the First Battle of Pinerolo: three French divisions beside it, 26,982 men
at the month's turn, against 17,988 French men attacking as it began). The caption says "every unit of its first
engagement where it stood then", which is so.

**What a video asks of it** (the far goal: a campaign, a war or the playthrough as a video, a frame a day). A scene for
any hour from the record alone - a moment is built for an hour, so it is; drawn off-screen at a fixed size by the same
renderer as the Wiki's, so that a frame and a page look alike; written out frame by frame (Godot's Movie Maker,
`--write-movie`, to be tried in 4.7.1 first). A video is not a stated figure: men a side between monthly points may be
interpolated there, stepped at a battle's losses, which the Wiki's maps never are. Captions from the record's own events,
one at a time; labels turned along a front (the label's angle). **Built** 4 December 2026 for a war: `video.md` -
drawn through this renderer and the overlay, the frames read back by the export itself rather than by the Movie Maker.

**How the window draws them** (built 4 December 2026):
- **The infobox's map** (`CWikiPage.InfoboxMap`, `CWikiWindow.DrawInfoboxMap`): its first moment drawn as a frame is
  (`CWikiMapRenderer`), at the infobox's width and 2:3 high, **under the picture or the flag** - a unit's counter, a
  commander's portrait stay on top, as an encyclopedia puts an image and then a location map - edged; its caption under
  it, muted; then its legend. No mode buttons: it is drawn in its scene's own mode (`CWikiMapScene.Mode`) - a battle's,
  a campaign's (6 December 2026) and a province's **mixed**, a country's **political** - else the window's.
- **The slider** (`CWikiBlock.MapSlider`, `DrawMapSlider`): the modes over it and the moment's caption, bold; one frame
  four fifths of the block's width, as a strip's; under it the buttons - first, back, *Play* or *Pause*, on, last - and a
  slider over the moments' places, 1 to their count ("12 / 465") - not over hours, the steps being uneven in time; then
  the legend. **One picture a slider** (the renderer's pictures are kept by a key, the slider's scene), drawn anew at each
  step through `LayersOf(moment)` - which cuts what is keyed by time - so that a unit's 465 moments cost one frame's
  memory, a step its colours and land borders (the mirror's 25 ms). Playing steps on every 0.6 s while no hours run, and
  stops at the last; *Play* at the last starts again from the first. Where it stands is kept for as long as its page.
- **One picture a section** (4 December 2026, asked for as the war pages lagged, their fronts a column of four
  world-sized pictures: `CWikiMapStrip.Layout`). A strip laid out as **a slider** - a war's fronts, a campaign's course -
  is drawn by the slider above, the strip's mode, where it names one, standing for the buttons; where every moment has
  a name, the bar says it before its place ("Most land held by the Axis · 2 / 4"), and playing steps every 1.5 s. As
  **a switch** - a country's territory - the modes, a button a moment with its name, the one shown marked and its caption
  the button's tooltip, then one frame as the slider's and its caption under it, muted, then the legend; it opens on the
  first. As **a row** - an encirclement's stages - its frames side by side, each its share of the width less a gap of 10
  units, 3:2, its caption under it wrapped at its width, the legend under the row. A slider's and a switch's one picture
  is kept by the scene, as a unit's; a row's a picture a frame. `--wikitry=mapstep:2` sets the page's first slider or
  switch to its second moment, `mapstep:play` plays it.
- **Clicking a marker** with a `Link` opens its page; under the mouse it shows the page's card, as a link's in the text.
  Its area the counter or dot drawn, a little more. Since 6 December 2026 a map picture's links (`CWikiWindowMaps`, the
  picture's `LinkAt`) take a Ctrl and a click or the middle button too, opening a tab (with Shift, in front), as every
  other link that shows a card does; until then they only followed on a click.
- **The legend** shows a colour of a page's own - a battle's mark, won or lost - **in every mode** (`InLegend`), as the
  marks are drawn so in every one; the roles' shades as before.
- A path of one point draws nothing.

**`CWikiMapMen.StandingIn`** (4 December 2026): every unit standing in one of some provinces at an hour, with its owner
then - where its road last put it by the hour, raised and not yet removed, its owner the last it passed to - found from the
units the last month's turn counted there and those made in or moved into them since (from a day before the turn), each
read again along its road. Exact.

**Later**, not built: the countries' names written over the political and mixed modes; arrows
and labels keyed by time; labels placed inside a side's land by the renderer; a battle's engagements as frames; a
campaign's advances as arrows; the saved page's counters with their sprites, and its slider (a saved page shows a
slider's last moment, a strip of one).

## 5b. Charts

**Ours**, proposed here on 4 December 2026, with sparklines, a war's calendar and battles shaded: the Wiki's charts
grow from one style, a line a series, to a set of the classic data pictures, **every figure written or shown on hover
exact** - a line may be drawn smooth, but a figure written or hovered is exact - and nothing that needs the map drawn without it.

**One system, laid out once.** A chart is a `CWikiChart` block as before, with a **style** (`EWikiChartStyle`, new
styles at its end). `CWikiChartLayout.Lay` lays it out at a width in its own units into **shapes** (`CWikiShape`:
lines, polygons, rectangles, words, and regions that draw nothing and answer the mouse), each with a colour *role*
(`EWikiInk`: grid, base, axis words, ink, a side's palette colour, a colour of its own, a shade, a step of a sequential
scale) and, where it has one, its **tip** - what it says on hover - and its **link**. Two renderers paint the shapes,
neither laying anything out: the window's (`src/Screens/CWikiChartPainter`) on ImGui's draw list in its dark page's
colours, scaled from the chart's units by the text's size, the shape under the mouse telling its tip in a tooltip and
opening its link on a click (middle or Ctrl, a new tab); the saved page's (`CWikiChartSvg`) as SVG at 760 wide, a tip a
`<title>` a browser shows on hover, a link not followed (the saved page is one page). A band - a stream, a rose's wedge, a
flow - is a **strip** (its two edges, as many points each), which the window fills a four-sided piece at a time, its
draw list filling only convex shapes. The window lays a chart out once a width (`_chartLayouts`), and the painter works
its shapes out once a scale and the window's colours - each point in pixels from the chart's corner, each colour and
line's width - so that a frame only moves them to where the chart stands, making nothing new; a chart out of sight is
not painted at all. Painting every chart anew each frame had been a twelfth of what the open Wiki gave the collector
(the BlackICE 1950 save, Germany's page). Nothing in a layout
measures text: words are placed by an anchor, and room for them judged by an estimate (`CharWidth`). Tested as data
(`tests/.../Interface/WikiChartTests.cs`).

**The styles:**
- **Lines** - the first charts, laid out as before (value axis on round steps, time axis by months or years), with the
  unit and the lines' names over the plot rather than on it, each name after a stroke of its colour; and now **a column
  a point** that answers with the point's date and every line's figure ("1 March 1941 / Germany and allies: 264 /
  Poland and allies: 30"), or the words a page gives (`Tips`). **Spans** shade days behind the plot - a battle from its
  first day to its last - with a darker rail along the foot that answers with the battle and opens its page. **Marks**
  are days: a dashed line down the plot and a symbol above it (`EWikiMarkSymbol`: a triangle a pocket, a ring a
  surrender, a square a war, a diamond a crossover), its short label where it runs into no other label or symbol; a mark's region lies over
  the columns (`CWikiChartDrawing.Over`). A **labelled** chart (`Labelled`, 7 December 2026; a war's casualties by
  month and to date) carries its own figures: on each line its highest point and its last - one, the last, where the
  highest figure is the last's, as on a running total's line - a nought left out, a dot in the line's
  colour and the exact figure over it - under it where it would rise into the unit and the legend or meet a figure
  placed before, the higher points placed first, so that of two close together the higher has its figure over it and
  the lower under it; one with room neither way is left to the hover. Each figure is kept inside the plot's width. As
  shapes, it is the same in the window, a picture saved from it, `wiki://export/chart` and the saved page.
- **Bars** - cricket's Manhattan and worm, for two sides: on the upper panel a bar a span of `BinDays` days, the first
  side's figure up from the middle and the second's down, the scale the larger side's; on the lower, the first side's
  running total less the second's, shaded toward whichever is ahead, cut where it crosses nought, the side the total
  never went far toward given the room it needs rather than a whole step. A column a bar answers down both panels.
- **Calendar** - a contributions calendar: a band a year, a column a week **from 1 January** (the game's years have no
  weekdays: a week is seven days from the year's first) and a square a day, the months named over the columns they
  begin in - a span of a year or less one band from its own first day, named for its years ("1939–40"); a square
  shaded by the **printed rule** (`Bins`: each step's least value and its words, which the legend
  under the bands prints), its point's words on hover, its **day's page** on a click.
- **Stream** - a streamgraph: the lines stacked about a middle line (the silhouette), the first in the middle and the
  rest set about it by turns, each as thick as its value and smoothed between its points by **monotone cubic
  interpolation** (Fritsch and Carlson), which passes through every point and never leaves the range of two
  neighbours - a stream never thins below nought nor swells past its figures - a scale bar at the left in place of an
  axis, a stream's name in it where it is thick enough along the name's width, each stream a point at a time answering
  with its exact figure.
- **Rose** - Nightingale's: a rose a year side by side, its twelve wedges the months from January at the top,
  clockwise; a wedge's **area** its month's value - its radius the square root, on one scale for every rose - the lines
  stacked out from the middle so each band's area is its line's figure; faint rings at a round step, said in the legend
  ("Rings: every 2,500 men"); each band answers with its exact figure.
- **Flow** - a Sankey diagram: nodes in columns, each as tall as the larger of what flows in and out, bands between them
  curved and in the colour of the node they flow into: where a country's divisions went, on its order of battle.
- **Tree** (6 December 2026; `CWikiChart.Tree`, `CWikiTreeNode`, laid out by `CWikiTreeLayout`) - an organisation chart
  after Niehorster's: boxes joined by lines, a level a row, the box's crosses over it, a plus or a minus under one that
  has children (`CWikiShape.Toggle`; `CWikiChartDrawing.At` answers it, `Focus` gives the box to scroll to first). Drawn
  in the look's own colours, not the chart palette's - boxes, lines and crosses in its heading ink, boxes on its box
  ground with a shadow, names in its link colour, commanders and places muted (`EWikiInk.Heading`, `Link`, `Ground`;
  the painter's `PageInks`); a saved page's grey lines on white, names `#3366cc`, in a `div` that scrolls across. Laid
  out at its own width, not the page's, and drawn in a strip that scrolls across where it is wider (section 4, *Order
  of battle*). The base game's 1942 Germany, its default view 3,627 by 504 units, all open 8,356 by 878; BlackICE's
  1952 USA 701 by 286 and 153 shapes as it opens (0.1 ms; 8 ms the code's first run), all open 77,290 by 1,006 and
  37,941 shapes (2.7 ms; 25 ms the first), its page 127 ms made the second time.
  **A unit's box is tinted by its kind** (9 December 2026): over its ground the same rectangle in `EWikiInk.Tint`, the
  kind (`EWikiUnitTint`) in its `Colour`, which each renderer turns into a faint wash of its own - the window's hues in
  one place (`CWikiChartPainter.Tint`: headquarters `#c9a03c`, land `#609640`, naval `#3d6fb6`, air `#38aac8`, at 18 per
  cent on a light page and 24 on a dark one, where a wash shows less), a saved page's in `CWikiHtmlColours.Tints` (the
  encyclopedia's the same hues at 18 per cent; a page saved from the window takes the window's for its look). The
  names in the boxes keep their colour and read as they did. The key under the tree is laid out with it, so the
  window and a saved page draw the same. BlackICE's 1952 `wiki://oob/USA` with it: 701 by 312 units and 173 shapes as
  it opens, its key naming all four kinds; all open 77,290 by 1,032 and 40,523 shapes.

**The painter passes over shapes outside the draw list's clip** (6 December 2026), every chart's: their bounds are
worked out once with the kept points, so a chart as wide as the opened tree costs only what is in sight.

**Sparklines** (`CWikiSpark`, `CWikiRun.Spark`): a word-sized line set in running text after the figure a sentence
states, its last point a red dot - the figure beside it - from nought or its least to its most; it writes no figure of
its own and says what it is on hover. Find, a cell's sort and the text dump read a run's words alone; the dump writes
`[spark: 49 points, 201/316]`.

**What the pages draw with it** (section 4 has each page): a war's **shape** - its high-water mark, the lead in ground
taken, its largest swing, and the Manhattan and worm with its pockets and surrenders marked - and its **calendar**
(`CWikiWarShape`); battles **shaded** on a campaign's men in the field and a unit's strength; a country's losses as a
**rose** (`CWikiLossRose`), its losses against its replacements with its **crossover** marked (`CWikiCrossover`), and
its industry and army as **sparklines** in its lead; the world's industry as a **river of
nations** on the list of countries (`CWikiIndustryRiver`); where a country's divisions went as a **flow** on its order
of battle; and the **day's page** each calendar square opens (`CWikiDayPage`).

**What is exact, and by what rule:**
- *Provinces taken* - a row of `province_controller` from a country on one side of the war to one on the other, each
  counted for the side of the country it went to, as the turn section's ground is (section 4, *War*); a day the
  game's, from its first hour to its last. A bar's figure is the sum of its days'.
- *The high-water mark* - the ground each side held, counted after every change of hands and every joining and leaving
  of the war, by the hour (`CWikiWarShape.HighWater`): the side whose most stands furthest above what it holds at the
  end, where it gave back at least five provinces or a tenth of the ground; the day it first held that most, and - where
  it held as many again after falling below - the day it last did. "Never held as many again" is said of a war over,
  "has not held as many since" of one going on: as of the page's date.
- *The lead* - the first side's provinces taken less the second's since the war began, at each day's end; a day even
  changes nothing. *The largest swing* - of every thirty days in a row, those over which the total moved most, either
  way.
- *A calendar's day* - the war's engagements on land under way that day, an engagement counting on every day it was
  fought in part or whole; the steps are the **quartiles** of the days with any, rounded to two figures, printed in the
  legend (`CWikiWarShape.Steps`).
- *A battle shaded* - the bloodiest on land of **ninety days or fewer** (a battle of months shaded half the chart and
  explained no dip): a campaign's five; a unit's twelve it lost most strength in, all where it fought in fewer.
- *A rose's month* - the record's `losses` rows of the country's divisions whose month it closes, by cause, a point of
  strength a hundred men, each month's figure rounded down once. The table above it rounds its totals once over the
  whole service, so twelve months' figures may add to a few men fewer.
- *Losses and replacements* (`CWikiCrossover`, 2026-12-04) - a month's lost the rose's, every cause; its replaced the
  country's `country_reinforced` row for its divisions (kind 4) whose month it closes: strength regained by
  reinforcement and strength delivered new, each a point a hundred men rounded down once, the two added - a point's
  words give both parts. Only months the record kept replacements in are drawn, from the first in which the country
  lost or put back anything; a month recorded with no row of the country's is nought. **They end with the country's
  life** (`CWikiCrossover.Months`, 6 December 2026), as its IC, manpower and stock charts do: at the last month the
  record wrote anything of its divisions - a `country_reinforced` row for them, which a country holding land has every
  month, a nought among them, or a division's loss - and never past the month of its annexation
  (`CWikiLifetime.Ended`); a country standing runs to the last month recorded, as before, and the crossover's run "to
  the end" is to that end. BlackICE's 1952 save, `wiki://country/SPR` (annexed 10 March 1937): 15 points, January 1936
  to March 1937, where it drew 192, to January 1952, the last of them 0 and 0. Reinforcement is the paying
  country's, so a lender's divisions lent abroad are on its side of the line and their losses on the borrower's.
- *A crossover* - the first month of the last run of months, reaching the last month recorded, in each of which the
  men lost were more than the men put back, where a month before the run was not so and the run is **three months or
  more** (`LeastRun`): a diamond mark at its month, the run shaded, its words "From March 1942 its divisions lost more
  men than were put back into them, every month to December 1944". A country losing more from its first month has
  none - there was nothing to cross - nor one whose last month put back as many as it lost. Before 4 December 2026 the
  record kept no replacements, and the chart was left out.
- *A stream's month* - `country_month`'s industrial capacity on the first of the month, whole IC; the river's "Other
  countries" the sum of the rest.
- *A sparkline's last point* - the figure the sentence states: the country page's appends today's IC and men to the
  months' figures, so its dot is the lead's.

**Left out, and why:**
- **Capitals on the bars.** A capital that fell would be a mark. The record keeps where a country's capital was from 4
  December 2026 (`capital_moved`, `CWikiCapitals.At`), so a mark could be exact for a record that kept it - and left out
  of one that did not, where today's capital would mark the wrong province for a country that moved it. Not drawn yet.
- **Acts** - the playthrough cut at war starts, surrenders and long lulls. Every cut is exact, but the acts made of
  them read as a list of the course timeline's own entries; left for a page that has more to say of each.
- **Minard's march** needs the map: a band as wide as a formation's men along its headquarters' road, on the map scene
  (section 5a) as a **band** layer - points each with a width, drawn by the window's overlay as a strip and skipped by
  any renderer that does not know it - built from `unit_moved` of the headquarters and the men under it at each month's
  turn (`unit_parent` for who was under it, `unit_month` for their strength), its widths exact at the month's turns alone
  and drawn smooth between; a temperature strip under it needs a daily `hq_day` table (province, men, temperature).
  Nothing was asked of the map scene in this round; this is what it would need.
- **Daily-loss ridgelines** - the losses are a month's figure in the record; a day's would be the engagements that ended
  that day, which lumps a long engagement's losses on its last day. Not drawn until a daily figure is kept.
- **A theatre in the Sankey** - a middle column, the theatre each division served most in, needs a rule
  printed first (most months at a month's turn, ties to the earlier): left for a later round.
- **Commander lifelines** - left for the commanders' list.

## 6. Modding the Wiki

The Wiki is open to mods: what a mod adds appears in it beside the Wiki's own pages, with no change to the engine. This
section is the modder's guide; it is also the spec of what the engine does with what a mod gives.

### 6.1 Before you start

- **An enhanced game only.** The Wiki exists only in an enhanced game, and so does everything below: a mod switches it
  on with `common/openhoi_enhanced.txt`, which may be empty (`docs/enhanced.md`). The original never reads that file.
- **Everything is Lua and localisation, in folders the original never opens:**

  | what | where |
  | --- | --- |
  | utility pages (the mod window's) | `script/openhoi/windows/`, any depth (`modwindows.md`) |
  | articles and additions to the Wiki's pages | `script/openhoi/wiki/`, any depth |
  | their texts | a `.csv` of `localisation/openhoi/` |

- **A file being there is all it takes.** Nothing registers pages or articles in one file. A submod adds one by adding
  its file, and replaces one by shipping a file at the same path. A file is named by its path below its folder,
  without `.lua` (`help/fuel`). Letters, digits, `-` and `_` only; a file named otherwise is reported and skipped.
- **The engine words nothing of yours.** Titles and categories are localisation keys; what an article says is its own
  text.
- **Errors go to the log** as `LUA Error: ...` lines, and never stop the game. A file that fails to load is no article.
  An article whose `Build` fails is shown as "There is no page at ...". An addition whose `Build` fails adds nothing.
- **The Lua runs in the screens' Lua state**, the one the mod window's pages use, with the install's scripts loaded.
  A game whose folders hold no file in either folder starts no Lua for the Wiki.

### 6.2 The mod window's pages are already in the Wiki

Every page of `script/openhoi/windows/` (`modwindows.md`) is also a page of the Wiki, at `wiki://page/` and its name -
`wiki://page/country_info/conversion`. **There is nothing to change.** BlackICE's utility - Setup, Country Info, Game
Info, Inspector, Stats, Options, Help - is in the Wiki as it is, and stays in its own window on Insert.

- **Drawn the same way in both places.** The page's own `Draw` draws it inside the Wiki. Its `Collect` gathers as the
  page opens and then every two seconds while it is shown, never while the game's hours run. What it orders is posted
  as the player's orders are.
- **Where it is listed.** By its `group` (its tab), in that tab's order:
  - at `wiki://pages`, "Mods' pages", all tabs: a lead that counts them ("The mods add five pages in three groups."),
    and each tab a section with a narrow table of its pages - the title, a link, and "Window page" or "Article";
  - at `wiki://pages/<group key>`, one tab, the same, its line under the title leading back to all of them;
  - in the main page's "From the mods" box, a list of the tabs with their counts muted, and a link to them all;
  - in search, by its localised title.
- **Settings.** A page that reads or sets the mod window's settings (`OpenHOI3.Window`) reaches the same settings from
  the Wiki.
- **Only for a country played.** In a game watched with nobody played, a window page says it needs a country.
- **A native page** (one with `window = ...`, filling an element of a game screen) is not a page of the Wiki.

### 6.3 Opening the Wiki from a page

`OpenHOI3.Wiki.Open(address)`, called while a page draws - in its window or in the Wiki - shows the Wiki at that page:

    if ImGui.SmallButton("Wiki##" .. id) then
        OpenHOI3.Wiki.Open("wiki://leader/" .. id)   -- a general in an Inspector list, opened at his record
    end

The addresses are listed in 6.6. One the Wiki does not know shows "There is no page at ...".

The ask is taken by the Wiki's window, once a frame, while the game runs no hours - showing the Wiki goes on to make its
page - and only from a Lua state of the screens already made: a page that asked was drawn, and drawing it made the
state, so a game whose Wiki and mod windows are never opened never makes it for the asking (`CSession` hands the window
a second accessor that answers the state as it stands). An ask made while hours run waits in the state until they stop.
An address that is a URL command (`wiki://export/...`, section 5) saves only where the system's save dialog asks the
player where; with no dialog it saves nothing and says so.

### 6.4 Writing an article

A file of `script/openhoi/wiki/` returns a table. It is run once, as the Wiki first asks; what it declares `local` is
its own:

    return {
        title = "BICE_WIKI_FUEL",          -- its title, a localisation key; the file's name where none is given
        category = "BICE_GROUP_HELP",      -- the box it is listed in; a window tab's group key puts it beside that tab's pages
        order = 20,                        -- its place in that box, lowest first, then by name
        Build = function(player, id)
            return { ... }                 -- what the page holds, below
        end,
    }

It is the page `wiki://article/` and its name (`wiki://article/help/fuel`), listed with the window pages (6.2).

**`Build(player, id)`** is asked each time the page is made: when it is opened, and on Refresh. It always runs while
the game runs no hours, so it may read the game. `player` is the tag of the country played, or `""` in a game watched;
`id` is `""` for an article (6.5 gives it meaning). It answers a table; every field may be left out:

| field | what |
| --- | --- |
| `lead` | the opening text, under the title |
| `infobox` | rows of the box on the right: `{ "Label", "Value" }` a row, `"Label"` alone a heading band |
| `sections` | a list of sections, in order |

and each section:

| field | what |
| --- | --- |
| `heading` | its heading |
| `text` | a paragraph, or a list of paragraphs |
| `table` | `{ columns = { "A", "B" }, rows = { { "1", "x" }, ... } }`: a column whose every cell is a number is right-aligned; the first 64 columns are shown, and no cell past them |
| `statistics` | `true` to put the section in the page's statistics chapter, at the end, rather than in its body |

**Links.** Any text - lead, infobox, paragraph, table cell - may link to a page as an encyclopedia's source does:
`[[wiki://leader/272|von Arnim]]`; or `[[wiki://country/GER]]`, where the page's own name will do (a country's, a
leader's, a unit's, a province's, a war's, a battle's). A link to an address the Wiki does not know is drawn as plain
words. Line breaks and tabs in a text are kept. A link to a URL command (`[[wiki://export/page?page=country/GER|Save
it]]`) is the mod's: it saves only where the system's save dialog asks the player where, and its hover says so
(section 5, *URL commands*).

### 6.5 Adding to the Wiki's own pages

An article with `extends` is no page of its own. Its `Build(player, id)` is asked for every page of that kind, as the
page is made, and the sections it answers are added after the page's own (or to its statistics, with `statistics =
true`). Its `lead` and `infobox` are not used.

    return {
        extends = "country",
        Build = function(player, id)        -- id: the country's tag
            return { sections = { { heading = "Fuel", text = "..." } } }
        end,
    }

`extends` names the kind as the addresses do, and `id` is that address's id:

| `extends` | `id` | | `extends` | `id` |
| --- | --- | --- | --- | --- |
| `country` | its tag, `GER` | | `campaign` | its first battle's number |
| `war` | its number | | `province` | its number |
| `battle` | its first engagement's number | | `pocket` | its number |
| `leader` | its id | | `ship` | its id |
| `unit` | its id | | `minister` | its country and number, `GER-1` |
| `main` | `""` | | `countries`, `battles` | `""`, or `war-5` / `campaign-2206` |

### 6.6 The addresses

`wiki://main`, `wiki://countries`, `wiki://pages` (and `wiki://pages/<key>`), `wiki://search/<text>` (section 3), and
`wiki://<kind>/<id>` for every kind in 6.5, plus `wiki://page/<name>` (a window page) and `wiki://article/<name>` (an article). Ids are the record's own
and the game's - a unit's and a leader's are the ones the game gives them - so a page can build an address from what
it reads.

### 6.7 What an article may read, and the rules

- **The engine's helpers**, the mod window's own (`modwindows.md`, section 6), are bound to the game while an article
  is built: `OpenHOI3.CountryFlags`, `OpenHOI3.CountryVariables`, `OpenHOI3.CountryModifiers`, `OpenHOI3.LeaderDetails`,
  `OpenHOI3.Localise`, and the rest.
- **The playthrough record**, through `OpenHOI3.Playthrough`: `Recording()`, `Find(table, column, value, from, to,
  most)`, `Between(...)`, and the questions `Unit`, `Battle`, `Leader`, `War`, `Country`, `Province`, `Minister`
  (`playthrough.md`, section 6). The tables are listed in `playthrough.md`, section 3.
- **The game's own Lua classes**, as the AI's scripts have them, and the mod's own data functions.
- **An article reads and changes nothing.** What it posts is dropped. Orders belong to a window page, whose button
  posts them as the player's.
- **It is built each time its page is made** - opened, or refreshed - and not otherwise. An addition is built with every
  page of its kind, so keep it quick: a country's page is made in tens of milliseconds, and each addition adds its own
  time.
- **Its text is in the game's character set**, as the mod's tables are: a text an article writes in its Lua is held a
  character a byte, and in a Chinese game - one whose interface files declare `charset = "GB2312"` - it is read as
  GBK, as every text of the page is once the page is finished (`CWikiReading`; `interface.md`, section 6, *Text of
  another character set*). **An article's Lua is saved as UTF-8**, as an editor saves it: each file under
  `script/openhoi/` is made the game's character set as it is read. A mod that writes its Lua in the game's set
  instead - GBK, as its tables - says `lua_encoding = "game"` in its own `common/openhoi_enhanced.txt`; a submod's file
  that says only that leaves its parent's fixes as they were. (2026-12-07, after GitHub issue #10.)

### 6.8 Trying it without touching the install

A test submod can live outside the install, beside a mod it adds to:

1. **A folder of your own as the Documents folder**, given to the engine as `-userdir=<folder>`. As in the original,
   the engine cuts its command line at every `-`, so the folder's path must not contain one (a link to it will do).
2. **A descriptor in that folder's `mod/`**, which the engine lists as the original lists `mod/*.mod`, with the mod's
   own folder as its `path`. A full path is taken as given:

       name = "BlackICE Wiki Test"
       path = "/home/me/OpenHOI3WikiTest/mod/BlackICE Wiki Test"
       dependencies = { "BlackICE 15.1" }

3. **The submod's folder** holds `common/openhoi_enhanced.txt`, `localisation/openhoi/*.csv`, and
   `script/openhoi/windows/...` and `script/openhoi/wiki/...`.
4. **Start the engine with both mods**: `-userdir=<folder> -- --mod="BlackICE 15.1" --mod="BlackICE Wiki Test"
   --country=GER`, or select them in the launcher. Press the top bar's **W** and open `wiki://pages`, or press **Insert** for the
   mod's window.

The player's folder (`Documents/<user_dir>`) does not work for this: on this engine it is not read for game files
(`docs/compatibility.md`, entry 28).

**A worked example**, the test submod made for BlackICE on 2 December - its window page, an article and an addition:

    -- script/openhoi/windows/inspector/active_flags.lua - a window page, so a page of the Wiki too
    local ImGui = OpenHOI3.ImGui
    return {
        title = "WTEST_FLAGS", group = "WTEST_GROUP_INSPECTOR", group_order = 40, order = 10,
        Collect = function(player) return OpenHOI3.CountryFlags(player) end,
        Draw = function(flags, player)
            if ImGui.Button("Open " .. player .. " in the Wiki") then OpenHOI3.Wiki.Open("wiki://country/" .. player) end
            for _, flag in ipairs(flags or {}) do ImGui.Text(flag) end
        end,
    }

    -- script/openhoi/wiki/country_flags.lua - a section on every country's page
    return {
        extends = "country",
        Build = function(player, id)
            local rows = {}
            for _, flag in ipairs(OpenHOI3.CountryFlags(id)) do rows[#rows + 1] = { flag } end
            return { sections = { { heading = "Flags (from the mod)", text = #rows .. " flags are set for [[wiki://country/" .. id .. "]].",
                table = #rows > 0 and { columns = { "Flag" }, rows = rows } or nil } } }
        end,
    }

    -- localisation/openhoi/wiki_test.csv
    WTEST_GROUP_INSPECTOR;Inspector;;;;;;;;;;;;;x
    WTEST_FLAGS;Active Flags;;;;;;;;;;;;;x

### 6.9 Under the hood

The Wiki knows no Lua. It asks two interfaces of `OpenHOI3.Content.Windows`:
- `IModPages`, the mod window's: the pages, gathering, drawing, and the page asked for by `OpenHOI3.Wiki.Open`;
- `IModWiki`, the articles': the entries, and one built.

`CLuaWindows` and `CLuaWiki` (`OpenHOI3.Lua`) answer them. An article's answer leaves the Lua as text, a part a line,
and is read back as `CModWikiContent`, so no Lua value crosses into the engine. `CWikiModPages` turns that into the
Wiki's own pages, and `CWikiMarkup` turns the links into links. In the client, `CWikiWindow` draws a window page through
the mod window's canvas, `CImGuiCanvas`. Both are asked on the frame's thread only, whose Lua state theirs is: a page of
the Wiki's own made on a worker (section 5) is given the lists gathered before it, and an article's sections are added
to it on the frame's thread after.

### 6.10 Story patterns

A mod adds a story pattern (section 4b) as an article with `extends = "stories"`. Its Lua does the sifting - it reads
the record through `OpenHOI3.Playthrough` as any article does (6.7) - and answers its rule and its stories:

    -- script/openhoi/wiki/stories/guards.lua
    return {
        extends = "stories",
        title = "BICE_STORIES_GUARDS",        -- the pattern's name, a localisation key
        Build = function(player, id)
            local stories = {}
            -- ... find them in the record ...
            stories[#stories + 1] = {
                key = "1204",                                       -- tells it from the pattern's other stories
                title = "Guards status of the 7th Rifle Division",
                hook = "the [[wiki://unit/1204]] was made a guards division in its 30th battle",  -- after "… that "
                text = "It was made a guards division on 3 March 1942.",                       -- or a list of sentences
                subject = "wiki://unit/1204",                       -- the page it is told on, and its hook leads to
                open = false,                                       -- still going: shown among the developing stories
                developing = "",                                    -- its line there
            }
            return { definition = "A division made a guards division by the mod's decision.", stories = stories }
        end,
    }

- **Built once for the record as last read**, on the frame's thread as a page is finished (`CWikiStoryMods`), and kept in
  the index beside the engine's patterns - not with every page. A page made before they were gathered has them added
  as it is finished, as it would have had them. A mod's own list, `wiki://stories/mod-…`, gathers them as it is made,
  on the frame's thread (before 4 December 2026 a typed one had no page until another page had gathered them).
- **Where they show**: a hook in "Did you know", drawn among the engine's; the open ones' lines among the developing
  stories; a section on the stories' index with the rule; a section on the subject's page (any kind 6.5 names). A mod's
  story has **no page of its own**: its hook and line lead to its subject, or to the stories' index where it names none.
- **The rule is the mod's to print**: `definition` is shown with every story of it, as the engine's are. The same rules
  hold (6.7): every figure exact, an untranslated key shown as it is, nothing changed in the game.

## 7. Checked

- `WikiTests`: an address read and written; a phrase from a localisation key over its English; counts and their
  nouns, articles, a unit's end; a battle's page from a battle the record told - its name, sides, losses, story and
  order of battle; the main page, for a player and for a game watched; a province's page and a sortable list; search
  by every word, accents aside; a country's government and wars, a politician's page, the countries list.
- `WikiCountryTests`: a country's infobox and lead (government, head of government, no army or alliance row that says
  nothing, "The" before a name that takes it); a war still fought in the present perfect, dated open, no casualties
  table for one war; the history's folds, a day's entries in their order, laws and appointments of a day one entry, an
  event of three days one entry with its muted count, a link to its page, a decision under its event's stem, an
  unlocalised event left out, an option nothing localises by its key; research by folder, a range of levels, a one-level technology unnumbered, firsts in bold, a hidden technology
  counted nowhere.
- `WikiCountryLandTests` (7 December 2026): a country holding no land released by an event - its lead "It held no land
  as the game began, and came into being on ..., when it was released from Germany by the event X.", the event a link,
  "Formed" in its infobox and its history's entry; annexed through an event and released again, "Restored"; its last
  province handed over by its own event, its fate that loss; its land handed over and the country annexed the next
  hour by another event, both named, "earlier that day", the loss before the annexation in its history; another
  release of the hour naming another country by its tag not taken; two that could have done it naming neither; a
  country holding land throughout telling nothing.
- `WikiEventTests` (4 December 2026): an event's page - picture, infobox, lead, background from the files, its text a
  paragraph a line, its options the chosen in bold, its consequences as written (a war declared though at war today,
  `any_owned` and a FROM relation as the script writes them, a modifier's day from the answer's); an option firing
  another event linked both ways; variables filled only where the record gives them (the province's owner that hour,
  not today's; a renamed province, its capital and FROM as written); an event fired four times with its table, an
  answer after a second firing the first's; hidden events nowhere - page, search, category, history; a country's
  history linking each event. `PlaythroughAnswererTests`: `event_answer.by` - the AI's for a country nobody plays and
  a stand-in, a person's by the window, time run out after the hourly pass.
- `OpenHOI3.SaveCheck wiki`, 2026-12-02, after the country page's pass: `wiki://country/GER`, `ENG`, `ITA` of the 1942
  save, and `GER`, `ITA` of a nine-day BlackICE 15.1 game (its daily events one entry each; no research section - every
  technology it gained in those days is a hidden one).
- `WikiReplacementsTests` (4 December 2026): a brigade's end from `brigade_removed` with its reason - rebuilt as another
  type, shattered with its unit - and none for one still in its unit; "Not recorded" for a brigade of a unit gone and
  one gone untold in a record begun before the table, a dash for one the game still holds; a country's months lost
  against put back, its crossover the first of the last run of three or more, none for a shorter run or one from the
  first month, its tips and mark; months before replacements were kept left off and said so; a record with none saying
  they are not recorded; the chart in the country page's statistics. `OpenHOI3.SaveCheck wiki` drew it on the base
  game's 1938 save and BlackICE's of October 1936 (`savecheck.md`).
- `WikiPeopleTests`: a general credited with the battle his division fought under a higher-ranked one, his command at
  the start told; a division's losses the same in its lead, its battles' total and its losses by cause, "one man" not
  "1 men"; a province's history a timeline under its year, its lead's counts; a sea zone's page and a battle in The
  Narrows named with one article.
- `OpenHOI3.SaveCheck wiki <install> <1942 save> ...` on a 1936-1942 game: every kind of page made, its words read
  through. On 2 December three reviewers read 23 pages of it - structure, the record's use and the English - and what
  they found was mended (`openhoi3-experiment/review/` outside the repository).
- `WikiWarTests`: a country's "the" by a state's title in its name ("the People's Republic of China", not "the
  Republican Spain"); a short figure rounded; a battle's five engagements told in three sentences and its engagements'
  table; a war's lead, its course as a timeline, its link to its battles and its losses a side at a time; a list of
  battles by kind; a campaign's lead and course.
- `WikiTests`: a mod's window pages, articles and additions through stand-ins - the index by tab and category, a
  window page as a page, an article's links and figure columns, a section added to a country's page, the main page's
  box, search. `LuaWikiTests`: an article a file, by category and order; one that adds; its content back from the Lua
  with tabs and line breaks whole; a file without `Build` reported; an article reading the game through
  `OpenHOI3.CountryFlags`; a window page's `OpenHOI3.Wiki.Open`.
- `WikiFrontTests`: the main page's featured battle counted once ("in one engagement"), a skirmish not featured, the
  news as a timeline of short dates, the wars and the great powers as narrow tables; the countries in two tables with
  no infobox, a muted dash for nothing, the annexed with when and by whom; a name typed whole first in search, the
  results page and its address, spaces escaped or not; the mods' index as tables, a group's page leading back, the main
  page's box a list.
- `WikiContentTests`: what a division inflicted, beside what it lost, in its lead, infobox and battles' table, and a
  ratio's words and its bounds; a commander's side's inflicted and lost, and his record by ground, weather and season,
  none for fewer than five battles decided; a country's enemies each way, a column of nothing left out; how a war
  turned - its sentence, the ground each side held a month, the battles each won - and none for a war one battle short.
- `OpenHOI3.SaveCheck wiki`, 2026-12-02, after the content pass: of the 1942 save `wiki://war/2`...`8` (a turn told for
  the Spanish civil war, the War of Japanese Aggression and the War of German Aggression; none for the first, of 17
  land battles over four months), `wiki://country/GER`, `ENG`, `wiki://leader/272` and `101349` (an airman, no record by
  circumstance), `wiki://unit/8599` and `20500`; of the nine-day BlackICE game `wiki://country/ITA`, `wiki://war/2` (too
  short for a turn) and the divisions of the Battle of Hancheng (a ratio past twenty to one unsaid).
- `WikiPactsTests` (2026-12-04): a country's foreign relations - a guarantee by its own date, an alliance "by" the
  record's first day, a NAP a declaration ended - a war's course with that NAP's end at its outbreak, a day's events with
  its signing, a war's aftermath with the war's own goal enforced and an annexation told by it, a peace told by who
  offered it in place of each side's making peace, a pact's story only where a country of it has industry enough, and a
  record without pact rows saying "Not recorded" on the country's page and of the war's capitulation, guessing nothing.
  `WikiPaperStoryTests` gathers a pact's story among every kind.
- `WikiSettlementTests`: a war ended by an annexation - its result, territorial changes, the aftermath's sentence, a
  surrender with no share occupied told without one, and each country's gains with the most valuable province; a peace
  named after the gainer's capital, and a white peace; a country's home front, its paragraph and its charts, a party
  under 5% no line. `OpenHOI3.SaveCheck wiki`, 2026-12-02, a 1936 game's save of 1 January 1940: "Ethiopian defeat;
  Ethiopia made a puppet of Italy", "Victory of Nationalist Spain; Republican Spain annexed", "Shanxi defeat; Shanxi
  annexed by Japan", the German war's two surrenders and Denmark's islands gone to the United Kingdom; Germany's and
  Republican Spain's home fronts.
- In the client, 2026-12-02, BlackICE 15.1 with the test submod of 6.8 as Germany: `wiki://pages` listing its three
  window pages by tab and its article; a window page drawn in the Wiki by its Lua. BlackICE's own utility pages wait
  for the mod's files.
- In the client, 2026-12-02, the 1942 save loaded as Germany: every kind of page drawn and looked at; `--click` on the
  top bar's button opening the window. **A scripted click does not reach the library's window** (`modwindows.md`,
  section 8): links, an event's text, back and forward, sorting, the address box and search are tried by hand.
- `WikiClickTests`: the address an element makes, none from nothing; a ship's page by its brigade and none for a land
  or air brigade; a battle's page once the record has numbered it, its province's before and in a faithful game; a
  begun battle's message finding the number later, a decided one's carrying it; a message of no battle opening its
  unit, province or first country in that order.
- `WikiUnitPageTests`: a unit's headquarters the one it was made under, none once detached; a headquarters' attrition
  alone with no "another", its theatre and the battles of the divisions under it at any depth; subordinate stays joined
  within a week, a short one and a unit of nothing left out; a division's names, commanders with dates, brigades,
  theatre and front, the provinces it took, its record and organisation dealt; the order of merit equal to the page's
  total, a battle at a time; a raider's convoy ships apart from the warship it sank out of a battle, its table by
  country, its ports, a convoy's ship with no page and in no category, the raiders' list's words; a wing's counter and
  make-up now, its battles by kind, what it sank, its bases, the enemy's losses, the group named on the sunk ship's
  page; a merged unit's target and a pocket's loss; a trait the localisation lacks named by its key.
- `dotnet tools/OpenHOI3.SaveCheck ... wiki` on the BlackICE game of 1936-1948 (1 January 1948), 3 December 2026: the
  Thor (HSK-4) "Convoy ships sunk: 1,116", the raids by country, the convoy ships a month; the 2nd Nav Air wing's five
  submarines sunk in port strikes (the report that it sank the Thor was mistaken: the group that did, USN Patrol
  Bombing Wing 3, was the 3rd Nav Air wing's that day); the O.K.H.'s 1,517 subordinate stays, its divisions' 2,744
  battles, its theatre; the 255th Indian Tank Brigade's 328,947 on its page and the list; `fleets-ENG` 3,081 pages;
  `wiki://ship/120773` no page. Built warm, a unit page in 1-60 ms; the first headquarters' page builds the command
  pass with the page, the O.K.H.'s 562 ms cold and 57 ms warm.
- In the client, 2026-12-02, with `--click=` and its Alt (`a` before a point): in the 1942 save as Germany an Alt and a
  click on the 169. Infanterie-Division's counter opened `wiki://unit/22009` and selected nothing, where a plain click
  selected it; on its panel, the 17th Corps' parent row opened the corps' page and left the division selected, the
  portrait its leader's (`wiki://leader/993`); the province view, its owner's flag, the top bar's flag, an outliner
  row and a message log row each opened theirs, and an Alt and a click on a province opened its page with no province
  view. In a new 1936 game, faithful, an Alt and a click on a division selected it as a plain click did.
- `WikiMapSceneTests` (section 5a): an encirclement's moment painted to the very bytes the painter gave its frame of
  roles before scenes - the old painter kept word for word in the test, on a raster made by hand of land, sea, a pixel of
  no province and a province no frame names, at six sizes and views up to 960 by 640; a frame of roles alone the same; a
  layer the painter does not know skipped, the scene's layers under the moment's; borders' thin, strong, stressed and
  absent lines; a later fill over an earlier, a colour of the page's own; a strip of a scene a frame a moment, its legend
  the role shades. `WikiPocketMapTests` unchanged.
- `WikiMapModeTests` (section 5a, 4 December 2026): an encirclement's side - the encircler's first, its ally's, the
  trapped country's, a neutral's none, nobody's none - and the roles following them; each province's holder, side and
  role read back from a moment; each mode's colour of the pocket, the sides' land, a neutral's, nobody's (the political
  map's 0x99, faded to 193 in the mixed) and the sea, the mixed mode's fades worked by hand; the lines alike in every
  mode, the pocket's edge strong inside one holder's land; the legend a mode shows; the painter's roles mode the very
  bytes of the painter before modes, its political mode a holder's colour; the raster cut north at the top, its lines to
  the east and south and none past the view's edge, its palette a province's colour at its id.
- The window's renderer, 4 December 2026, on the vanilla 1940 save's Kassala pocket (`wiki://pocket/12`, a 453 by 302
  view) with `--wikitry=mapmode:...` and `mapzoom:4`: each mode drawn at its block's size with the colours the painted
  picture gives (the SaveCheck tool's `maps=` beside it), the pocket's edge strong in the political mode, the lines one
  and two screen pixels wide at four times the zoom, where the painted picture's pixels had grown four times; the mode
  buttons over the strip and the legend following the mode. The provinces' edges keep the raster's steps when zoomed:
  smooth ones need the outlines traced, which is not built. It was still pixelated and unlike the game's
  map - so the next item, and that renderer kept only as the flat fallback, its zoom gone.
- The window's maps through the map's surface, 4 December 2026 (section 5a), the same pocket in each mode and the
  BlackICE GitHub 1941 save's Mati pocket (`wiki://pocket/13`, formed 3 November 1939, six divisions), each beside a
  screenshot of the game's own map there in the political mode: the land's terrain under the colours, the rivers, the
  coast's beaches, the sea's water and its zones' faint lines, a province's grey line and a country's red dashes, as the
  game's map draws them - BlackICE's own terrain and water shaders in its. The political mode's colours are the scene's
  holders on the day: Kassala's pocket in British pink inside Sudan, where the game's map of 1 January 1940 has its
  own; brighter than the game's map, which halves what the player knows below 2. The framing the painted picture's.
  Not checked by hand: a view across the map's seam in the window (a unit's, a commander's, a country's and a province's may run across it since 7 December 2026: the pictures the tool paints were looked at, not the window's, which aims the surface's camera past the edge as the game's own map does).
- `OpenHOI3.SaveCheck wiki`, 3 December 2026, the encirclements' pages before the scene and after it, each frame's
  picture checksummed at 960 by 640, 480 by 320 and 37 by 23 (a check of that day, not kept in the tool): every pocket of
  the vanilla 1940 save (3 frames) and of the 1942 save (9), and nine of BlackICE 15.1's 1942 save (27) - 39 frames, 39
  sums alike, the pages' text word for word the same.
- `WikiPageMapTests` (section 5a, 4 December 2026), on a strip of eight provinces and a sea written in the test: a unit's
  overview - its whole road, where it began, its counter now, its two battles won marked and linked - and its slider, a
  moment a step, the road, counter, battles and land cut at each hour (Danzig its enemy's before the war's day 10, none's
  before; taken by its side the hour it moved in; a battle still fought marked as such at that hour); a wing's bases,
  its flight of three hours left out; a road across the seam broken in two (since 7 December 2026, a unit's road across it framed the short way round, its places at their copies beyond the edge, its counter in the view; the widest gap cut, a tie kept; a step across the seam opposite a view two pieces off its edges; a view across the seam grown still across it, a war's kept inside); a commander's battles and a command's road;
  several battles of one outcome one mark with their count; a province's location map, its rings by land alone, and a
  sea zone's; a country's land counted at its largest, today and its last (Sweden's the hour before its last province
  passed); a war's start, each side's largest and today, the front stressed, a war not seen to begin shown from its
  first joining; a scene of nothing timed drawn from its own layers; a changes layer cut at an hour and applied in order.
- `OpenHOI3.SaveCheck wiki ... maps=`, 4 December 2026, the scenes beside the pictures painted and sketched, looked at by
  eye. Vanilla 1940 (`Wiki-1940.hoi3`): the 1a Escuadra Aérea (`wiki://unit/4067`, a wing - 20 bases, 81 battles, all
  undecided, as 43 marks with their counts), von Richthofen (`leader/3493`, its road as his command's), Berlin
  (`province/1861`), the Winter War (`war/6`: first shown as its countries joined on 30 November 1939, Finland's side at
  its largest then with 166 provinces, the Soviet Union's on 24 December 1939 with 2,933) and Germany (`country/GER`: 511
  provinces on 21 September 1939, 474 on 1 January 1940). BlackICE GitHub 1942 (`bice1950/saves/1942.hoi3`): the 1a
  Brigada de Ejercito (`unit/14026`, a Cuban brigade from Havana round Africa to Hong Kong - 308 steps, 7,928 changes of
  land; its road broken at the seam), the Dai-11 Shidan (`unit/31094`, 15 steps, shattered at Hangzhou), the 3rd L-SS
  Navy (`unit/55540`, a fleet of 465 steps through the North Sea and Biscay), the second German-Soviet war (`war/12`,
  drawn about Europe, Japan's Manchurian front left out of the view), the world war (`war/5`, drawn about the world),
  Germany (1,156 provinces on 26 November 1941) and Poland (178 on 5 October 1938, its last province held to 16 June
  1941). **Build times**, the scenes alone on a record read afresh (its tables' caches made in the build) and again: the
  Cuban brigade 187 and 85 ms (the slider's changes of land over a view of the world), the fleet 77 and 7, the Japanese
  division 71 and 1, the wars 76 and 82 (10 and 12 again; each side's largest walking every change of hands), Germany 7,
  a province under 1. A page's build with them: the brigade's 420 ms, the wars' some 240.
- `OpenHOI3.SaveCheck wiki ... maps=`, 7 December 2026, the framing across the seam (section 5a), each map painted by
  the build before it and after it and looked at. BlackICE GitHub 1952 (`final1952/saves/1952.hoi3`, `player=USA`): the
  Philippine Division (`unit/4936`) from x 1,188 - the Atlantic to India, Clark Field and the Pacific out of sight - to
  x 4,390, its 3,240 by 2,160 running 2,014 past the edge: Manila, the crossing by Hawaii, Acapulco, Panama and the
  east coast in one road, its counter at Detroit; the slider's map alike. The 43rd Sub Navy (`unit/49710`), the 246th
  and 181st Ftr Air wings (`unit/308352`, `unit/69979`) and Momyer (`leader/606366`) were framed so too, and now over
  the Pacific. Left about their land rather than pushed in from the edge: the 24th 'Hawaiian' Division (`unit/4911`,
  from x 0 to 5,407, Hawaii now inside), the 6th AV Navy (`unit/66553`, Africa no longer beside its west Pacific), the
  62 Kaigunkugeki no Hikodan (`unit/134849`), Katagiri (`leader/103351`, Japan's waters, not Europe), Wake Island
  (`province/10664`) and the Soviet Union (`country/SOV`). The same views as before: the Guam Garrison, a USMC defence
  division, two Japanese divisions, Spruance (his roads round the world, the shorter way between the edges), Coulter,
  Honolulu, the USA and Japan; and in Europe the 218th Mar and 5th Arm Divisions (`unit/307424`, `unit/275186`, the
  latter's picture byte for byte). Vanilla 1942 (`final/vanilla/saves/1942.hoi3`): the 3. Panzer-Division (`unit/9`, byte for byte), the 6.
  Hoheishidan and two US Marine divisions, their views unchanged.
- `tests/OpenHOI3.Tests/Interface/WikiLineageTests.cs` (section 4.1): a division's lineage - three days under an army no
  assignment, the corps' stay going on through them - its honours and which is bold, its assignments with the army above,
  its war diary line by line with its quiet days, a fleet's patrol, the month by month, a battle's opposing forces, a
  province's rulers taken in the battle ended in the hour, its units and worst day, the edit war in trivia alone, a
  siege of 45 days with its hatnotes (its page gone since 6 December 2026), and the lists of places. `OpenHOI3.SaveCheck wiki`, 4 December 2026, on the base
  game to 1940 and BlackICE to 1945: the 14. Panzer-Division's and the 21. Panzer-Division's diaries, honours (47) and
  lineage, the II. Unterseebootsflotte's six patrols, the First Battle of Pinerolo's opposing forces, Pinerolo's rulers.
- **Build times of a commander's and a province's page** (2026-12-04, `OpenHOI3.SaveCheck wiki` on BlackICE GitHub's
  1945, the pages dumped before and after and the same to the byte, and on the base game's 1940): a commander's page took
  10 to 12 seconds, the game held behind the spinner all the while - the infobox's campaigns asked a war's campaigns
  once for each of his battles, and `CWikiRecord.Campaigns` worked the war's land battles out again every time, its cache
  read only after, with each group's end found by going through the group again at each of its engagements. The
  campaigns and the sideshows left out are now made once a war for a reading of the record, and a group's end is kept as
  it grows. Keppler's page (86 battles) is 0.2 to 0.3 s on a record another page has read, Hube's and von Weichs's after
  it under 15 ms, and about 1.4 s on a record read afresh - the reading, the record book, the categories and the stories
  made in it, which a battle's page read first pays the same. The stories told on a subject's page (section 4b) are
  sifted for it alone: the clean sweeps, told on no subject's page and a third of a second on BlackICE, wait for the
  stories' own pages, and a commander's or a unit's opponents are counted by number and named once. A province's
  units seen there read every row of `unit_moved`, whose province column has no index, and its airfield every air
  wing's road: the record now keeps the rows by province, read once (`CWikiRecord.MovedTo`), and reads only the roads of
  wings made or moved there - 150 ms a province became about 40. The record book's first build (`wiki://records`) is
  about 1.4 s where it was 1.7, its battles' ends asked once and the columns found once a table, not once a row.
  `WikiSpeedTests`: the rows by province as the table's own reading gives them, growing with it, and a war's campaigns
  and sideshows the same asked twice.
- **The stories on a page read afresh** (2026-12-04). The record is read again whenever it has grown -
  in BlackICE every hour - and with it the stories; a subject's page sifts only the patterns that can name a page of
  its kind (`CWikiStoryPattern.SubjectKinds`): a commander's, a country's, a war's, an encirclement's or a campaign's
  sifts none, a ship's the ships' two, a province's the returns and capitals, a battle's the unbeaten and giant-killers,
  a unit's the four that name units. A link's preview, which shows no story, sifts none (`CWikiMaking.Preview`): the
  page made for it is kept for previews alone, and the tab that opens it has it made whole. The sieges are worked out
  once for a reading at an hour, the sieges' and encirclements' patterns, a province's history and the lists sharing
  them. **Not done: keeping the sift from one reading to the next.** The stories read the hour as well as the rows - a
  battle over a week after its last engagement, an open siege's or encirclement's days, a ship's fleet now - so stories
  kept from an earlier reading could say what is no longer so beside the page's own figures; a sift kept for the day,
  as the window keeps its pages, is left open. `WikiStoriesTests`: each pattern's subjects of the
  kinds it says, a page told what the whole sift tells it, and a preview's page without the story its whole page has.
- **A war's pages, the first page after an hour, and the comparisons** (4 December 2026; release builds, a scratch
  harness that crawls the pages from some 60 seeds, up to eight of each kind, on one `CWiki`, and makes others on a new
  one; BlackICE GitHub's save of 1 January 1945 and the base game's of 1 January 1942, every page's text, links and all
  rows, the same to the byte before and after). A battle's camps (`CWikiRecord.CampCountries`) walked every engagement
  of the battle at each asking, and the war's navbox and page asked it for both camps of every engagement of the war: it
  is now kept for each battle and camp, a copy handed out; a war's engagements are sorted once for every war; the
  navbox finds a theatre month by halving, not by a sorted set's view counted through for each engagement; a war's
  headquarters' commanders find their columns once, not on each of `unit_leader`'s 4.5 million rows. The battles'
  index (`Fill`) keys a place by a number, not a string made for each engagement, and counts the camps without lists;
  the capitals are gathered once, not walked for each land battle's name. A comparison's two past records keep a
  category index each, where one index was made again for each side of every comparison. On the 1945 save, made again
  on a page already read: `war/5`, the world war, 2.8 s became 0.4; a battle's page 1.2 to 1.4 s became 0.1 to 0.2
  (`battle/58811` 1,359 ms to 200), a campaign's 1.3 s to 0.13 to 0.19, an encirclement's 1.26 s to 0.14, `war/12`
  485 ms to 228, a comparison 310 ms to 195; the whole crawl, 254 pages, 33.0 s to 15.7. On a record read afresh, the
  main page 2.2 s became 1.7, a comparison of two new days 1.05 s about 0.9; and with the record warmed ahead of the
  pages (section 5) the first page after the hours played costs what one made warm does. The 1942 base-game save was
  fast before and is the same. **Not done: an index grown with the record.** The tables only grow and `Fill` reads them
  in order, but an engagement still being fought, a battle's end and the names numbered at a place all change as rows
  come, and a past record reads the rows its engagements' ends wrote later; read afresh, they cannot be wrong.
  `WikiRecordWarmTests`: a battle's camps when the second engagement's attackers are the first's defenders, each list the
  caller's own, and the pages the same made warm or not.
- `WikiWarSidesTests` (4 December 2026, section 4): a country that changed sides - its spans, `SideAt` and `SideIn`,
  one gone to the other side within an hour keeping the side it joined,
  `AtWarAt`, its losses by side, the casualties table's two rows for it and the side totals, the lead and the infobox,
  its own page's two rows of the war, "It is at war with" its enemies of the page's hour, today and as of a day on the
  other side, and the squares seen from the side the player was on then (the side that began it for a game watched); a
  war whose battles went to an earlier one - the lead, no casualties band, its list of battles; a side named for the
  whole war, by its faction and by its opener where it has none. `WikiFigureTests`: no attrition anywhere on a war's
  page. `WikiAgreementTests`: the spans of a country that left a war and joined again. `WikiPocketMapTests`:
  `CloseColours`.
- **The main page's lead and a campaign's men and pockets** (5 December 2026, section 4). `OpenHOI3.SaveCheck wiki`:
  on BlackICE GitHub's 1952 save as the USA's player, the Italian campaign (Gioia Tauro, `wiki://campaign/37248`) has
  **352,542 | 431,125 men** at its start, 1 April 1942 (9,067,697 | 10,033,260 before); *Men in the field* 87 turns,
  the first (1 March 1942) 319,714 | 46, the last 938,255 | 2,516,786 (it had ended with the USA's side at 16.7M); its
  map's most, 1 February 1945, 4,612,402 | 2,150,716. Ten encirclements, the largest the Galatina pocket (518,732 men,
  the USA's, by Italy), then Lauria; the Egyptian and Somali pockets gone. Those in France and the Netherlands remain
  (Hazebrouck, Tilburg, Le Puy en Velay, Manosque, Marignane, Albertville, 's Hertogenbosch twice) because the
  campaign's own battles reach there - the Fourth Battle of Brest among its five bloodiest - a matter of grouping, not
  of this rule. On the vanilla 1942 save the Ethiopian campaign (`wiki://campaign/1`) has 119,980 | 59,759 at its start
  and the Chinese (`wiki://campaign/62`) 11,243 | 205,326 and one pocket, Yangyuan. Tests: `WikiFrontTests`' main page
  - the line under the title with its "your" italic, the centred two-line lead, the player's flag and link, none in a
  game watched; `WikiTests`' main page counts, its strings updated; `WikiAgreementTests`, a campaign's men in the field
  now with a map (Warszawa beside Berlin, London and Lodz only), the same figures, Italy's men in Roma - in the war again
  on 1 October - not counted as not beside it, and the dated strength label; and the new
  `A_campaigns_encirclements_are_those_of_its_area` - a pocket beside its battles' province kept, one away from it left
  out, one formed away that the record wrote reaching beside it kept, the war's page listing all.
- **The second polish round** (6 December 2026; sections 1, 4, 5, 5a and 5b). `OpenHOI3.SaveCheck wiki` on the base
  game's 1942 save and on BlackICE GitHub's 1952 save as the USA's player, every figure quoted in those sections from
  them: About the Wiki's how-to first, the lists' new lead and the main page's foot line; a province's hatnote, State,
  Region, Continent, picture and History, and the disambiguation page's two Berlins; battles 1448, 1451, 1461, 96377 and
  177745 (the engagement shown, the arrows, the caption, the lead's campaign), pockets 1-3, 30, 34 and 93 (the
  captions, the siege's sentence, the longest-siege story), `wiki://siege/1` leading to the Yangyuan pocket and
  `wiki://talk/siege/1` to its talk; ship 81716 and the lists of
  shipwrecks, battle 64813's losses; commander 6547's career, unit 240901's brigades and lands, the versus pages
  `country-GER-SOV`, `leader-6547-13416`, `unit-240901-63330` and battle 152399's *See also*; `wiki://oob/USA` and
  `GER` as trees, `wiki://country/SPR`'s losses and replacements; wars 1, 5 and 11, campaigns 1, 3351 and 37248, the
  lists `battles/war-1`, `battles/war-5` and `battles/campaign-37248`, and `day/1950-02-19`; `html=` and `maps=` on
  campaign 3351 and war 1 (two modes painted, the infobox's map in its mixed). Tests, all under `--filter Wiki`, 620 at
  the last rebase: `WikiSpecialPageTests` (the how-to's four items), `WikiStoriesTests` (the main page's foot line), the
  new `WikiButtonFaceTests` (the face the frames' bevel and ground with every picture and a speck gone, the W the
  pictures' colour, no frame no face), the new `WikiPlacesTests` (hatnote, regions, picture, History), `WikiRecordWarmTests`
  (one more warm step; hatnotes the same warm and cold), `WikiPeopleTests` and `WikiLineageTests` on the province's new
  structure, `WikiOobTests` and `WikiTreeLayoutTests` (the tree's nodes, the list fold, a stacked box, names broken, the
  default's budget, opening and shutting, no two boxes overlapping wholly open, the focus on the top box),
  `WikiReplacementsTests.A_country_gone_mid_record_has_its_months_end_with_its_life_not_the_records`, the length of a
  war (`WikiTests`), a war ended by an event's `end_war` (`WikiPactsTests`), a war's most valuable cities
  (`WikiWarTests`), the brigade list, the battle lands, the versus casualties and the *See also*s; after them
  `WikiBattleMapTests.A_road_read_once_for_a_scene_places_a_unit_as_walking_it_does`, `WikiCampaignLabelTests`' `Peak`
  and `Infobox`, `WikiWindowKeeperTests`, and with the review's fixes (647 under `--filter "Wiki|SaveNotes"`) the versus
  total's keys (`WikiVersusLinksTests`), the siege's redirect and talk (`WikiLineageTests`), a siege's note moved and
  merged (`SaveNotesTests`), the old map modes' names (`WikiTemplatesTests`), a tree's chosen state (`WikiTreeLayoutTests`,
  `WikiOobTests`) and a war's end by the chosen option (`WikiPactsTests`). **A battle's map, read once a road** (section 5a; BlackICE's 1952 save,
  the release build, the largest land battles by units fought over all engagements): battle 111221 (1,000 engagements,
  36,698 unit-engagements) its scene 189 ms before and 6 ms after, its page made warm 488 ms and 306; 111222 (527,
  31,687) 165 and 5, its page 344 and 200; 144924 (945, 14,278) 84 and 4, 251 and 195; 108579 (134, 18,677) 54 and 6,
  163 and 122; 96377 4 and 2; 177745 nought and 1. The infobox's pictures of those six byte for byte the same and their
  pages' text the same; the old walk and the halving set beside each other for every unit of every engagement of one
  land battle in 20 and of the 60 with most engagements, at five hours each, 1,297,150 lookups, none different. A link's
  card builds the same scene and gains the same. The largest battle's page is still some 300 ms made warm, the rest of
  it - its lists, opposing forces and trivia over 1,000 engagements - where the time is now; not profiled. **Not looked at in
  the window**: the engine's button (look, size, the W's place), the card's new line, the tree in each look (its strip,
  plus and minus, the numbered names, whether 17 letters a line overrun a box in a wide face), the career list, the
  versus column's width, the shipwrecks' infoboxes, a campaign's infobox caption and its slider's middle step, and the
  window's place kept from a drag alone.
- **A battle's map where its attackers stood off the land beside it** (9 December 2026; section 5a, *Battle*):
  `WikiBattleMapLandingTests`, on a strip of Caserta, Napoli and a sea sixty pixels wide - an attack from the sea, its
  stack and its arrow's tail twelve pixels off Napoli's point in the sea, not at the sea's own point; attackers in
  Napoli as it began, two and a half counters east of its defenders and no arrow; landed from the sea or dropped out of
  Caserta an hour before, beside the defenders with an arrow from off the coast or from Caserta; and one that walked
  into Napoli the day before, none. BlackICE's 1960 save by `wiki ... arrows`: 834 land battles of 35,527 without an
  arrow, 646 with it (section 5a). Painted by `maps=`: the Fall of Napoli's American stack off the coast south-west of
  Napoli, its arrow ashore; Wake Island's Japanese stack off the island. **Not looked at in the window**: the stacks off
  the coast at the counters' real size, and attackers beside the defenders in a province - whether two and a half
  counters keeps two wide stacks apart, and whether a small province's neighbour lies under them.
- **A battle's map by the seam, and a defender deployed later** (9 December 2026; section 5a, *Battle*):
  `WikiBattleMapLandingTests` - on the strip turned about the seam, Napoli in columns 0 to 9 and the sea's water
  nearest it across the seam, the offshore point is west of column 0 in the sea, and the close-up runs across the seam,
  both stacks and the arrow inside it at their copies a map's width east, the sea and Napoli in its fills; a second
  Italian division made in Napoli an hour after the engagement began is drawn among its defenders, one made three days
  in is not. Both fail without the change. **Not looked at in the window**: a battle by the seam drawn across it in the
  infobox and in a saved page.
- **A filtered view is the page to its notes and the mods** (9 December 2026; section 4, *Filters*):
  `WikiFilteredIdentityTests` - `wiki://oob/GER?kind=land` keeps its address; its talk is `wiki://talk/oob/GER`; a note
  written on `wiki://oob/GER` is on its talk page and its saved copy's talk section; one written through the view's talk
  is kept under `wiki://oob/GER`, the one note; a talk address holding filters leads to the same; a mod's article adding
  to an order of battle is handed `GER`. `WikiHtmlTests`: two views whose ids differ past forty letters are two files.
  **Not looked at in the window**: the Talk tab on a filtered view, and the search box kept as typed across a filter
  chosen, the page made again and a tab switch.

## 8. The player's own notes

**Ours**, proposed here on 4 December 2026: the player may write on the Wiki - notes on any page, as an encyclopedia's
talk page, and articles of the player's own, a war plan or a campaign diary. What the player writes is never the
Wiki's: every page of it says so, and nothing of it reaches a page of the Wiki's own but the main page's box below.
`Sim/Notes/CPlayerNotes` holds them, `CWikiNotes` makes their pages, `CSaveNotes` keeps them in the save, and
`src/Screens/CWikiWindowNotes.cs` draws and writes them. Tested in `WikiNotesTests` and `SaveNotesTests`.

**In a game whose rule to collect statistics is off** there is no Wiki to write them in (section 1), but they are never
dropped: `CSaveNotes` writes them in any enhanced game that has them, so a save keeps them untouched until the rule is
on again (`PlaythroughRuleTests`). A Talk note kept under a page made no more - a siege's, gone on 6 December 2026 - is
moved to the page its address now leads to as the save is read, merged after that page's own notes where it has any
(`savegame.md`, section 27; section 3, *A kind made no more*). A Talk note kept under a campaign's id of before 7
December 2026 that is no campaign's now - on its page or its list of battles - is moved the same way to the campaign that
holds that battle now, else to its war's page or list (section 3), but by the Wiki, as it reads the record as it stands
afresh (`CWikiFormerCampaigns.MoveNotes`, from `CWiki.Record`), the save's reader knowing nothing of campaigns; never as
of a past day. A note under a campaign's id now is left - a listed campaign's, and (9 December 2026) one **too small
to list now that may yet be listed** (`CWikiRecord.MayYetBeListed`): a campaign of its war, on land or at sea, that can
still take a battle - opened no more than a year before, its land's country not surrendered since, the war not over. A
campaign falls under the quarter of its war's battles as others grow and is listed again as it grows itself; until
then its notes were moved to its war's page the first time it was unlisted, for good. Only one that can take no more
battles can never be listed again - a war's battles only grow, and the quarter with them - and its notes go where its
address leads, its war's page. An old id that is a small campaign's now waits the same, at most a year
(`WikiSeaCampaignTests`: three battles on an island, listed; ten on the mainland, the island's three under a quarter;
seven more on the island, listed again - its page's and its list's notes on it throughout).

- **Talk.** Over every page of the Wiki's two tabs, as an encyclopedia's: "Article", the page, and "Talk", the player's
  notes on it, at `wiki://talk/` and the page's address (`wiki://talk/battle/2206`). A page that has notes has a small
  amber mark beside "Talk", which tells on hover when they were last written. A search's results, a redirect, a
  disambiguation page and the pages of notes themselves have no talk. The talk page is titled "Talk:" and the page's
  title, and under it "Your own notes on *page*, kept in this save; not part of the Wiki's record.
  Last written on *day*." A page with no notes says "You have written nothing here yet."
- **Articles.** The menu's **New article** asks for a name and opens the new article, empty, its box ready to type in.
  `wiki://note/` and the name, which may hold spaces (`%20` in an address typed is read as one) but no slash, nor end in
  @ and a date (`Diary@1940-05-10`, which an address reads as a past day), at most 80 letters, one name to an article
  case aside. An article's address typed in another case than its name, or a talk page's typed with a day, still keeps
  its box open to type in. Its page is the name, with "Your own article, written
  by you and kept in this save; not part of the Wiki's record." under it, then the text. **Rename** asks for the new
  name and moves the tab to it; **Delete** asks again, then goes to the main page. A link to an article's old name opens
  no page: nothing is left behind it.
- **The text** is markup since 4 December 2026 (section 8.1): a line is still a paragraph and an empty line none, and each
  `wiki://` address that begins a word is still a link, reading as typed - an address runs to the next space, without a
  stop, a comma or a bracket at its end, and after `wiki://note/` the longest name of an article the player has is taken
  first, so `wiki://note/Alpine plan` links whole; a word that names no kind of page stays words. A plain note written
  before reads as it did, but for a line that now begins a list or a heading.
- **Writing** is the editor of section 8.1: "Edit" over the page opens its source in a box, Save writes it as a
  revision. Before 4 December 2026 the box stood under the text and leaving it wrote the note; now a page being edited
  stays so while other pages are read, and only Save, Ctrl+S or the session left (`WriteNoteNow`) writes it. The box's
  keys are its own: while it is typed into the window says it is typing (`IsTyping`), and the game, the map's keys and
  the other boxes stand aside as for the address box; Ctrl+S, Ctrl+Z and Escape are taken by the window only while the
  box is typed into, as Ctrl+F is taken (`_Input`). Talk left empty is taken away; an article stays, empty, until
  deleted. A note is written with the game's day; the notes may be written while hours run, as no part of the game, and
  every page that shows them is made again.
- **Found.** Each article by its name in the search ("Your article", with the day it was last written), and the
  category **Your notes**, `wiki://category/your-notes`, of every article and every page with notes, the last written
  first: its name ("Talk:" and the page's title for talk), its kind, the day last written. A page's talk is found by its
  page. The **main page** has a box "Your notes" at the foot of its right column, the five last written with their days
  ("Notes on *page*" for talk) and "All your notes (*n*)" - none where there are no notes.
- **A page saved** (section 5, *Saving a page*) writes the page's notes after everything of the Wiki's, before the line
  it was saved on, in a box of their own headed "Your notes" with "Your own notes on this page, last written on *day*;
  not part of the Wiki's record." A talk page or an article saved is its own page, marked as above. A picture of the
  window is what the window shows.

**Where they are kept, and why.** In the save, so that they go where the game goes - `openhoi_notes`, a block of ours
at the top (`savegame.md`, section 27), written in an enhanced game that has notes. **They are not game state**: no
command writes them, the state's hash leaves them out (tested), a recording neither records nor plays them, and the
replay of a game saved and loaded goes on as it would have - they sit on the game's state (`CGameState.Notes`), as its
place in its recording does, because a save is written from it, but nothing in play reads them. An old save loads with
none; a build without notes reports the block unread and loads the rest.

**Between machines each player's notes are his own, and the simplest design that keeps them so is that a game sent
carries none.** The game that goes between machines (`CSession.NetGameBytes`) is written with the notes set aside, as
its place in the host's recording is; every machine loading a game sent - the host too, at a join or a resync - keeps
the notes of the game it replaces (`Main.LoadNetGame`). So nothing of one player's reaches another's machine, nothing
of them needs the network, a client in step still writes the same bytes as the host and is sent nothing, and a save
holds the notes of the machine that wrote it alone: the host's saves and autosaves the host's, a client's own save -
the save dialog's, or the one written as the host is lost - the client's. Keyed by player in one save was the other
way: but the host would hold a client's notes only if they were sent to it, which the network would have to carry, and
a side file per player and game needs a name for the game that every save of it shares, which there is none of. **What
this does not do**: a game between machines started again from the host's save in a lobby gives the host his notes
and each client none - a client's are in the saves he wrote himself. The lobby's look at a save chosen (`multiplayer.md`,
section 11) sends the file as it is, its writer's notes in it, to be looked at and not loaded. **A playback** loads
its saves the same way (`docs/replay.md`, section 18): it begins with the notes of the first save it loads, and
crossing into the next recording or seeking keeps the notes it has rather than taking each save's - by intent, the
notes being the viewer's for the whole playback.

**Checked**, 4 December 2026, on a copy of the vanilla 1940 save with three notes written into its block - the talk of
the First Battle of Pinerolo and two articles. `OpenHOI3.SaveCheck wiki` gives the talk page, the article, the category
(newest first, "Three pages are in it."), the main page's box and the search ("alpine" finds the article after the
province of that name). In the client (`--screen=wiki:` and `--wikitry=`; `note:edit`, `note:write` and the rest are
the window's `TryNote`): the battle's page with "Article", "Talk" and the amber mark; its talk page; an article, its
Edit, Rename and Delete; its box open with the caret in it; a line added and written by the Ctrl+S path ("Notes saved"),
the article shown again with it, "Last written on 1 January 1940" and `wiki://note/Alpine plan` linked whole, its stop
left out; the main page's box; and the battle's page saved, its notes in their box after the Wiki's text. Not tried
by hand: typing, the keys, a click away and the popups (`--click=` does not reach the library's window). A picture
now waits for the steps of `--wikitry=` (`PageWaits`), which it had taken before them.
- `WikiStoriesTests` (section 4b, 4 December 2026), a record written for it: a return told with its 90 days and a
  return within the month none; a division rebuilt from 800 men of 10,000, and one at a little more than a tenth none;
  undefeated until the last, destroyed two days after its one defeat; a submarine sinking a battleship, counted by the
  pair of types; a battleship hit in twenty battles; a capital's four changes of hands; the main page's hooks with no
  generator, the first patterns' in order with their bold links, and with one three of three patterns; the developing
  box's pocket; a story's page with its rule, and its section on the unit's page; the unusual battle "won by its
  attackers in snow" by the fewest facts; a mod's story gathered once, shown in "Did you know", the developing box and
  its subject's page. `LuaWikiStoriesTests`: a pattern's rule and stories read back from the Lua whole.
- `OpenHOI3.SaveCheck wiki`, 4 December 2026, `wiki://main`, `wiki://stories` and `wiki://stories/unusual`: the vanilla
  1940 save - 15 stories, 11 unusual battles, the main page 214 ms where it was 89; a vanilla game played headless to
  1942 on this branch (its record holding `ship_hit`) - 132 stories before the thresholds were raised (twenty hits,
  fifteen battles unbeaten), four capital ships sunk by smaller ships, 14 unusual battles of 1,427; and the BlackICE
  GitHub game to 1945, before the sweeps were counted by the record book and the sieges were those of section 4.1 - 643
  stories (285 rebuilt, 124 returns, 98 sweeps, 78 ships afloat, 20 capital ships sunk by smaller ships, none in every
  campaign), the main page 1.5 s the first time where it was 0.8 and 0.09 s after, each
  pattern 0 to 0.1 s but the campaigns' 0.6 s (a division's every campaign first scanned war by war over every division,
  0.85 s, then only the first campaign's divisions).

### 8.1 The editor: markup, templates and revisions (2026-12-04)

**Ours**, proposed here: the notes grow from plain text into pages that look like the Wiki's own - written as source in a
small part of an encyclopedia's markup, shown through the same page model as every page of the Wiki's, their figures
pulled from the record and never typed. `Interface/Wiki/Notes` holds it: `CWikiText` reads the markup into a page,
`CWikiTemplates` and `CWikiFigures` answer the templates, `CWikiNoteHistory` makes the history, a revision and two
revisions compared, and `CWikiNoteDraft` is the text being edited, with its undo. Tested in `WikiTextTests`,
`WikiTemplatesTests`, `WikiNoteHistoryTests` and `SaveNotesTests`.

**The markup.** An article's text and a talk page's are read alike, a line at a time:

- **A line is a paragraph**, as the plain notes had it - lines are not joined into one paragraph as an encyclopedia's
  source joins them - and an empty line is none. So a note written before the markup reads as it did, but for a line
  that now begins a list or a heading.
- `== Heading ==` begins a section, `=== Heading ===` is a subheading in it and `==== Heading ====` a bold line. The
  first section's heading ends the lead: the paragraphs before it are the page's lead, as an article's; anything else
  before it - a list, a table, a map - opens a section with no heading, and what follows goes on in it. Any other count
  of `=` is shown as typed, in red.
- `'''bold'''`, `''italic''`, `'''''both'''''`, as an encyclopedia's source writes them, each closed on its line; a mark
  left open is shown as typed, in red.
- `[[wiki://battle/8079|Battle of Kiev]]` links a page of the Wiki's by its address, with the words given;
  `[[wiki://country/GER]]` with the page's own name where the record gives one (a country, a commander, a unit, a
  province, a war, a battle), else the address. `[[War plan]]` and `[[War plan|the plan]]` link an article of the
  player's by its name. A bare `wiki://` address that begins a word is still a link, as in the plain notes - up to
  1,024 characters with no space; a longer run is words. An address that names no kind of page, a number the record
  does not hold - a battle, a war, a commander, a unit, a province, a ship - a country with no page and an article the
  player has not written are shown as typed, in red, written bare or in a link, and say why on hover.
- `[[Category:Campaign diaries]]` puts the page in a category of the player's own (below) and shows nothing where it
  stands; `[[:Category:Campaign diaries]]` links that category.
- `*` begins an item of a bulleted list, `#` of a numbered one, `**`, `##` and `*#` an item a step in, three steps at
  most; the lines of a list follow each other, and a numbered list counts at each depth from where it began.
- `{|` begins a table and `|}` ends it - one left open ends with the text. `|+` is its caption, written under it; `!`
  a heading cell and `|` a cell, each line one or several apart by `!!` or `||`; `|-` begins a row. A first row all of
  headings is the table's columns; a column whose every cell is a figure is set right. `{| class="wikitable sortable"`
  makes it sortable by its headings, a figure's column by its value. Nothing else of a line opening a table, or of a
  cell, is read: no attributes, spans or tables within tables. A table has **64 columns** at most: a row's cells past
  them are shown after the table as typed, in red - the window's drawing library stops the program on a table of 512,
  and no table the Wiki draws, its own or a mod's, has more than 64.
- `----` alone on a line is a rule across the page.
- `{{template|...}}` (below): an infobox is the page's wherever it is written; a map, a chart or a card is a picture
  that stands on its own, so a line holding one is parted around it; a figure is words in the line.

**Templates** pull from the Wiki: what they show is what the Wiki's own pages show, made by the same code from the
same record, so a figure is exact for what its words claim or it is not shown. Their names are read case and spaces
aside (`{{Infobox country|GER}}`, `{{infobox_country|GER}}`). An address may be written with or without `wiki://`.
**Any template takes a day**, `|@1941-06-22`, or an address with one (`wiki://war/5@1941-06-22`): what it shows as of
that day, as the page of that day shows it (section 9). With none it shows what the page shows as it stands - or, in an
old revision (below), as of the day the revision was saved.

- **Infobox** - `{{infobox country|GER}}`, `{{infobox battle|8079}}`, `{{infobox commander|230}}`, `{{infobox unit|512}}`,
  and `war`, `province`, `ship`, `campaign` and `encirclement` alike, or `{{infobox|wiki://battle/8079}}`: that page's
  infobox - its title, flag, picture, map and rows - as the page's own, at the top right. One a page: a second is shown
  as typed, in red.
- **Map** - `{{map|wiki://war/5}}`, with a mode, `{{map|wiki://war/5|factions}}` (`mixed`, `factions`: the modes
  offered, section 5a; until 6 December 2026 `roles` and `political` too), and a caption, `|caption=The fronts at the turn of the year`: the page's map - its infobox's, else the
  first strip or slider of its body (a slider's last moment) - framed and captioned as the page frames it, the
  caption given under it. With no mode the reader's choice of the window's. A mode is one of the names offered, case
  aside: a number or a list of them is none. The one a reader was offered before, `roles`, is read as the mixed
  (`CWikiMapColouring.Named`), so a note written with it still draws its map (`political` was read so from 6 to 8
  December 2026, and is the political again); another name is "There is no map mode of this name: mixed, political or
  factions." (`WIKI_TEXT_MAP_MODES`, where `WIKI_TEXT_MAP_MODE` named four),
  naming only the two. An empty `|caption=`, as the bar's menu writes it, is none.
- **Chart** - `{{chart|wiki://country/GER}}` the page's first chart, `{{chart|wiki://country/GER|2}}` its second (its
  sections in order, then its statistics and trivia, the folds' charts where they stand), `{{chart|wiki://country/GER|Losses by cause}}`
  the first under that heading; `|caption=` stands under it in the stead of the page's own note, which an empty one
  leaves.
- **Card** - `{{card|wiki://battle/8079}}`: the page's card (section 5, *Cards and squares*) - its kind, infobox, the
  lead's first sentence and its address and day - as a picture in the page. A page with no infobox has no card.
- **Figure** - one figure from the record, in the words of the page that states it:
  - `{{figure|losses|GER|1941}}`: the men the country's divisions lost in the year, war and peace, every cause - its
    page's *Losses by cause*, the year's months alone; a year not yet over says the months counted, "(to the end of
    May)";
  - `{{figure|casualties|8079}}`: the men lost on land in a battle, both sides, as its lists of battles count them;
    `{{figure|casualties|8079|GER}}` one country's; a battle still being fought on a past day has no figure ("–");
  - `{{figure|war losses|5|GER}}`: the men a country lost in a war's land engagements, as the war's casualties give it;
  - `{{figure|ic|GER}}` and `{{figure|manpower|GER}}`: the country's industrial capacity and manpower pool on the first
    of the record's last month counted, with that month's date, as its figures beside the world's give them;
  - `{{figure|days|8079}}`: how many days a battle was fought, first day and last counted; none for one going on.
  A figure the record cannot give - a country it never named, a year it holds nothing of, a battle it does not hold - is
  shown as typed, in red. No other figure is offered: each new one is a rule written here first.
- **Note** - `{{note|Counted from the war's first day.}}`, or `{{efn|…}}` as an encyclopedia writes it: a "[?]" where it
  is written, its text behind it as the Wiki's own rules are (section 4, *Notes and hints*) - on hover, pinned by a
  click, in a saved page a footnote. The text is everything after the first bar, as typed; markup in it is not read.
  It pulls nothing, so it is read in a saved page's box of notes too; an empty one is shown in red. The editor's
  template menu offers it, "A note behind a [?]".
- A template of another name, a kind of page that has no infobox, an address that names nothing, a page with no map,
  chart or card to give, a mode that is none, a day that is no date, are shown as typed, in red, and say why on hover.
  So is a template pulling a page of the mods' (their Lua is the frame's, section 5), a search, a history, another
  of the player's pages, or one past the **twentieth** page a page pulls - each pulled page is made whole, and twenty
  keep a page of them under a few seconds where the record is large. A page pulled twice is made once.

**Pictures come only from the Wiki**: a map, a chart and a card, each with its caption. There is no image of a file and
nothing of the install's but what the Wiki's own pages draw.

**What is shown, and how.** The page a note makes is a `CWikiPage` like any other - its infobox floats at the right, its
sections have their headings and contents, its tables, lists, maps and charts are drawn by the same code - so a page of
the player's looks like one of the Wiki's, the line under its title saying it is the
player's own. An empty article says "This article is empty." A page made from notes as of a day is not kept: a note's
address with a day is the note as it stands, under the hatnote of a kind not kept.

**Editing**, in the window (`CWikiWindowNotes`): **Edit** opens the source in a box the page's width, a multiline box of
the library's, over **Save**, **Show preview** and **Cancel**, as an encyclopedia's editor; "Edit" and "Show preview" over
the box switch between the source and the page it makes, made beside the frame as any page is (section 5) from the text
as it stands - nothing is written; the talk of a mod's page is made on the frame's thread with no hour running, as the
mods' pages are, its subject's title being theirs. A small bar over the box writes the markup at the caret or around what is selected:
bold, italic, a link, a heading, and a template from a menu (each a form to fill in, `{{figure|losses|TAG|YEAR}}`).
**Save** writes the text as a revision and shows the page; **Ctrl+S** does so and keeps the box. **Cancel** throws the
text away, asking first where it changed. **Ctrl+Z** undoes and **Ctrl+Y** or **Ctrl+Shift+Z** redoes, by the editor's own
steps (`CWikiNoteDraft`), not the library's - whose undo is lost each time the box is left, for the preview or the bar:
typing is one step until it stops for a second, and each insertion of the bar's is one; two hundred steps are kept.
**Escape** leaves the box with the text kept. A page being edited stays so while other pages and tabs are read - the
text is the window's until saved or cancelled - and is written as a revision where the session is left for a load or
made again around the game (`WriteNoteNow`), as the plain notes were. Every word of the editor is the window's own,
through `w.Text`, and drawn with `TextUnformatted`.

**Revisions.** Each save that changes the text is a revision, numbered from 1, with the game's day it was saved on; a
save that changes nothing is none. A page keeps its last **fifty**: the fifty-first drops the oldest, and the numbers go
on. A text holds at most **65,536 bytes**, the box's own bound. Talk emptied is taken away with its revisions, as before;
an article deleted goes with its; an article renamed keeps them.
- `wiki://history/note/War plan` and `wiki://history/talk/battle/2206` (the window's **View history** on a page of
  notes): every revision kept, the latest first - its number, the day it was saved, its size in characters and the
  change from the one before, a link to it and "prev" and "cur", the difference from the revision before and from the
  latest. Where older ones were dropped it says so.
- `wiki://history/rev-3/note/War plan`: revision 3 as it read - its templates as of the day it was saved, where that is
  before today - under a line saying which revision it is, when it was saved and which is the latest.
- `wiki://compare/rev-2/rev-5/note/War plan`: two revisions set side by side line by line as section 9 compares two
  days (`CWikiComparePage`), each column headed by its revision and day. A day's address (`wiki://compare/1940-05-01/...`)
  compares no notes: the revisions are counted by saves, not days, and two of one day would be one.

**Kept in the save** - the block of section 8, `savegame.md` section 27: the note's line as before, its text the latest
revision's, and a line for each earlier revision kept, `r={ 3 708098 tPAGE tTEXT }` - its number, its day, the page it
is of and its text, each text a `t` and its letters as the note's are. The latest revision's number is the last earlier
one's and one, or 1 where there is none. **A save written before revisions** has no `r` lines: each note is its own
first revision, saved on the day it was last written. A build without revisions reports the `r` lines unread and loads
the notes as they stand. A game saved and loaded has its pages and revisions as they were, line for line.

**Found and listed.**
- **Categories.** `[[Category:Name]]` puts the page in the player's category of that name, `wiki://category/your-notes/Name`,
  case aside: its pages the latest written first, under the line that it is the player's own. The category of the notes
  lists the player's categories after its pages, and every page of notes has its categories at its foot after "Your
  notes". A category of the player's is never one of the Wiki's: the Wiki's are counted from the record.
- **Search.** An article by its name, as before; and an article or a page's talk by its text - every word typed found
  in it, its markup as typed - after the pages whose names hold them, as "Your notes, in the text".
- **A page saved** as a web page (section 5) is the page drawn: its infobox, maps, charts, cards and lists, italic,
  bold, and a red mark where the markup was broken. A page's notes written in the box after the Wiki's text are their
  markup read without templates: a template there is its source, muted - the talk page saved on its own has them.
- **A card** of a page of notes with an infobox is made as any card is, from the infobox and the first sentence of
  its lead.

**Not game state, as before.** No command writes a note or a revision, the state's hash leaves them out, a game sent
between machines carries none, and nothing in play reads them. Making a page of notes reads the record as any page does;
a preview is made in the hours' place as a page is.

**Checked**, 4 December 2026, on the vanilla run's 1942 save:
- `OpenHOI3.SaveCheck wiki … note=FILE` (an article written from a file's text before the pages are made; `savecheck.md`):
  a page of a lead with links, bold and italic, `{{infobox country|GER}}`, two sections, three figures, a map of the
  war in the factions' mode with a caption, a nested and a numbered list, a table of two pulled figures, a rule, two
  broken templates and a category. Made in 584 ms: Germany's infobox, its map; "In 1941 the German divisions lost
  167,744 men. At Molodeczno the Germans lost 3,346 men, in a battle of 20 days."; "346 IC (1 January 1942)" - the
  month counted, beside the infobox's "343 IC (today)"; 37,156 men lost in the war; `{{figure|losses|GER|1850}}` and
  `{{nope}}` red, each with why. Its category lists it; a search for "panzers" finds it by its text; saved as a web page,
  italic, the nested lists, the rule and the red spans are in it.
- In the client (`--wikitry=note:new:…;note:edit:…;note:preview;…;note:save;…;note:history;go:wiki://compare/rev-1/rev-2/…`):
  the editor with its bar, box and hint; the preview made beside the frame, its infobox floating and its map drawn in the
  factions' mode; the page saved, drawn as the Wiki's own pages are, "Read", "Edit", "View history", "Rename" and
  "Delete" over it; a second line saved as revision 3, the history listing three revisions with their sizes and
  changes; and revisions 1 and 2 compared, the empty article's line gone and the new lines on green. The pictures are
  kept outside the repository. Not tried by hand: typing, the bar's buttons, Ctrl+Z and the Cancel popup with a mouse
  (`--click=` does not reach the library's window); the undo is tested as data (`WikiNoteHistoryTests`).

**Not established.**
- A template's page is made whole to take its infobox, map, chart or card from it: a page of twenty templates on a
  large record costs what twenty first pages cost.
- An article linked by `[[Name]]` and renamed since is a red link: the old name is not followed, as section 8 has it.

## 9. The Wiki on any date (2026-12-04)

**Ours**, proposed here: any page as it read on a day, its history and two
days compared.

**The address.** `wiki://country/GER@1938-03-09` is the page as it read on 9 March 1938: an address's day, written
`@` and the day in `yyyy-mm-dd` after its id (`CWikiAddress.AsOfDay`, a day number of the calendar; 0 for the page as it
stands). A text that is not a day after the `@` is no day, so `--screen=wiki:ADDRESS@900`'s scroll still works, and
`ADDRESS@1938-03-09@900` scrolls a past page. A day not before today's is the page as it stands, the same page.

**The record cut at the day's last hour.** A past page is made from a second `CWikiRecord` read as of the day's last
hour (`CWikiRecord(state, words, asOf)`): every table it reads through `T` is a view of the rows recorded at or before
that hour (`CPlaythroughTable.Upto` - the rows are in time order, so the cut is one binary search; the view shares the
table's columns and indexes and copies nothing), and "now" is that hour (`CWikiRecord.Now`, `Today`). Every page
builder reads `r.Now` and `r.Today` where it read the game's clock, so most builders need no change. What a record
builds of its own once - the battles, the campaigns, the book, the fallen, the stories, the categories, the pocket
tables - is built again for the cut record, as for any record read. The window's last three past records are kept
(`CWiki.PastRecord`), a comparison's two days and the page last read, and made again when the record grows.

**What has no past is left out.** A fact a page reads from the game as it stands rather than the record:

- *read back from the record instead*: a government's holders by post
  (`minister`), a country's alliance (`faction`) and overlord (`overlord`), a commander's rank and skill (`leader_rank`,
  `leader_skill`), his traits (today's, less those `leader_trait` tells him earning after the day), his command (the
  last given him by then), whether he was in service (his rank then), a unit's brigades and counter (the record's, never
  the game's units), whether a unit was in service (raised and not removed by then), a war's sides (`war_side`, and the
  game's own sides only for a war under way as the record began, only for the countries the record never told joining
  or leaving it - and, on the side of its row, a country whose first row of the war is its leaving after the day, in it
  from the start and still on the day), a country's laws in force (`law`) and the terms of its posts (`minister`), who
  controlled a province where a page's maps colour it, a battle's aftermath names its holder and a war's or country's
  map counts its land at the start (`province_controller`), a commander's rank and skill year by year in his career, a
  commander's traits in the categories, whether a ship hit in battle still served (its fleet in service and holding it
  then), and who held a capital in its story. Where the record never changed a figure, the game's own held all along and
  is shown. Each is the last change by the day, else what the first change after it changed from (`CWikiAsOf.Held`;
  the fallback alone, `CWikiAsOf.Unchanged`, and for a province's controller `CWikiRecord.FirstHolder`).
- *not recorded*: where the first change after the day keeps no "from" - the `minister` and `law` tables had none before
  4 December 2026, and an older save's rows read 0 - the post's holder or the law in force on the day is not known. The
  government's table reads "Not recorded" for the post, the laws' "Not recorded" for the law, each with a note; the
  head of state or government so unknown is left out of the infobox and the lead, a post so unknown has no term in the
  offices' and cabinets' lists. Never the game's holder or law now.
- *whether a country existed*: while not annexed by the day and its month counted, or - in a month not yet counted, the
  record's first or the one it was released in - while it owned land on the day, each province's owner the last
  `province_owner` change by the day, else what the first after it took it from (`CWikiAsOf.Existed`). The country page
  and its newspaper's row ask it so; the industry of a month not yet counted is not given.
- *labelled with its month*: a country's industry and army in its infobox, the great powers on the main page, and the
  lead's "between ... and ..." are the record's last month counted by the day, with that month's date - "205 IC (1 March
  1938)" - never today's figure and never between two months.
- *left out*: a country's form of government, its order of battle's and commanders' rows in the infobox, a country in
  exile or with units in the field, a province's cores, buildings, manpower and leadership, the mods' articles and Lua
  story patterns (they read the game as it stands), the player's notes' box on the main page.
- *what a battle still being fought on the day had cost*: the record writes an engagement's losses as it ends, and holds
  them in the game until then, so a past day has none of them. The battle's casualties, and its row's men lost in the
  lists of a war's, a campaign's, a province's and a day's battles, read "–" (`CWikiRecord.LossesOpen`), and a
  total over battles counts only those over by the day.
- *a hatnote says so* under the title of every past page: "Some figures, taken from the game as it stands, are not
  shown for past dates, nor what the battles still being fought that day had cost." (`WIKI_ASOF_CAVEAT`); the page's
  revision header (*The window*, below) gives its day and the way back. Until 5 December 2026 the hatnote began "As of
  9 March 1938 (see the page as it stands)." (`WIKI_ASOF_NOTE`, `WIKI_ASOF_NOW`, no longer used).

An engagement still being fought on the day has the countries and the war its end's rows wrote later - who fought it, and
in which war, were so from its first hour - and no winner, end or losses. A war's start is its `war_started` row; a war
the record never told starting is begun on the game's own day for it where the game keeps one, else as the record began -
it was under way before the record, however late its first battle was told (before 4 December 2026 the first such row
was taken for its start, and the Italo-Abyssinian war was "not yet written" on 2 January 1936). A record begun before it
kept wars' starts tells none: there a war is begun at its first `war_side` row where that is a joining, and as the record
began where it is a leaving or there is none.

A past day's battle still being fought shows no figure for its open engagement: a dash in its row of *Engagements*, a
dash for every unit of the *Order of battle* that fought in it, with a note saying why, and a note over *Analysis* that
its figures are those of the engagements already over. A war's losses as of a past day leave such an engagement out
(`CWikiRecord.WarLosses`), as the hatnote says. A date the calendar has not - 31 February, or 29 February, the game's
years having no leap day - is no date: `wiki://country/GER@1938-02-31` is no page, not 3 March. A fold's own link (a
year's, a navbox row's) leads to the same day, as every other link of a past page does.

**The kinds kept for a past day** (`CWikiAsOf.Kept`): the main page, a country, war, battle, campaign, commander, unit,
ship, encirclement, province (its owner and controller the record's then), the war memorial, a war's battles, a
year, a day and a story - sifted from the record cut at the day, so that a past page's hook or "Main article" leads to
the story as it stood (before 4 December 2026 it led to today's of the same key, which may no longer exist: the vanilla
game's `wiki://main@1937-12-01` linked an unbeaten run the unit later lost). Their links in a past page
lead to the same day; links to other kinds lead to the page as it stands. Any other kind asked with a day - lists,
categories, the record book, politics, the lists of stories, the newspaper (dated by its own address already), the player's notes,
the mods' pages - is shown as it stands under a hatnote: "This page is not kept for past dates; it is shown as of 1
January 1940." A subject the record held nothing of yet on the day - a battle before it began, a war before it broke
out, a unit before it was raised, a year to come - has a short page with its name as it stands: "On 1 August 1939 the
record held nothing of this subject yet, and the page did not exist. See the page as it stands."

**View history**, `wiki://history/country/GER`: the months in which the record told something of the page's subject, the
latest first, each with its count of entries - the record's rows naming the subject that month, the tables written at
every month's turn (`*_month`, `losses`, `front_province`; `CWikiHistoryPage.Monthly`) left out because every month has
them - its month a link to the page as it read on the month's last day (the
current month's as it stands), and "prev" and "cur" links to what changed since the month listed before and up to today.
A subject is named by the columns of its kind: a country by every indexed text column, a unit by `unit`, a commander by
his leader columns, a war by `war`, a battle and a campaign by their engagements' `battle`, a province by `province`, an
encirclement by `pocket` - a ship by `brigade` and `ship`; a war's battles and a campaign's by
their engagements' `battle`; a memorial by the losses it lists; a story by the rows of the pages it is about, a row
naming two of them once; a year and a day by every row in it, the main page by every row. Before 4 December 2026 a
year, a day, a war's battles and a memorial counted every row of the record, and a unit's peacetime months showed one
entry each, its month's `losses` row.

**Compare**, `wiki://compare/1939-08-31/1939-09-30/country/GER` (none for an earlier day before the record began, or
a later day after today): the page made as of each day - the later, where not
before today's, as it stands, but by a past page's rules (the record cut at the hour now): what a past page leaves out -
a figure read from the game as it stands, a battle's open engagement - is left out of both sides, and never counted as
a line new since the earlier day (before 4 December 2026 the later side was the page as it stands, and an order of
battle or a commander's figures the past page leaves out came up "new") - each laid out as lines (`CWikiPageText`: an infobox row, a sentence of the lead or a
paragraph, a table's row, a timeline's entry, a list's item; charts and maps are not lines), and set against each other
by the longest common subsequence of lines (`CWikiDiff`; lines alike at both ends matched first, a middle beyond 4,000
lines a side told as removed and added whole). Each part of the page that changed is a section of two columns, the
earlier day's and the later's: a line gone on red with a "−", a new one on green with a "+", gone and new lines side by
side in their order, and the line before and after each change, muted, for its place. The lead counts the lines gone and
new. A part is a section, or a subheading named with its section's heading, "Order of battle: German": two sections may
hold a subheading of one name (a battle's analysis and its order of battle each a "German"), and a part is known by its
name alone; a part met again further down goes on under its one heading, so the contents list none twice. An infobox row
across the box ("Part of ...") is its words alone, with no divider after it.

**The window** (5 December 2026). At the right of the row of tabs over a kept page ("Article", "Talk"), **View page
history** (`WIKI_VIEW_PAGE_HISTORY`), a link to its history. Under the line under a past page's title, centred, its
header (`CWikiPage.Revision`, `CWikiAsOf.Revision`): **Revision as of 9 March 1938** in bold, and under it "← Older
revision (28 February 1938) | Latest revision (5 December 1942) | Newer revision (31 March 1938) →". The older and
newer are the revisions the page's history lists (`CWikiHistoryPage.Revisions`): the last day of each month the record
told something of the subject in, the current month's being today - the older the last before the day, the newer the
first after it, and a revision on today the page as it stands. The latest is the page as it stands, under today's date.
With no revision before the day, "← Older revision" is plain and names no day; a past day always has a newer, the page
as it stands at the latest. A step is the history's revisions, not a calendar month: what the history lists is what
"revision" means there. The header is also written into a past page saved as a web page (`.revision`, centred). The
revision days are worked out from the record as it stands as a past page is made, kept per page until the record is
read again (`CWiki.Revisions`), and not for a comparison's later side. Keys: `WIKI_REVISION_TITLE` "Revision as of
$DATE$", `WIKI_REVISION_OLDER` "← Older revision ($DATE$)", `WIKI_REVISION_OLDEST` "← Older revision",
`WIKI_REVISION_LATEST` "Latest revision ($DATE$)", `WIKI_REVISION_NEWER` "Newer revision ($DATE$) →",
`WIKI_REVISION_BAR` " | ".

Until then the line under a kept page's title held "< Month" and "Month >" (the same day a month back or on), the day
as a field, "Today", "View history" and, on a past page, "Compare with today". What they did is still reached: a month
back or on by the older and newer revisions or the history's months; a typed day by the address box
(`wiki://country/GER@1938-03-09`); "Today" by *Latest revision*; "Compare with today" by the history's "cur" link. The
day field and its state are gone, and with them `WIKI_ASOF_MONTH_BACK`, `WIKI_ASOF_BACK_TIP`, `WIKI_ASOF_MONTH_ON`,
`WIKI_ASOF_TODAY`, `WIKI_ASOF_HISTORY`, `WIKI_ASOF_COMPARE`, `WIKI_ASOF_FIELD_TIP` and `WIKI_ASOF_BAD_DATE`.

A past page's "Talk" is the talk of the page as it stands, and a past page saved as a web page carries the notes of the
page as it stands. A comparison's lines are drawn on red and
green behind their words (`CWikiRun.Change`).

**What is exact.** A past page is the record's rows up to the day's last hour, read by the same rules as today's page:
its figures are exact for what they claim as of that hour. A monthly figure names its month. What the game holds as it
stands and the record does not is left out, never guessed back.

**Checked** (4 December 2026, `OpenHOI3.SaveCheck wiki`):

- **The pages as they stand are byte-for-byte what they were before**: 104 addresses of every kind on the vanilla 1940
  save and 89 on the BlackICE master 1941 save, dumped with `links` by the tool built before the change and after it,
  the main page's "Did you know" (drawn by the window's generator, different each run) taken out - no difference.
- The same 104 addresses as of 1 June 1938 and 10 September 1939: all made, none raising; 20 and 10 of them "not yet
  written" - the wars, their battles' list and memorial, battles, campaigns, units, ship, encirclement, years and day
  after the day - and the 48 of kinds
  not kept shown as they stand under their hatnote.
- Germany as of 9 March 1938 on the vanilla save: its government then (the Chief of Staff Fritz Bayerlein, where today's
  is Alfred Jodl, appointed 13 September 1939), no war (the War of German Aggression broke out on 1 September 1939),
  205 IC and 462,466 men on 1 March 1938, the annexation of Austria that day in its history. The First Battle of
  Pinerolo is "the Battle of Pinerolo" on 8 September 1939, before the second; on 1 August 1939 it was not yet written.
- **Speed**, one process each, the first page of a kind and the next: on the vanilla save Germany today 295 ms then
  25 ms, as of 15 June 1939 107 ms then 14 ms; the main page 67 ms, as of that day 16 ms; England as of 10 September
  1939, a new day, 113 ms. On the BlackICE 1941 save Germany today 1,033 ms then 70 ms, as of 15 June 1940 576 ms then
  51 ms; the main page 198 ms, as of that day 111 ms; England as of 10 September 1939, a new day, 219 ms. A past page
  costs no more than the page as it stands: the first page of a new day reads its cut record as the first page of the
  game reads the whole. Memory: the BlackICE save's main page and Germany alone held at most 3,057 MB; with Germany as
  of four more days besides, three past records kept, 3,138 MB.
- The BlackICE save's 89 addresses as of 15 June 1940: all made, none raising, three not yet written.
- `WikiAsOfTests`: an address's day read and written back; a table cut at an hour, its index cut with it and read only;
  lines compared; a battle before it began "not yet written", after it its hatnote and links of the day, the main page
  of a past day counting the battles then; the pages as they stand the same after past ones were made, and a day not
  before today's the page as it stands; a country's history by month and two days compared, each changed line marked.
  Since 5 December 2026 a battle's past page asserts the caveat hatnote and its revision header, and
  `A_past_page_steps_to_the_revisions_its_history_lists` takes Poland's page: its older revision 30 September, its newer
  the page as it stands; before the first revision no older, and the newer 30 September.
- **The second round of fixes** (4 December 2026): the pages as they stand byte for byte what they were before, 111
  addresses each on the vanilla 1940 save and on the final vanilla run's 1942 save, dumped with `links`, "Did you know"
  taken out. The war of 1936 as of 1 February 1936 names Ethiopia again, whose only row of it is its leaving after that
  day: "between Italy and Ethiopia", its casualties, commanders and navigation box. Von Richthofen as of 1 June
  1937 has skill 3 in his career's 1937 line, as in his infobox, where it read 5, reached in 1938. Germany as of 1 March
  1936 reads its Economic and Industrial Policy laws "Not recorded" (adopted on 2 September 1939 from a law the older
  record does not keep), and as of 2 January 1936 exists, with its government, where it read "Not formed in this
  playthrough". The countries' land on past maps fell where today's controllers had been counted: Germany's on 1 March
  1936, 263 provinces where it read 474. `WikiAsOfFallbackTests`: a war's side left after the day, laws and offices from
  the first change after the day and "not recorded", a province's controller then, a country in the record's first month
  and its paper, a commander's traits and categories then, and his career's skill then.

**Not established.**

- A commander's rank sorts the commanders of a war's infobox by their rank today; a past war page sorts them so too.
- A war's sides for a war under way as the record began are the game's sides today, less those the record told joining
  or leaving: a country that left without the record telling it is shown on its side.
- A page "not yet written" is titled with its subject's name as it stands - "First Battle of Pinerolo" on a day before
  the first, let alone the second, was fought. The window's reader came from today.
- "Previously on…", a card on loading a save summing up the span since the last, is not built.
- A country's capital on a past page - its infobox's row, its lead's "governed from", its paper's masthead and its
  stories' datelines and "the Polish capital" - is its capital as it stood (`CWikiCapitals`, from the record's
  `capital_moved`, 4 December 2026), a move read from the day's turn after it, as the record writes it. A record that
  kept no capitals, or a day before it began to - a save from before, loaded since - does not know: the infobox says
  "Not recorded", the lead names no capital, a dateline no place and "the Polish capital" is not said; the masthead, a
  name, is today's capital's. A war's "Peace of X" is still named after the gainer's capital now (the worklist).
- A commander's country on a past page is his country as it stood (`CWikiAsOf.LeaderCountry`, `leader_country`, 4
  December 2026); nothing in the game moves one, so a record from before is exact with his country now. His category
  of commanders ("Commanders of the German army") is shown as it stands, as every category is.
- A "from" of 0 in a record that has the column is a post empty or a law group unheld before the change; an older
  save's 0 is a "from" not kept. The two cannot be told apart, and both read "Not recorded".

## 10. What a player may know: the Wiki's fog of war (2026-12-12)

**Ours**: a new game shows the country played **every page about a foreign country as it was on an earlier day** - the Wiki's own revision of that
page on that day (section 9), complete and exact for it - and its own side's pages live. Nothing is estimated, nothing
is hidden figure by figure: a page is a whole revision, and **newer revisions are released as the game goes on**, so a
foreign country's history fills in behind the present. A game may instead show the whole record to anyone, as every
game did before this rule. The record itself is unchanged and shared: only the day a page is read at moves, so
**nothing of it changes play** - the state's hash, the play checksum and the record row for row are as without it.

Until the evening of 12 December 2026 the rule worked figure by figure instead: a foreign country's IC was the espionage
screen's and its army "?", a camp of a battle the reader did not see read "?", a war's side not wholly known had no
losses, units were shown or masked by their spotting, a commander's traits by when they were earned, and pages were
filtered entry by entry. All of that is gone (`SpiedIc`, the "last confirmed" figures, "men not known", the "?" camps,
`WarLossesFiltered`, `BattleAccess` and `EWikiBattleAccess`, `IsUnitKnown`, `IsShipKnown`, `UnitSpotLevel`, the spotting
levels and `PublicBattleMen`, and every builder's `CWikiAccess` parameter): the builders are as they were before the
rule, and the rule lives in one place, the day a page is read at.

**The rule** is an enhanced game's, **fog of war on or off** (`CGamePlaySettings.WikiIntel`, `EWikiIntelRule`): off
(`Open`, 0), every page live; on (`FogOfWar`, 1), what follows. **A new game's is on** (from 12 December 2026, decided
that day; until then off unless chosen), and a save keeps it both ways as a key of its top of its own -
`openhoi_wiki_intel=yes` or `=no` (`CSaveTop.WikiIntelKey`; `savegame.md`, section 31). **A save without the key** -
made before the rule, or by the day's build that wrote only `yes` - **is read with the fog off** (`CSaveTop.BeforeRead`,
called by the loader before the top is read), so an old game is not suddenly hidden; the lobby shows a loaded save's
rule and may change it at Play. Between machines it is the host's (`multiplayer.md`, section 14).

**On in every game, not an enhanced game's alone.** The default for compressed saves is a normal game's off and an
enhanced game's on (`savegame.md`, section 30), because a normal game's save is the original's file and compressing it
would change what a player of the original can open. This rule has nothing of the kind to change in a normal game: a
faithful game keeps no record, so it has no Wiki (`CPlaythrough.IsRecording`), and its save writes no key of ours
(`CSaveTop.WriteRules`). `CGamePlaySettings.WikiIntel` is therefore simply on for a new game; what it says in a faithful
game is read by nothing.

For a day the rule had three modes: `Open`, a `FogOfWar` that held every foreign country a flat year back whatever the
spies, and `Discovery`, the lag below. It was meant as one rule, on or off: the flat year is gone, and on is what
`Discovery` was. `no` is read as off, and another word is reported and read as off - the words that day's branch wrote,
`fow` and `discovery`, among them: it was never released, and its words were no longer read from 12 December 2026.

**Where it is chosen: the Wiki behaviour** (decided 12 December 2026). In the lobby, by **one button of three values**
the mod declares (`CLobbyOptions`), in the window of rules `openhoi_lobby_rules` in `interface/openhoi/lobbyrules.gui`,
as it declares `record_replay` (`replay.md`, section 10.2). It sets two rules at once (`EWikiBehavior`, `CWikiBehavior`):

| Value | The record (`CollectStatistics`) | The fog of war (`WikiIntel`) |
| --- | --- | --- |
| **Normal**, a new game's | kept | on |
| **No fog of war** | kept | off |
| **Disabled** | not kept, so no Wiki | left as it was, hiding nothing |

No figure of its own is kept: the value is read back from the two rules (`CWikiBehavior.Of` - no record is Disabled
whatever the fog), so a save, the line between machines and a recording hold the two rules as before. A press steps
to the next value, Disabled followed by Normal. Three elements, found by their names:
- `wiki_behavior`, a `guiButtonType` whose text the engine writes, the value's word; a press steps on, and the lobby's
  chat says the change as it says an option's ("Wiki behavior has changed to: No fog of war"). Greyed on a client,
  which shows the host's choice. In BlackICE a built-in `button` of 94 by 20, where the statistics tick stood.
- `wiki_behavior_label`, an `instantTextBoxType` whose text is the key `OPENHOI_RULE_WIKI_BEHAVIOR`.
- `wiki_behavior_help`, a `guiButtonType` ("?") whose tooltip is `OPENHOI_RULE_WIKI_BEHAVIOR_TIP` and nothing else.

The three values' words are the keys `OPENHOI_RULE_WIKI_BEHAVIOR_NORMAL`, `_NO_FOG` and `_DISABLED`. A key the mod's
localisation lacks is worded by the engine (`CLobbyRulesText`: "Wiki behavior", "Normal", "No fog of war", "Disabled"
and a tooltip of three sentences) - the one place it words anything here, as it does for the rules beside it.

**The two ticks it stands for are still read** where a mod declares them instead: `statistics` (statisticsrecord.md,
section 6) and `wiki_intel` - a tick as `record_replay` is, an X while the fog is on, with `wiki_intel_label`
(`OPENHOI_RULE_WIKI_INTEL`, "Wiki fog of war") and `wiki_intel_help` (`OPENHOI_RULE_WIKI_INTEL_TIP`). A mod may
declare any of the three; each shows the same two rules. A mod that declares `statistics` and not `wiki_intel` has the
fog on with no control of it but the switch below. In a game of one the row of `other_files` is taken out and every row
under it, these too, moves up by a row with the window's background and the replay window under it; the file places
the rows as between machines. With none declared the record is kept and the fog is on, a new game's. BlackICE's patch declares
`wiki_behavior` in place of its `statistics` tick (`blackice.md`, *Open*). **The developer's switch** is
`--wiki-intel=on` or `off` (`yes` and `no` too), read by `Main` as a switched game is made and set over a save's or a
new game's on; a name of none, or a game that is not enhanced, is left aside and said (`CWikiIntelRuleNames`). The
savegame tool's `wiki` command reads a save's rule - off for a save without the key - unless `intel=on` or `off`
says otherwise.

**Every page live** (`CWikiAccess.FullAccess`) with fog of war off, for a reader playing no country (an observer, a
headless game), on the end-of-game screen - whose lifting `CSession` puts back as the screen is left - and with the
console's `debug spy` (`SpyCheat`). Otherwise the reader is the country played, and:

**The day a country is known to** (`CWikiAccess.KnownDay`). A country is **live** - known to today - where it is the
reader's own, shares its intelligence (`CProvinceIntel.SharesIntel`: the same faction, an alliance, an overlord or a
puppet), or its archives fell: annexed and given no land since (`annexed`), or surrendered to the reader or an ally
(`surrender`) (`IsLive`, `IsAllied`, `IsDeclassifiedCountry`). Any other is known to today less its lag:

    lag(F) = 365 days                                  with less than one whole spy there, or F <= 0
    lag(F) = round(14 + 351 × (1 − clamp(F, 0, 1))^1.6) days   otherwise

`F` is the reader's espionage factor towards it (`CCountryIntel.Factor`, in thousandths made whole): its spies there over
ten, less the country's `counter_intelligence` - its ideology's and government's modifiers and its ministers' traits -
and, under the choice `minister_intel`, plus the reader's `offmap_political_intel` and, at peace, `peace_offmap_intel`
(`intelligence.md`, section 1). The figures are `CWikiAccess.PublicLagDays` 365, `LeastLagDays` 14 and `LagExponent`
1.6, ours every one: the original has no such rule. Typical cases, each lag the formula's (checked by
`The_lag_follows_the_formula_at_its_edges_and_in_the_typical_cases`):

| The reader's spies there | F | Lag |
| --- | --- | --- |
| none, or one or two in the Soviet Union (counter-intelligence 0.25) | ≤ 0 | 365 days |
| one in the United Kingdom or the USA (an open society, −0.25) | 0.35 | 190 days |
| five in a neutral with none, or six in Germany (0.1) | 0.5 | 130 days |
| ten in the Soviet Union with an efficient sociopath besides (0.35 in all) | 0.65 | 79 days |
| ten in the Soviet Union | 0.75 | 52 days |
| ten in Germany | 0.9 | 23 days |
| ten in the United Kingdom, the USA or a neutral | ≥ 1 | 14 days |
| an ally, a faction's member, a puppet, an overlord, a country annexed, `debug spy` | | live |

The day is the latest of: a year back; today less the lag the spies give now; and each span of the reader's
`intel_change` rows for the country (`playthrough.md`, section 3) - a row holds from its day to the day before its pair's
next, or to today - its last day less the lag its spies gave, or that day itself where the two shared their
intelligence then. The record looks every day, at the day's turn, and writes a row only where a pair's spies, factor or
alliance changed (`CPlaythroughIntel`), so **spies placed and taken away within a month keep what they unlocked**, and
the rows are kept, so **the day never goes back**: a country known to a day stays known to it after its spies are lost
or an alliance ends. **Three more terms keep it from going back where no row tells** (since the review of 12 December
2026; `CWikiAccess.KnownAt`, `LiveSpyFactor`, `CPlaythroughIntel.Day`): a country annexed, its archives open to all, and
**given land again** is known to the day it was (`ReleasedDay`, by `annexed` and `province_owner`; source Annexation); one
that surrendered to a country **the reader was allied with then and is not now** is known to the last day of that
alliance (`SurrenderOpenUntil`, by `surrender` and the reader's allied rows for the victor; source Surrender); and **a
government in exile** is a country the record keeps rows of, as the Wiki counts its spies and allies today - the
recorder left out every country holding no land, so what spies there gave today was in no row, and fell back a year
once they were gone. The spies of today count by the recorder's own rule (a reader with land and a stockpile, a
country with land or in exile). **Never before the record's first day**, whose world - the game's own history - every reader knows:
in a game younger than a year a foreign page is its revision of the first day. A save without `intel_change` has the
spies of today and the year alone. For a day the rows were `intel_month`, a row a month for every pair the Wiki could
read; a save of that branch, never released, has its `intel_month` reported as a table not known, the days it gave
lost.

**Where a revision came from** (`CWikiAccess.KnownSource`, `EWikiIntelSource`): the term that won - the year back, or
the record's first day where that is later, is **Time**; a span of spies, or the spies now, **Espionage**; a span of
shared intelligence, a former ally's, **Diplomacy**. A later term wins only where it gives a later day, so time before
espionage on a tie. A live country is live by **Diplomacy** (an ally, the same faction, a puppet, an overlord) or by what
opened its records, named for what the record tells happened (`CWikiAccess.OpenedBy`): **Annexation** (annexed and given
no land since) or **Surrender** (surrendered to the reader or an ally) - annexation where both are so; a war's pages, its
war ended, by **War ended**. Until 12 December 2026 all three were one word, "Records opened". **The day it was collected**
(`CWikiAccess.Collected`): the first game day the country's day reached the revision's - worked out from the rows and
the lag, no figure of its own kept: the day known to never falls as the day asked for moves on, so the first that
reaches it is found by halving between the revision's day and today. It is exact to the rows, which see each day's
state at its turn: a change within a day shows from the next, and spies placed today after the turn give today. A page
of several countries is collected on the day **the first of them** reached the revision, by what reached it there - the
better-known's on a tie (`Collected(address, day)`): a China-Japan battle seen at China's day is "Espionage", collected
the day China's spies reached it. A page about the world, and a comparison, are collected on the day their last country
reached their day.

**The day a page is seen at** (`CWikiAccess.SeenDay`, the one place it is worked out): the page's subject gives its
countries and whether the reader's side took part in it, and a page about several countries is seen at **the day its
best-known country is known to** - the latest of their days (`SeenDayOf`) - or live where one of them is live; a page
about the world, and a comparison, at the earliest (below):
- a country, its order of battle, commanders, memorial, newspaper, politicians, cabinets and offices: that country;
- a unit or a ship: its owner; a commander: his country; a province: its owner and controller - live where the
  reader's side owns or holds it. **One that names no country is seen at the world's day** (since 12 December 2026): a
  province nobody owns or holds - **a sea zone**, whose page lists every battle fought in it, the ships sunk there and
  every fleet that passed - and a unit, ship or commander whose country the record does not tell. No country named was
  read as live until then, and a sea zone's page told a neutral reader of yesterday's battles there (on BlackICE's 1943
  save, as Sweden: the Northern Bay of Biscay's fourteen battles of 1943 with their victors, while the battles' own pages
  were not to be opened);
- a battle, a campaign, an encirclement: every country of its camps - **live where the reader or an ally fought in it**,
  as the original's own battle reports are to those who fought, or where its war ended;
- a war, its memorial and its list of battles: every country that was ever on a side - live where the reader or an
  ally was, or where it ended (`war_ended`: its archives open);
- **on a page of what several countries shared** - a battle, a campaign, an encirclement, a war - **a country whose
  archives its end opened counts only to the day they were opened** (`SharedDay`: its last annexation's day, or its
  surrender's), where its own pages are live. They tell nothing of a war fought on without it: until 12 December 2026
  one country of a side annexed - Shanxi, by Japan - made the whole war live to every reader, with today's losses and
  every battle's result;
- a story: each subject, at the latest of their days, live where one is live; a comparison of two subjects: each
  subject, at **the earliest** of their days - each side is a page of its own, and the later day would tell the other
  side past its own;
- a page about the world - the lists and categories, a year, a day, the record book, the traits, events and decisions,
  politics, the lists of stories - **every country** holding land or in exile, the rebels and a country with no
  government aside (`CWikiRanking`, section 4, *A country's figures*; *A country with no government*, below), at **the
  earliest** of their days, the day every one is known to: the world's day (`WorldDay`, `OfEvery`), a year back wherever
  one country has no spy of the reader's;
- **the main page: live**, made today, each item on it at its own day (*The main page*, below);
- the search, the player's notes and talk, the mods' pages and the briefing: live, each listing only what the reader
  may open (below); a page's history and a comparison: its subject's day (below).

Why the best-known (12 December 2026; until then the earliest): a page is one revision, exact for one day, and a
battle between China and Japan is told whole in China's own records - its camps, its losses, its victor - so spies
deep in China release it, though Japan is known only to a year back. Its source and its day collected are China's
(below). The world's pages keep the earliest: a list of every country told at the best-known one's day would tell every
other past its own. The participant's rule is the exception the original itself makes - the side that fought a battle
reads its report - and it makes the reader's own war, its battles and its pockets live, enemy figures with them, as they
were shown before the rule.

**The page shown** (`CWiki.MakeRestricted`): a live page is made as it stands, or as of the day its address asks for, as
for any reader. Any other is **made at the day the reader sees it at** (`ShownDay`: that day, or an earlier one its
address asks for - `wiki://country/SOV@1939-09-01` is that day's, `@1942-01-01` the reader's) by the past pages' own path
(section 9): the record cut at the day's last hour and the page's links to kept kinds led to that day, and over it two
lines (`CWiki.IntelHeader`), "This is the latest revision available to our intelligence." (`WIKI_INTEL_LATEST`) and
"Source: Espionage [collected: 22 April 1941]" (`WIKI_INTEL_SOURCE`, its word `WIKI_INTEL_SOURCE_ESPIONAGE`, `_TIME`,
`_WAR_ENDED` "War ended", `_ANNEXATION` "Annexation", `_SURRENDER` "Surrender" or `_DIPLOMACY`, a former ally's; a page of
several countries names the term of the country that gave its day; one with a country whose records opened is live, and
a page live by its war's end has no such lines: "War ended", "Annexation" and "Surrender" are named by the briefing) - in place of the past page's caveat ("Some figures, taken
from the game as it stands, are not shown for past dates…", `WIKI_ASOF_CAVEAT`), which is not written on it. An earlier
day asked for on purpose (`@1939-09-01`) is the past page as for any reader, its caveat and no such lines. A live page -
the reader's own, an ally's - has neither. Its revision header (section 9, *The window*) is the past page's,
its latest the reader's day: "Latest revision (1 January 1941)" leads to the page the reader sees, no newer revision is
offered, and on the reader's day the newer step is plain, "Newer revision →" (`WIKI_REVISION_NEWEST`). A kind not kept for
past days (section 9) is made from the cut record too, under the same two lines and **a revision header of its day
alone** - "Revision as of 1 January 1941", no older revision and no newer, its latest the page the reader sees - a list,
a category, the record book (12 December 2026; until then a first line of its own, "…available to our intelligence, as
of 1 January 1941.", and no header) - except **those that tell only how things stand now** (`CWikiAccess.PresentOnly`): a
country's order of battle and its commanders, its politicians, cabinets and offices. Of a country not live those are
not shown: the page has its title and "This page tells only how things stand now, and your intelligence holds the
Soviet Union only as of 1 January 1941: it is not shown." (`WIKI_INTEL_NOT_SHOWN`), the country a link to its page. A
subject the record did not hold yet on the day - a battle after it, a unit raised since - is **no page**: not the past
pages' "not yet written", which would give its title.

**A page about the world tells every figure as of its day** (12 December 2026), never the game's of today under a
dated header: a kind not kept, made from the cut record, read the game as it stands in places, and the list of countries
as the United Kingdom on the vanilla 1942 save, "as of 1 January 1941", gave Germany 343 IC, its figure of today, where
its count of that day was 316. Each such read is now the record's as of the page's day (`CWikiAsOf`), and a figure the
record cannot give for the day is left out:
- *The list of countries*: standing or not by the land each owned on the day (`CWikiAsOf.HoldsLand`, each province's
  owner by the record's changes, worked out once for the cut record); its alliance (`Faction`) and its overlord
  (`Overlord`) then; its capital then, the column left out where the record had not kept capitals by the day
  (`CWikiCapitals.Of`); its industry its count in the last month counted by the day (`CWikiAsOf.Ic`), the column headed
  with that month's first, "IC (1 January 1941)" (`WIKI_COL_IC_COUNTED`), a country not counted that month a dash, and the
  column left out before any month was counted (`IcCounted`); the table ordered by those figures; the countries at war
  those on a war's sides by the day (`CWikiRecord.WarMembers`).
- *A category of countries*: its industry the same, its column so headed or left out, and its members so ordered
  (`CWikiCategories.Weight`); *a category of commanders*: each one's skill then (`CWikiAsOf.Skill`); the categories of a
  country's wars only the wars begun by the day.
- *A trait's page and the traits*: its holders those with it on the day (`CWikiAsOf.HasTrait`, `Traits`), each with his
  skill and rank then (`Skill`, `Rank`); the index's counts of the holders the same.
- *The neutrals*: each one's alliance, and whether it holds land, on the day; *the production page*: each alliance's
  members as of the day.
- *An event's page*: the owner of the province it fired in, at the hour it fired, from the whole record
  (`CWikiEventPage.OwnerAt`): a change after the day tells only who held it then, where the cut record would have left it
  to the owner of today.
Under fog of war off none of these is read from a cut record, and each page is as before.

**The main page** (`CWikiMainSight`, 12 December 2026) is made today, not at the world's day: the page is current, and
**each item on it is told as of the day its own page is seen at** (`SeenDay` of its subject), from the record cut at that
day's last hour (`CWikiAccess.PastAt`, kept with the shared view), or **left off** where its subject was not held yet on
that day (`FirstHour`). Nothing is estimated and nothing is marked unknown: an item is its subject's revision of the
day, or not there. So an item of the reader's own country or an ally's is live; a foreign one is as of its country's
day; one of several countries at the day its best-known one is known to, as its page is, and live where the reader's
side took part - its battles, its wars, an annexation by or of an ally (`SeenDayOfParties`). Item by item:
- *The lead's counts*: the wars, battles and units the reader may open, each held by its day (a unit by its owner's,
  `SeenDayOfUnit`); the commanders who led in battle, each by the engagements his page holds at his country's day; the
  countries as they are.
- *The featured battle, the longest battle, the news's battles*: those over by the day each is seen at. A battle over at
  an hour is over at every later hour with the same engagements and losses (`CWikiRecord.BattleOverAt`), so they are
  ranked by their figures as they stand and the chosen ones told from the record of their day - its title, its camps,
  its victor and its grade as its page of that day gives them.
- *Did you know*: the largest encirclement among those formed by each one's day, named as of it; a commander's
  engagements and a unit's battles and convoy ships sunk counted from the rows by its day; the division's march its road
  by its day (`CWikiRecord.DivisionKm(upto)`, the cut record's own reckoning, unit by unit). Each "more than any other"
  is against what the reader may know of the others.
- *The stories' hooks and the developing stories*: the stories whose own page is live by the rule of a page of several
  subjects (`CWikiMainSight.Tells`, 12 December 2026): one of their subjects - or the page an encirclement's or a siege's
  leads to - is live, the reader's own or an ally's, a battle or a pocket its side fought, a war ended. So a story of the
  reader's own battle that names the enemy's ship or commander is told, as its page is. Until then a story was left off
  unless every subject was live, which dropped those. A story with no live subject is foreign and left off: its
  revision of its best-known subject's day would be the stories sifted again at that day, 1.5 to 1.8 s each on
  BlackICE's 1952 save, and a dozen days apart. The unusual battle's hook, which counts every battle of its kind, is left
  off too.
- *The wars*: those begun by their day, their years as the record of that day holds them - a foreign war not ended is
  "– present", one ended is live.
- *In the news*: the last two months as ever, each entry held by its own day: a foreign battle there only where it was
  over by its day, a war that broke out by its day, an annexation by the day of its two countries.
- *On this day*: the battles begun on this day in an earlier year and known by their day, with the men each had cost by
  it - from the record of its day where it was still being fought then.
- *The great powers*: each country holding land, with its industry and its alliance as its own page tells them at its
  day - live, the game's figure today; else its last month counted by that day, and none where no month was - the eight
  greatest so told, with a fourth column, "Counted" (`WIKI_COL_COUNTED`), the date of each figure or "today"
  (`WIKI_MAIN_COUNTED_TODAY`).
- The briefing's box, the player's notes, the mods' box and the links to the lists and years as before; a link to a page
  the reader may not open loses it, as on every page.
A past main page (`wiki://main@1951-06-01`, a comparison's or a history's) is made the same way as of its own day, each
item at the earlier of its day and the page's. With fog of war off, or every page live, the page is the one made without
the rule, byte for byte.

**A country's newspaper** (`wiki://paper/ENG`, section 4.2) is the country's page: the reader's own is live, a foreign
one at its country's day. **Its stories are held as the main page's news are** (12 December 2026,
`CWikiPaperPage.Known`): each at the day its own page is seen at - a battle's and the ships sunk in a battle by the
battle's, an encirclement's by its own, a war begun, joined or ended by the war's, the rest (an annexation, a surrender,
a puppet, an alliance, a pact, the convoys sunk) by the day of the countries it names (`SeenDayOfParties`), live where
the reader's side is among them - and **left off** where it was told after that day; on a foreign paper, at the earlier
of that day and the paper's. A story told by an hour is told the same at every later hour - a battle once over, ships
sunk by the last of them - so nothing of it is estimated. What is left off is out of the front page, "From the fronts",
"In brief" and the rule's note alike. Until then the reader's own paper printed the whole week: on the vanilla 1942 save,
the United Kingdom's issue of 29 December 1941 told German-Soviet battles the reader could not open.

**What may be opened agrees with the days** (`CWikiAccess.Visible`): a page is there to open where its subject is held
by the day it would be shown at - its first hour (`FirstHour`: a battle's first engagement, a campaign's first battle, a
war's start, a unit's or a ship's making, an encirclement's forming, a story's hour, an event's first firing, a
decision's first taking, a year's or a day's first hour) no later than the day's last - and it is not a present-only
page of a country not live. Held to it:
- **every link** of every page a restricted reader is shown (`CWikiRelink.Each`), its line of categories and its
  revision header's steps among them (12 December 2026): one to a page it may not open keeps its words and loses its
  link - the battle page of the reader's own war names the Soviet division it fought, but does not link it while the
  Soviet Union is known to a day before its raising;
- **the search** (`CWiki.Find`): its results, the battles a bare name tells apart, and a category's count of pages,
  read from the categories of the world's day as the category's page shows them; the disambiguation pages from it;
- **a hatnote's "For other uses"**: only where another page of the name may be opened;
- **the random article**: drawn only from pages the reader may open;
- **a comparison** (`ComparePage`): its later day no later than its subject's day, and none where its earlier day is
  not before it; **a page's history**: made from the record cut at its subject's day, so its months, its revisions and
  "cur" stop there; **the revision header**: its revisions those before the reader's day.

A link's title is the name the page gives it where it was made; a page opened through it is titled as of its own day,
which may differ by its numbering - "the Battle of Pinerolo" before the second was fought (*Not established*).

**The intelligence briefing**, `wiki://discoveries` (`CWikiDiscoveriesPage`), and its box at the top of the main page's
right column under a rule that restricts: what was **collected** in the last fortnight - the last month's where the
fortnight collected nothing (`WindowDays` 14, `QuietWindowDays` 30) - each entry with its source and the day it was
collected, windowed and ordered by that day, the latest first, never by the revision's own date. **Diplomacy is not
intelligence**: what an alliance, a faction, a puppet or an overlord released - a former ally's day held, a page live
by it - is not listed, and a war of the reader's side or an ally's ending opens nothing it did not hold. **Three
sections, by how each entry was obtained** (12 December 2026; until then four tables by what was released, the spies'
and the rest side by side with a source column), every figure a count of the record's rows. The lead counts each:
"Released to your intelligence in the last 14 days: three entries through espionage, no entries by other means and 52
entries by the time passed by." (`WIKI_DISCOVERIES_LEAD`, `WIKI_N_ENTRIES`).
- **Pages fetched through espionage** (`WIKI_DISCOVERIES_ESPIONAGE`): what the reader's spies released, in two tables
  under subheadings, **no source column** - every one is the spies':
  - *Newer revisions*: each country not live whose day was collected in the span by espionage - the day it is known to
    now, the day collected, the span released and what the record told of it in the span (technologies, laws, changes
    of minister, events, decisions, wars joined or left), and "Compare", the country's page as known at the start beside
    its page now (`wiki://compare/<then>/<now>/country/<TAG>`; none where the earlier day is before the record);
  - *Pages to read for the first time*: each war, battle and unit not live whose subject began after the day the reader
    saw it at at the fortnight's start and by the day it sees it at now - collected on the first day the page's day
    reached its beginning, by espionage - the page, its kind, when it began and the day collected; at most 200.
- **Fetched via other means** (`WIKI_DISCOVERIES_OTHER`): a war ended, a country annexed, one surrendered to the reader's
  side, in the span - the page, its kind, the means that opened it (`WIKI_COL_MEANS`: War ended, Annexation, Surrender)
  and the day collected, that day's; a country by `OpenedBy`, so a surrender to another side, or one followed by an
  annexation, is not listed as a surrender. What such a record opened is live, so no page new is the other means'.
- **Time passed by** (`WIKI_DISCOVERIES_TIME`): each country not live whose day was collected in the span by time alone -
  a year gone by, which moves every day - after the rest so as not to bury them: the country, the day it is known to now
  and the day collected.
An entry is in one section, by the term that gave its day where it was collected: a country whose spies and the year
both moved it in the span is the spies' where they gave the later day, time's where the year did. A page time alone
released is not among the pages to read for the first time: its country's row says the day it is known to, and every
page of it begun by then may be read - on the vanilla 1942 save as Germany those had been the whole table, twenty units
a year old. The box lists six entries, time's left out, by the day collected and on one day in the briefing's order - a
newer revision, a page new, then a record opened - one to a line, the page's title as its link and the day collected,
no source: "Soviet Union – Collected: 22 April 1941" (`WIKI_MAIN_INTEL_COLLECTED`); then "Full intelligence briefing…".
With none it says "Nothing new through espionage or other means in the last 14 days." (`WIKI_DISCOVERIES_QUIET`, the
span looked over). With fog of war off the page says every page is shown as it stands, and the main page has no box. It is made only as the page or the main page is, from the shared view (below): nothing of it is worked out
a frame at a time. The spotted units, the masked labels and the estimates of its first form are gone with the rest.

**A country with no government** (12 December 2026). A country whose files declare no minister - the rankings' rule,
asked through the same `CWikiRanking.Ranked` (section 4, *A country's figures*) - is no nation, and is left out of the
briefing's three sections and the main page's box (`CWikiDiscoveriesPage`): no row of its own in *Newer revisions* or
*Time passed by*, no annexation or surrender of it among the records opened, and no page of it alone - its units, a war
of none but such countries - among the pages new; a battle or a war it shares with a nation stays. Nor does it hold back
the world's day (`CWikiAccess.World`): before, a mod's helper the reader had no spy in kept every page about the world a
year back however well the reader knew every nation. Its own page stays, by its link, at its own day. Nothing names a
tag: the Wiki asks the files, and assumes nothing of a mod. On BlackICE's 1952 save as Germany, the helper `OMG`
("BlackICE") was in *Time passed by*; it is gone, and nothing else changed (*Checked*).

**One view is shared** (`CWiki.Access`): the one made last answers every page, search keystroke, link and random article
while the record read, the hour, the rule, the country, the end of the game and `debug spy` are the same
(`CWikiAccess.Answers`), so what it works out - a country's day, a page's - is worked out once. **The pages made are kept
by the reader** (`CWikiAccessKey`, `CWikiAccess.KeyOf`: the rule, the country and the day): a change makes the window's
pages, its search and its tabs again, while `CWikiRecord` stays shared. The key reads nothing of the record or the world,
and the window makes it again only when the rule, the day, `debug spy` or the end of the game moves - not each frame;
where every page is live it is one key that never changes, so fog of war off costs nothing. The window keeps its pages by
the day under every rule, so a change within the day - an alliance, a spy trained - shows on the next. **The record cut
at the world's day is kept apart** (`CWiki.PastRecord`, `world`; 12 December 2026): the search reads a category's
members from it at every keystroke, and the three other cut records kept, the last days read, were enough for three
foreign pages to put it out - the next letter typed cut the record and made its categories again. It is kept until
another day is the world's, or the record grows, and any page of that day reads it.

**A map video and the other savings.** A film draws every division from the record, so under a rule that restricts
the reader it ends a year before the game's day, and is not offered where that leaves nothing (`video.md`, section 8)
- the dialog, a URL command's `video` and `--export-video` alike. A saved page, its picture, its card and a table's
CSV are made from the page as it is shown, which is the reader's already.

**Checked** (12 December 2026, `OpenHOI3.SaveCheck wiki ... intel=`, which writes for each address the day the reader
sees it at and whether the page is, line for line, the page an open reader reads as of that day - `CWikiPageText`'s
lines, the briefing's box aside - and the game's hash before and after; `savecheck.md`, `wiki`):
- The vanilla 1942 save (1 January 1942) as the United Kingdom, which holds one spy in Finland (factor 0.35, 190 days).
  With fog of war on: the main page as of 1 January 1941 (the world's day; since made today, below), Finland as of 25 June 1941, the Soviet Union
  as of 1 January 1941, the Battle of Kutno (Germany and Poland, 1939) as of 1 January 1941 - each its revision of that
  day line for line; the United Kingdom, the USA (an ally), Kastoria (fought by the reader's side) and the wars it is
  in, or that ended (5, 6), live; the First Battle of Molodeczno and the 2nd War of German Aggression (September 1941)
  not to be opened, and a search for "Molodeczno" finds the province alone; the Soviet order of battle not shown.
  With it off every page live. The hash untouched under each.
- BlackICE's 1952 save (1 January 1952) as Germany, with spies in thirteen countries: Bulgaria as of 15 December 1951
  (17 days), the Soviet Union as of 11 September 1951 (112), Sweden as of 1 January 1951, the Second Bombing of Tokyo
  (June 1951), the United Kingdom's on Japan, as of 25 June 1951 (the earlier of their days: the United Kingdom's 169
  days back, Japan's 190; since seen at the best-known one's, 16 July 1951, below) - each its
  revision line for line, the Soviet Union's 3,151 lines; a battle of 1951 between countries known to before it not to
  be opened; Germany's own battles and wars live. As the United Kingdom: the USA live, the Soviet Union as of 1 January
  1951. The hash untouched.
- **Fog of war off as without it**: 27 addresses of every kind on the vanilla 1942 save - the main page, countries,
  battles, wars, an order of battle, a province, lists, a year, a day, a memorial, commanders, two past pages, a history,
  a comparison, the stories, the shipwrecks - and a search, with `links`, written by the tool built before the rule
  (`a3e4a565`) and by this one: the same but for the main page's "Did you know", drawn by chance.
- **The main page made today** (12 December 2026, after fog of war became on or off), the tool writing for each subject
  the main page links the day it is seen at: on the vanilla 1942 save as the United Kingdom, the page live, Germany's,
  Japan's, Italy's and Nationalist Spain's industry as of 1 January 1941 (316, 202, 113, 64 IC, each its country page's
  "IC (1 January 1941)" then), the Italian division's march 168,600 km as of 1 January 1941 (its page then: 168,570; open,
  259,800), the featured battle, the news and the wars the reader's side's, live. On BlackICE's 1952 save as Germany: the
  Soviet Union's industry 2,056 IC of 1 November 1951 (known to 10 November), the USA's 4,297 of 1 December (9 December),
  China's 915 of 1 January 1951 - each its page's of that day; "On this day" the First Battle of Uska Orochskaya (1950)
  as of 10 November 1951 and the Battle of Betuwe (1950) as of 28 October, titled and costing 1,308 and 782 men as their
  pages of those days; the longest battle, the Fifth Bombing of Pekalongan, 1,536 days as of 21 November; the division
  that marched furthest 123,000 km as of 1 January 1951 (its page: 123,010); no news in the last two months the reader
  may know; the developing stories none, every open one foreign (since a story with one live subject is told, below). With fog of war off the main page of both saves is the
  tool's before the change byte for byte, and the hash untouched under each.
- **Daily rows, sources and days collected** (12 December 2026, `intel=on`): on the vanilla 1942 save as the United
  Kingdom, Finland's page "This is the latest revision available to our intelligence." and "Source: Espionage [collected:
  1 January 1942]", the Soviet Union's "Time", the list of countries "…as of 1 January 1941." (since the same two lines and
  a revision header, below); the briefing and its box
  each entry with its source and day collected, ordered by it. On BlackICE's 1952 save as Germany, Bulgaria Espionage
  and Sweden Time; a quarter played on from it (1 April 1952): `intel_change` 3,210 rows, where a row a month for each
  pair would have been 5,752 - some 1,900 the first day and about 14 a day after - 0.01% of the record's 33.2 million
  rows. The hash untouched under every page, and ten midnights recorded and not the same on both saves.
- **The causes named, time apart** (12 December 2026, `intel=on`, the vanilla 1942 save): as the United Kingdom the
  briefing's newer revisions Finland alone (Espionage), its new pages two Finnish units, and "Released with time" the
  Soviet Union, Germany and the rest, known to 1 January 1941 and collected 1 January 1942; the box three lines,
  "Finland – Collected: 1 January 1942" and the two units. As Germany, with no spies in the record, the briefing is the
  time table alone and the box "Nothing new…", where before it had twenty units a year old. The ended War of Japanese
  Aggression is live, with no source line. No war ended, no country was annexed and none surrendered in the window, so
  "War ended", "Annexation" and "Surrender" are shown by the tests alone. The hash untouched.
- **The briefing by how things were obtained, and a page of several countries at its best-known one's day** (12 December
  2026, `intel=on`): on the vanilla 1942 save as the United Kingdom the briefing's lead "three entries through
  espionage, no entries by other means and 52 entries by the time passed by", its espionage section Finland's newer
  revision and its two units, no source column, then "Time passed by"; the box the same three lines; the main page and
  the list of countries as before the change, line for line. On BlackICE's 1952 save as Germany: 12 newer revisions and
  200 pages new through espionage, 53 by time; the Second Bombing of Tokyo (June 1951), the United Kingdom's on Japan, now
  as of 16 July 1951 - the United Kingdom's day, 169 days back, where it was Japan's 25 June - "Source: Espionage
  [collected: 1 January 1952]", its revision line for line; the main page and the list of countries as before, line for
  line. The hash untouched under each.
- **A country with no government** (12 December 2026, `intel=on links all`, the list of countries, the briefing and the
  main page, each set beside the tool built before the change): on BlackICE's 1952 save as Germany `OMG` ("BlackICE") is
  gone from "Standing" (70 where there were 71) and from "Time passed by" (52 where there were 53), the criteria's "[?]"
  naming it, the main page's "88 countries" where it said 89; no other line changed, so no other country is gone, and
  the world's day stays 1 January 1951. On the vanilla 1942 save as the United Kingdom, all three pages line for line
  as before - the Partisans, who declare no minister either, kept among the landless. The hash untouched under each.
- **The world's figures of their day, the reader's paper, its stories and the search** (12 December 2026, `intel=on`):
  on the vanilla 1942 save as the United Kingdom the list of countries, seen at 1 January 1941, "IC (1 January 1941)"
  with Germany at 316 where it gave today's 343, the Soviet Union at 259, each country's alliance of that day, the
  capital column left out (the record holding no capital by that day), the two lines and "Revision as of 1 January
  1941" over it. Its issue of 29 December 1941 of the United Kingdom's own paper without the German-Soviet battles
  ("Soviet forces won at Glebokie, Klesow and Molodeczno", the First Battle of Wilejka, "German forces threw back
  attacks at Krzywicze and Stepan"), the Soviet submarine sunk and "From the fronts" they made, where the open reader's
  has them; the Italian ships and the German submarine sunk, and the British and American raiders, printed. "Did you
  know" draws again on stories of the reader's side that name a foreign subject - a British ship that sank a foreign
  one, a British commander's sweep of a foreign one - and on those of an ended war's battles. On BlackICE's 1952 save as
  Germany, "panzer division" typed after the pages of the Soviet Union, the USA, the United Kingdom, China and Sweden,
  each of its own day: 14 ms for the first letter and 124 ms in all, where the tool built before took 631 and 725 - the
  world's record cut and its categories made again; Sweden's page, at the world's day, 309 ms where it took 758. The
  hash untouched under each.
- **Speed**: on BlackICE's 1952 save the restricted main page takes 4.8 to 5.0 s made first in an hour (the open one
  3.8 s), 0.37 s again within it - before, made at the world's day, 8.4 s; most of the difference is the battles of the
  record cut at each day a chosen battle is told from (0.45 to 0.75 s a day). A foreign country's page of a new day
  1.5 s, a battle's 0.3 s to 1.5 s.
- `WikiIntelTests`: the lag at its edges and in the table's cases; a day never before the record's first and never
  going back; a foreign country's page its own revision at the reader's day line for line, with no spy and with ten,
  its header and hatnote; the reader's own and an ally's pages live, a foreign order of battle not shown; a battle of two
  foreign countries none before it began, then at its better-known side's day with that side's source and day
  collected while the list of countries keeps the other's year, one the reader fought live, one of an ended war live; search, links and random articles held to the days; a comparison and a history no later than the reader's day;
  fog of war off as without it, the end of the game and `debug spy` live; the briefing's sections - the spies' two
  tables with no source column, the other means' with each one's means, time's - its lead and the main page's box; the shared view and the window's key; the rule's save key - `yes`, none for off, `no` off -
  its switch's names, the old modes' no names, and `intel_change` through a save - a row only where a pair changed, none again after a
  load; spies placed and taken away within a month keeping what they unlocked and the day collected; the year floor
  collected the day time releases it; the two lines on the latest revision, the caveat on an earlier one opened on
  purpose, the same two lines and a revision header of its day alone on a list's, none on an ally's; the list of
  countries, the neutrals and a category of countries as of the world's day - industry the month's count of that day
  and the column so dated, alliance and land of that day, ordered by them - and with fog of war off today's; the
  reader's own paper without a battle of two foreign countries known to a day before it, printing it once its day
  passes it, and the reader's own battle printed; a story told where one subject is live, the reader's battle naming a
  foreign division, and left off where none is; the briefing ordered by the day collected and a
  former ally's day kept out of it; the main page made today - the reader's own war and
  battle in its news and its industry today's, a foreign country's industry its page's of the day it is known to and a
  battle of two foreign countries in the news titled as its page of that day, a foreign battle, war and division not
  held by their day nowhere on it and not counted, and with fog of war off or `debug spy` the page made without the rule.
- **The Wiki behaviour** (12 December 2026): `WikiBehaviorTests` - a new game Normal, the record kept and the fog on;
  each value setting the two rules and read back from them, no record Disabled whatever the fog, so the two ticks give
  the same three; a press stepping Normal, No fog of war, Disabled and round. `LobbyWikiBehaviorTests` - the values'
  words the mod's or the engine's, the lobby's chat line, each value carried to another machine by
  `CLobbyOptionValues` as the two rules, and a shorter line, an older host's, leaving the fog as it was.
  `WikiIntelTests` - the key written `yes` and `no`, read back into a fresh game of either rule; a save without it read
  off though a new game's is on; a faithful game's save without it. The vanilla 1942 save, which has no key, written
  back by `OpenHOI3.SaveCheck write` with `openhoi_wiki_intel=no` its one new key of ours. Not looked at in the window.

**The pages beside the rule** (the review of 12 December 2026; `WikiIntelTests`, section 12). Five places read the
record as it stands on a page the rule calls live, or beside it:
- **a country page's "Beside the world"** ranks the country among all the others and names the highest and the lowest
  with their figures: read from the record cut at the world's day wherever that is before the page's own
  (`CWiki.BesideTheWorld`) - on the reader's own page, live, it gave "Manpower pool ... Highest: Germany (4,224,369)",
  Germany's of the month, where Germany's page gave the figure of a year before;
- **the notes' `{{figure|...}}`** and a note's bare link read the record no later than the day the reader sees the
  figure's subject at - its country, battle or war - and a subject the reader has no page of is told as one the record
  does not hold (`CWikiTextSource.Seen`, `RecordOf`): a note read any country's industry and manpower of the month;
- **a disambiguation page** describes each entry from the record of the day the reader sees it at
  (`CWikiDisambiguationPage.Build`, `describedFrom`), where "lost in 1941, last led by ..." and a battle's victor were
  today's;
- **a talk page** takes its subject's title as the reader sees it, and has none for a subject the reader has no page
  of (`CWiki.TalkTitle`): `wiki://talk/war/9` named a war not to be opened, and told that it was there;
- **"For other uses"** is given only where another page of the name is one the reader may open (`AddOtherUses`, whose
  access was handed in and not asked);
- **the categories of the player's own notes** are live, not a page about the world with its two lines.

**Not established.**
- **A unit's or a ship's own hatnote among its namesakes** ("the second German ship named Z 1") counts every bearer of
  the name the record of the page's day holds, another country's among them; not held to what the reader may open.
- **The main page of a past day** (`wiki://main@1940-01-01`) and both sides of a comparison of main pages carry today's
  "Recent intelligence" box.
- **A minister changed with the clock stopped** moves the reader's factor today and, changed back before the day's
  turn, leaves no row: the day it gave is not kept.
- **Cost**: the main page under the rule reads every division's road again each game day (`DivisionKm` to an hour, not
  kept), and a past record is cut for each distinct day among a disambiguation's entries. Not measured.
- The page of a former ally, its day held by the alliance's last, names "Diplomacy" as its source, though the briefing
  leaves diplomacy out; whether it should say so is open.
- Every country known by time alone is collected every day, so under a fortnight's window each is a row of the
  briefing's "Time passed by", collected today.
- The caveat of a past page ("Some figures, taken from the game as it stands, are not shown for past dates, nor what the
  battles still being fought that day had cost.") is kept on an earlier revision opened on purpose; whether to word it
  otherwise there is open.
- The lists, categories, years and days are a year old wherever one country holds no spy of the reader's - the
  multi-country rule applied to the world. The main page's item-by-item rule could be theirs too; not decided.
- On the main page a story of the reader's own side still compares itself with every one of its kind - "the longest
  lasted 432" counts foreign encirclements - and a link's title is the name the item has at its day only where the item
  is told from that day's record (the battles, a pocket, a unit), not a war's.
- A page made from the record cut at a day is a past page with every past page's gaps (section 9, *What has no past is
  left out*). The reads of the game as it stands that a kind not kept for past days made - the list of countries'
  industry, alliance, overlord, capital and land, a category's, the traits', the neutrals' and the production page's,
  an event's province owner - are the record's of the day since 12 December 2026 (*A page about the world tells every
  figure as of its day*); the other pages about the world were looked over for those reads, not proven free of every
  one. A trait's holders' and an event's owner's are not checked by a test.
- A war or a battle of the reader's side is live, enemy figures with it; a war the reader's ally of today fought on the
  other side - Italy, Hungary and Romania in BlackICE's 1952 save, Allies since - is live for the United Kingdom too.
- A page's title in a link or a search's result is the name it has where the link was made, not always the title of its
  revision (a battle's numbering).
- The mods' articles and the mods' stories read the game as they stand: a mod is handed the country played, and what it
  shows is its own. A chart's shapes keep their links.
- Not tried in the window: the client's Wiki under a restricted rule, past pages from a link with no day.
- **A country a mod keeps for its scripts.** BlackICE's `OMG` ("BlackICE"), which holds the mod's global flags, holds
  land - "OMG Island", a province of two pixels in the Pacific with 9 IC - so it met the list of countries' rule ("held
  land or fought in a battle") and was listed as standing and in the briefing's time table (12 December 2026, BlackICE's
  1952 save). Settled the same day by the rankings' rule, its files declaring no minister (*A country with no
  government*, above): it is out of the list of countries, the briefing, the main page's box and the world's day. The
  other pages that list every country holding land - the categories, the rivers of nations - were not looked over for it.
- A story is seen at the latest of its subjects' days and a comparison at the earliest; whether a story of a unit and a
  commander of two countries should be the comparison's is open.

## Not established

- A unit's side on its map is reckoned toward its last owner over its whole service (section 5a, *What is exact*): one
  captured or given away is shaded toward the country it ended with, even for its steps under the first.
- **A unit's whole service is credited to its last owner** outside its battles' own rows: its page's lead ("an Ethiopian
  division", the 29a Divisione 'Piemonte' given by Italy to Ethiopia on 3 May 1936, which "has taken four provinces from
  Ethiopia" as an Italian one), and the record book's boards and a country's records, which list a unit once under the
  country it ended with (the Records of 1936 list Italian divisions under Ethiopia). The record has what an exact
  telling needs - `unit_owner` keeps every change of owner, and `battle_unit.owner` the owner in each battle - but the
  record book keeps one row a unit for its whole service; crediting each owner its own part means splitting every unit's
  bouts by owner across the boards, the country records, the rivalries and the unit page. Left as it is (4 December 2026,
  to be taken up on its own).
- **A country's life is one span** (`CWikiLifetime`): from the start or its first forming to its last annexation. One
  annexed and formed again - land coming to it after its annexation - is told as standing throughout, the game's changes
  of its laws and posts while it was gone counted as its own, and what it was formed with the second time as adopted.
  Nothing in the test games does this; telling each life apart means a span a forming.
- In a record begun before `technology_start` (4 December 2026), a level a country gained two at a time in one day is
  read, for the firsts in the world, as held from the start one too high (`CWikiFirsts`): a first is then left out,
  never claimed wrongly. A record begun since counts from the levels it kept.

- Pacts, the war goals enforced, the peaces' offers and the exiles are in the record from 4 December 2026 alone: a save
  recorded before has none from before its load: its pages count them from the load, saying so, and say "Not recorded" as
  of a day before it (`playthrough.md`, section 7). A pact's terms - a trade's
  goods, an alignment's faction - are not kept, nor peace offers declined. Who an event fired from is not in the record,
  nor what a bombing destroyed.
- English only, by this fork's choice: phrases are built of parts in English order, an article ("a", "an") chosen by
  its word's first letter, "the" before a country by its name.
- A page is made from the record as it stands when the page is asked for: opening one in a running game reads what the
  record has gathered since the last (tens of milliseconds on a 1942 save), and waits for a pause between hours. A
  search reads nothing again; it takes what the last page read, and what the game holds now of its wars, governments,
  commanders and countries with units.

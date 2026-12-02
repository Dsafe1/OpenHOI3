# OpenHOI3Pedia

**Ours**: an encyclopedia of the playthrough, in the game - a main page, a list of every country, and a page for every
war, campaign, battle, commander, politician, unit, ship, province, encirclement and country, written from the playthrough record (`playthrough.md`) as an
encyclopedia's articles are: an infobox, a lead, sections that tell the story, and a chapter of statistics at the end
for the reader who wants the figures. Proposed by this fork on 2026-12-02 for an in-game encyclopedia, named
OpenHOI3Pedia: prose first, an encyclopedia's look at a glance, the figures in a chapter of their own. The decisions
that depart from the project's rules are proposed, each its own entry in `docs/compatibility.md` (39 to 42), for the
project to keep or drop one by one.

`lib/OpenHOI3.Interface/Pedia/` - what each page says, tested (`tests/.../Interface/PediaTests.cs`): `CPedia` the entry
(a page by its address, search), `CPediaRecord` the record as the pages read it (battles, campaigns, victors, event
texts), `CPediaWords` the words, the pages `CPediaMainPage`, `CPediaWarPage`, `CPediaCampaignPage`, `CPediaBattlesPage`,
`CPediaBattlePage`, `CPediaLeaderPage`, `CPediaMinisterPage`, `CPediaUnitPage`, `CPediaShipPage`, `CPediaProvincePage`,
`CPediaPocketPage`, `CPediaCountryPage`, `CPediaCountriesPage`, and the page's model (`CPediaPage`, `CPediaSection`,
`CPediaBlock`, `CPediaTable`, `CPediaChart`, `CPediaInfoRow`, `CPediaRun`, `CPediaAddress`, `CPediaCampaign`,
`CPediaLosses`, `EPediaKind`). `src/Screens/CPediaWindow.cs` - the
window. `OpenHOI3.SaveCheck pedia` - any page of a save as plain text (`savecheck.md`).

## 1. Where it is

- In an **enhanced game** - one that keeps the record - by its folders or by the save it was loaded from
  (`compatibility.md`, entry 42); for a country played and in a game watched with nobody played.
- **F9** shows and hides it, on the main page or the page last read; **Shift+F9** opens the page of what is selected on
  the map - the first unit selected, else the province (entry 41). A **button in the screen's top right corner**, a
  serif W - a mod's `topbarbutton_openhoipedia` where its interface declares one, else one the engine adds (entry 40).

## 2. Battles, as an encyclopedia counts them

- **A battle** is the game's engagements of one kind at one place, each begun within a week of the last ending - within
  a month at a city (victory points, or urban ground), whose battles have lulls, for a battle's first ninety days; after
  that a week again, so a front standing still at a city is not one battle of years. A land battle ends where its
  province changed hands between two engagements: the next fight there is a new battle.
- **Its sides are two camps**: those who attacked first, and those they attacked - whichever side the game puts each in
  an engagement, a counter-attack being the defenders attacking.
- **Its victor**: on land, the attackers if a country of theirs took the province during it or two days after; else, on
  land and elsewhere, the camp that won more of the engagements decided; even, the victor of the one that ended last;
  none decided, none.
- **Its losses** in its own terms: men on land (a strength point is a hundred men, the game's own rule), ships sunk at
  sea (`ship_sunk.battle`), air strength in the air - a fleet's or a wing's strength is not men.
- **Its name** is its kind and place - "Battle of X" (`BATTLE_OF`), "Air battle over X", "Bombing of X" (`BOMBING_OF`),
  "Air attack at X", "Air attack on shipping at X" - and for a land battle, where the record says more:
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
  where sixty days pass without a battle between them, named after the country that defended most of them ("Polish
  campaign"), told apart by their foremost province where two share a name; those of fewer than ten battles counted and
  not listed. A campaign's id is its first battle's.
- **Men in the field**: a campaign's, each side's land units in the theatres of its battles on the first of each month;
  a war's, every division of each side's countries while at war, wherever it stood. A country's men under arms are its
  divisions alone.

## 3. Addresses and search

Every page has one, `ohp://<kind>/<id>`: `ohp://main`; a war's number (`ohp://war/5`); a campaign's id
(`ohp://campaign/6876`); a list of battles (`ohp://battles/war-5`, `ohp://battles/campaign-6876`); a battle's number
(its first engagement's); a leader's id; a unit's id; a ship's id (`ohp://ship/...`, as a brigade of its fleet); a
province's id; an encirclement's number (`ohp://pocket/1`); a politician's country and number (`ohp://minister/GER-1`,
the number being his country's alone); a country's tag; and `ohp://countries`. They are the record's own, the same in every
copy of a playthrough, so a link copied by one player opens the same page for another in the same game.

The address box takes an address, or words to search for: a page whose name holds every word typed, case and accents
aside ("lodz" finds Łódź), among wars, campaigns, countries, battles, commanders, politicians (those the record saw take a post, and those in
office), provinces, units and ships; each result
with its kind beside it (a battle's year, a unit's or a commander's country).

## 4. The pages

Each: an infobox (right), its kind and title, a lead, sections that tell, and **Statistics**, a chapter at the end.

- **Main page**: a welcome with the count of wars, battles, commanders, units and countries; a featured battle (the
  bloodiest on land); in the news (the bloodiest land battles of the last two months, the latest wars and annexations);
  on this day in earlier years; did you know (the largest pocket, the longest battle, the commander and the unit in most
  engagements); a link to the list of every country; in its box, the player's country, every war, the great powers by
industry and the list again.
- **Countries**: every country that holds land now or that the record saw annexed or at war, in a sortable table -
  capital, alliance, industry, wars, battles, standing or annexed and when.
- **War**: dates, belligerents, the foremost commander of each service, casualties; its campaigns, each a link, and a
  link to the list of all its battles; its encirclements; its casualties and commanders told; statistics - each
  country's losses with each side's total and both sides', the bloodiest battles, the men under arms of each side, the
  battles by kind. A war the record began in the middle of is told as already being fought.
- **Campaign**: dates, battles, belligerents, foremost commanders, strength as it began, losses; who opened it and
  where; its bloodiest battles and a link to all of them; its encirclements; statistics - the men each side fielded in
  its theatres month by month (a chart), each country's losses.
- **List of battles**: every battle of a war or a campaign in a table its reader sorts by any heading - began, days,
  kind, sides, victor, men lost, engagements.
- **Battle**: dates, place, terrain and weather in words (`WEATHER_*`), result, belligerents, commanders, strength on
  land, losses; background (the ground, the weather of the first attack, the forces), the battle told engagement by
  engagement (a long one at its start and end, its middle summed up), aftermath; statistics - the ground's and weather's
  figures, each engagement's losses, each side's order of battle with what each unit lost.
- **Commander**: the portrait the unit panel shows (`gfx/pictures/portraits/`), allegiance, service, rank by the game's
  own names (`LAND_RANK1`...), skill, command, record, traits; career told; battles a table; statistics - engagements led,
  won and lost in each battle. A leader's sex is not in the record: the page names the leader where English would say
  "he" or "she".
- **Politician**: the portrait the government screen shows (`gfx/pictures/portraits/`), country, party (the
  ideology's name, an adjective in the game's words: "a National Socialist politician"), each post held - when, and
  what he was in it, the personality the government screen names - and who held it before and after.
- **Unit**: its counter's symbol (`GFX_counter_` and its first brigade's type, the middle of the sprite as a text draws
  it - a mod's own symbols with it), country - its last owner - type, active since, fate, headquarters, commanders;
  history told, a fleet's ships and the units ever under it each a link; battles a table; statistics - a division's or
  a wing's strength each month (a chart), its losses by battle. Its end is a sentence for each way a unit leaves the
  game: shattered, cut off, merged, disbanded...
- **Ship**: its class's symbol, country, type, in service since, its fleets, the battles they fought while it sailed in
  them, the ships it sank, its fate - sunk, where and by whom.
- **Province**: owner, holder, terrain, victory points, cores; the battles on it (sortable), the hands it passed
  through, and what else happened there - pockets named after it, units lost on it, events that named it.
- **Encirclement**: who was trapped and by whom, when, how large, whether a port still supplied it, how it ended, and
  every division lost in it with why.
- **Country**: a large flag, capital, head of state (a link), alliance, IC, army; one that no longer holds a province is
  told in the past, its end its annexation's day and by whom; its government now, each post's holder a link with his
  personality and since when; its wars, each a link with its side, when it fought and the men it lost; its history as a
  timeline a year at a time - events by their titles, each opening to its text, decisions, wars entered and left,
  annexations, alliances, laws, ministers (links); statistics - casualties by war (men, warships, convoy ships, air
  strength) with a total, IC, men under arms and manpower each month (charts), technologies a year.

An event's title and text are worded now, from the country's scope, as its window would word them: who it fired from
is not in the record. One whose title is not localised is named by its key; one no longer declared, by its number.

## 5. The window

**Show on map**: a page with a place has a button beside its title that centres the map there (`CMapView.CentreOn`,
which only moves the camera and may while hours run) and steps the window aside to show it; F9 brings the same page
back. The place is a battle's province, a province, a pocket's, a campaign's first battle's, a country's capital, and a
unit's last known place - where it was lost, else where the record last saw it move (`unit_moved`), else where it was
made - a ship's being its last fleet's. A list, a war, a politician have none.

Drawn with Dear ImGui, as the mod window is, in its look and typeface (`CModWindows.SetTypeface`, `ArmyGreen`): a
bar - back, forward, Home (the main page), the address box, Go, Copy link, Refresh - over the page, its text left and its
infobox right; links in running text (`ImGui.TextLink`); flags from `gfx/flags/<TAG>.tga`; a picture at the top of the
infobox, by a file's path or a sprite's name (`CSession.PictureLookup`); charts at the window's width with a value axis
and time ticks of months or years as the span suits. A table's figure columns are as wide as their widest figure; a
sortable table sorts by a heading's click, again the other way. A new page opens at its top. A run with a text behind
it - an event - opens and shuts as the button goes down, by the window's own count of what is open: the library's tree
node opens on the press over its arrow and on the release over its label, and one click opened and shut it again. The mouse's back and
forward buttons and Alt with an arrow step back and forward. The window is kept on the screen: the library remembers where it stood and how large it was, which on a smaller screen
than the last put it partly off it. A page is made only while the game runs no hours
(`CSession.GameBusy`), and kept and drawn every frame; it is made again on Refresh and on every move. A page takes 1 to
70 ms to make from a 1942 save (`OpenHOI3.SaveCheck pedia`).

## 6. Checked

- `PediaTests`: an address read and written; a phrase from a localisation key over its English; counts and their
  nouns, articles, a unit's end; a battle's page from a battle the record told - its name, sides, losses, story and
  order of battle; the main page, for a player and for a game watched; a province's page and a sortable list; search
  by every word, accents aside.
- `OpenHOI3.SaveCheck pedia <install> <1942 save> ohp://main ohp://war/5 ohp://campaign/6876 ...` on a 1936-1942 game:
  every kind of page made, its words read through.
- In the client, 2026-12-02, the 1942 save loaded as Germany: the main page, a war's, a battle's, a division's (its
  counter's symbol) and a commander's (the leader's portrait) drawn and looked at; `--click` on the top bar's button
  opening the window. **A scripted click does not reach the library's window** (`modwindows.md`, section 8): links, an
  event's text, back and forward, sorting, the address box and search are to be tried by hand.

## Not established

- A link from the game's own windows - the unit panel, the province view, the combat window - rather than Shift+F9.
- Pacts, how a war ended and what a peace gave are not in the record (`playthrough.md`, section 7); nor who an event
  fired from, nor what a bombing destroyed.
- English only, by this fork's choice: phrases are built of parts in English order, and an article ("a", "an") is chosen
  by its word's first letter; a translation would override the `OHP_` keys and live with the order.
- A page is made from the record as it stands when the page is asked for: opening one in a running game reads what the
  record has gathered since the last (tens of milliseconds on a 1942 save), and waits for a pause between hours. A
  search reads nothing again; it takes what the last page read.
- A unit's route on the map: the record holds every move (`unit_moved`); a map layer could draw it.

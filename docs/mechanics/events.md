# An event firing and a decision taken

When the original asks an event, how it fires, who answers and how, and how a decision is offered
and taken; and the two windows a person meets them in. `script.md` is how events and decisions are
read, `triggers.md` how their conditions answer and `effects.md` what their effects do; **this is
when and by whom**.

Sources: `reversing/findings/FINDINGS-events.md` (the candidate lists, the daily pass, the mean time
to happen) and `reversing/findings/FINDINGS-eventfire.md` (firing, answering, decisions and the two
windows). Nothing here was tried in a running game.

## 1. Which events are asked: each country's candidates

A country's **candidates** are the events its daily pass asks. They are made again **once a month**,
in the month's pass, which runs **after** the day's on the 1st, **and nowhere else** in an ordinary
game: the one other caller, a function of entering, runs only where the session's lobby has been
reopened - a multiplayer lobby's or a hot join's - which no single-player path sets
(`reversing/findings/FINDINGS-events.md`, *The load path*; `FINDINGS-weathersim.md`, A.4 and A.8).
`likely`: the link rests on that byte's writers and on the symptom players saw, not on a trace of
the loader; the other session's recordings of loads see no draw of the game's generator
for them between the lobby and the first hour.

- **A new game's** are made by the month's pass among the days it runs before its first hour
  (`tick.md`, section 6), with the date of its first day.
- **A loaded game has none until its month turns**: the lists are not in the save, a load does not
  make them, and a loaded game's entering runs none of a new game's days. So no event with a mean
  time to happen fires until the 2nd of the next month, and then every candidate has its first roll
  at once. Triggered-only events, fired by others, are not touched. *Exe-hardcoded*; a fault of the
  original, kept (`docs/enhanced.md`, *Script, events and weather*). BlackICE's DLL mends it by
  making the lists again a day or so after a load. *An enhanced game's* (the fix
  `saved_event_candidates`): **the save keeps each country's list**, in its order, and a load
  puts it back - so a loaded game asks what the saved one would have, from its first day, and
  the lists are still made only by the month (`savegame.md`, section 21).
Making them throws every country's away and then, for each event in the order the files were read
and each country **that owns a province** in the order the countries were declared, keeps the event
for that country where:

- it has at least one option;
- it is not `is_triggered_only`;
- it is not a `fire_only_once` event that has already fired (section 6);
- its `trigger` holds in a scope of that country - no province, no FROM - **looking ahead the days
  of the current month** (`triggers.md`, section 5, `date`).

So an event dated within the coming month becomes a candidate early, and a condition that turns true
mid-month waits for the next month to be asked at all. **The first day an event with a mean time to
happen can fire is the 2nd**: on the 1st the day's pass runs over the old lists.

## 2. The day's pass

Once a day, after the provinces' own day and before intelligence: for each country that owns a
province, in order, and each of its candidates in order,

1. its `trigger` is asked again, in a scope of the country that looks no days ahead;
2. where it holds, the **chance** of section 3 is worked out, and a roll is drawn on the game's
   generator: the draw with its top bit dropped, over 2^31 - a number from 0 to just under 1;
3. **where the chance is above the roll, the event fires** (section 4).

A candidate is not taken off its list when it fires: **an event without `fire_only_once` may fire
again on any later day** while its trigger holds.

Every scope a pass makes - this one and the candidates' - takes **one draw of the game's generator at
the start of the pass** as its seed and its state of chance, shared by all of them.

**The two days a new game runs before its first hour ask events as any day does** (`tick.md`, section 6) [exe;
`reversing/findings/FINDINGS-startshares.md`, section 7]: nothing but a tutorial keeps the day's pass from them. No
country has a candidate yet - the lists are made by the month's pass, which comes after the second day - so **none
fires, and each of the two days takes its one draw**. The month's candidates are those whose trigger holds after the
two days and before anything the days posted has run. Built so; at first no event was asked in
those days, and a new game stood two draws behind.

## 3. The chance of a day

From the event's `mean_time_to_happen`, in single precision as the original works it:

    days = its days
    each modifier whose conditions hold:  days = days x factor
    if days is not above 0:  the chance is 1
    else:                    the chance is 1 - 0.5^(1 / days)

So `days` is a **median**: an event of 30 days has an even chance of having fired after 30 days of
holding, 2.28% a day. The original works the power as `exp(log(0.5) / days)`, then
`exp(log(that))` again, rounding to single precision between each step, and so does this.

## 4. An event fires

In this order:

1. **A `fire_only_once` event that has fired** does nothing at all.
2. **Who answers**: the scope's country, or where it has none the owner of its province.
3. **A country nobody plays** - the AI - chooses an option (section 5) and **posts** the answer as a
   command: the option runs when the command does, at the next turn of the queue.
4. **A country a person plays** has the event **opened** for him: it waits on his list of open events
   for him to choose (section 7) - **unless this very event is already open** for him, when no second
   one is opened.
5. **The `immediate` block runs** - always, in the event's scope - after the answer is posted or the
   event opened, and before either answer's option runs. **An event fired again while it is open runs
   its `immediate` again** though it opens nothing.
6. A `fire_only_once` event is marked as fired - **now, when it fires**, not when it is answered.

The trigger is not asked here: whatever fires an event has asked it.

## 5. The AI's choice of an option

Each option's **weight** is its `ai_chance`'s days times its `factor` (both default to 1), times the
factor of each of its modifiers whose conditions hold - in single precision. Then:

- where the weights sum to nothing (or less), **option 0**;
- otherwise each option's **share** is its weight over the sum divided by a hundred, **cut to a whole
  number**, a roll from 0 to 99 is drawn, and the option is **the first whose running sum of shares
  the roll does not exceed**; a roll past them all is **option 0**.

So six even options have shares of 16, running to 96, and a roll of 97, 98 or 99 falls to the first
- three even options, running to 99, leave no roll over; and a first option weighing nothing is still
taken one time in a hundred, on a roll of 0.

**The roll is the game's generator's**, `% 100`. The original draws it on a fresh generator seeded
with the time of day, which no run can repeat; the choice made here is to draw it on the game's
own (`docs/compatibility.md`, entry 11).

## 6. `fire_only_once`

A game keeps the events that have fired with `fire_only_once`, by the event alone - **not by country**:
such an event fires once a game, for whichever country gets it first. It stays on other countries'
candidate lists until the month's rebuild, and the first test of section 4 stops it there.

## 7. A person's answer

An open event waits for its player's choice. **Choosing** posts the answer, as the AI's is posted.
**Unanswered for four months** of game time, the event answers itself with **option 0**, whatever the
AI would have chosen. The answer is a command which, when it runs:

1. does nothing where the event no longer exists;
2. sets the scope's state of chance back to its seed - so an option's rolls repeat the ones the
   `immediate` block began with;
3. runs the option's effects in the event's scope (`effects.md`).

It does not ask the trigger again, nor whether the event was open. Taking the event off the player's
list of open events is the answer's too.

*Ours*: the original's window counts the four months each frame, and only while it is shown; here the
game counts them each hour, so an event a person never looks at answers itself all the same.

**Saved and loaded**: the original keeps the list in its in-game screen and a save holds nothing of it, so an event open
when the game is saved is gone after the load - its option never runs, and a `fire_only_once` one, marked as it fired,
never comes again. The same in a game between machines each time it is synced, which is a save and a load.
*An enhanced game's* (the fix `saved_open_events`): **the save keeps the open events** with their scope, their seed and
their deadline (`savegame.md`, section 36), and their windows come up again. One open for a country no person plays any
more - the save taken up as another country, a player gone - is answered in the next hour as the AI answers its own
(section 5). In an observer game the country the AI plays in a person's place has its answer posted as the event opens, and
a save made before that ran holds the event without it: one still open in the second hour is answered again, by the option
the lobby set or the AI's.

**An answer raises a message before its option runs** - `EVENTHAPPENUS` for the player's own,
`EVENTHAPPENOTHER` and the rest for another's - `messages.md`, section 2.

## 8. The on_actions

Source: `reversing/findings/FINDINGS-onactions.md`.

**A province event is never a candidate**, so one with a mean time to happen **never fires on its
own** - in the original either. Only an on_action fires one. `common/on_actions.txt` names thirteen,
each a list of `weight = event` in file order. **An on_action takes the first of its events whose
trigger holds** in the scope its place in the game makes, and fires it (section 4); **the weights are
never read**, an id that is no event is passed over, and nothing found is nothing done.

**The pick does not ask whether an event has fired**: a `fire_only_once` event that has is still the
first whose trigger holds, and the firing then drops it - **so it stands in front of every entry after
it whose trigger is no stricter, for good**. In the base game 620 never fires behind 619, nor 720, 870
or 970 behind theirs; and of a side of several countries, only the first gets a fire-once battle event.

| on_action | when | THIS | province | FROM | seed |
| --- | --- | --- | --- | --- | --- |
| `on_battle_won`, `on_battle_lost` | a land battle decided - for **each country** that fought on the winning side, in order, and then for each on the losing side: **every win before every loss** | that country | the battle's | the first country of the other side | a draw of the game's generator, each |
| `on_air_battle_won`, `_lost` | an air battle decided, the same | | | | |
| `on_naval_battle_won`, `_lost` | a battle at sea decided, the same - **and even where one side has no country**, FROM then being none | | | | |
| `on_enemy_pride_sunk`, then `on_our_pride_sunk` | a ship that is its country's pride of the fleet sunk in a battle at sea, by the shot that takes it under | the shooter's country; then the pride's | none | the pride's country; then the shooter's | nought |
| `on_encirclement` | a province's first day without a depot, in a block of one controller with no working port; the province's **owner** answers | none | the province | none | a draw |
| `on_surrender` | a country at war whose surrender progress is full, every 30 days, before it capitulates | the country | none | the enemy that scores best | a draw |
| `on_coup_success`, `on_coup_fail` | a person's coup | the target | none | the instigator | nought |
| `on_nuke_dropped` | a nuclear bomb dropped | the bomber's country | the target | its controller | nought |

**A battle decided** is one with a side that has lost (`landcombat.md`, section 7): an air battle
nobody has lost at its fourth hour, a battle at sea broken off, a raid on a convoy and a bombing fire
none, and a land or an air battle where a side has no country fires none. **Each country's count of
battles of that kind fought goes up by one before its event is picked**, which `land_battles_fought`,
`air_battles_fought` and `naval_battles_fought` ask. **No scope carries the battle**, so every
condition about one - `is_winner`, a tactic's - is false in these events. The winner of a pride's
sinking gains 5 experience, to at most 100, and the game remembers the ship sunk and the ship that
sank it for `$PRIDE_SUNK$` and `$PRIDE_SINKER$` (section 11) - the last ones, whoever's.

**In Their Finest Hour the battles' and encirclement's on_actions find nothing**: it replaces the base
game's `BattleWon.txt`, `BattleLost.txt`, the naval and air pairs and `Encirclement.txt` with empty
files, so none of the 545 ids its `on_actions.txt` names for them is an event (`script.md`, section
10). Only the pride of the fleet's events are there. A mod that ships them gets them.

**Built**: the reading of the file, the pick, the battles and the pride of the fleet; and the two
coups (`espionage.md`, section 11), though only the intelligence screen posts one.
`on_encirclement` fires, the days without supply being counted (`supply.md`, section 18).
A battle's `last_*_losses` are kept, set before its on_actions (`triggers.md`, section 5.2).
`on_surrender` is `war.md`'s and `on_nuke_dropped` `nukes.md`'s.

### 8.1 Three on_actions of an enhanced game's own - ours

Written in the same file and form. In any other game each is reported and never fired. **Unlike the original's thirteen,
each fires every event of its list whose trigger holds**, in file order, not the first alone; a `fire_only_once` event that
has fired is dropped as it fires and hides nothing after it.

| on_action | when | THIS | province | FROM |
| --- | --- | --- | --- | --- |
| `on_unit_lost` | for each brigade, ship or air wing destroyed | its owner; the lender, for a unit on loan | where it was | none |
| `on_province_captured` | a province taken by force, a country's own won back too | who controls it now | the province | who controlled it |
| `on_monthly` | the first hour of a month, after all else the month does, for each country that owns a province, in the countries' order | the country | none | none |

- **Lost** is: beaten with no retreat, shattered, sunk, aboard something that was, cut off, left without land or a base, or
  stranded. Merged, disbanded, upgraded, removed by a script's effect, and gone with a country annexed or in exile or with a
  rising put down, is not lost.
- **What the hour took and lost is told at the hour's end**, the provinces first, in the order it happened: nothing changes in
  the middle of a battle, and what was lost is gone, so `brigade_exist` no longer finds it.
- **`lost_unit = "Bismarck"`** (`triggers.md`, section 9) tells which was lost.
- Each scope draws its seed from the game's generator, and **each event of a list after the first that fires draws one of its
  own**: an answer sets its chance back to its seed (section 7), so with one seed for all, two events of a list that each
  roll `random = { chance = 50 ... }` would always roll alike. A game whose files name none of the three keeps nothing and
  draws nothing.
- **A save keeps what is not told yet**: between hours there is only what an order did while the clock stood - an event's answer
  with `damage_units`, say - and it is told at the end of the first hour after the load, as it would have been without one
  (`savegame.md`, section 34).
- A capture fires for every province of an advance. **An `on_province_captured` event without a trigger that narrows it down
  fires some thousands of times in a war.**

### 8.2 Two on_actions of our own: a province encircled, a province sieged

*Ours*, an enhanced game's alone (`CCutOffProvinces`, `COwnOnActionReader`), on the user's word. `on_encirclement` cannot
carry a siege: it fires once, on the first day without a depot, and never for a pocket with a working port, which is a
depot itself, nor for a capital with industry, which is one too, nor for land taken into a pocket (`supply.md`, section
18). So there are two more, each named for what it asks:

| on_action [mod] | a province counts while |
| --- | --- |
| `openhoi_on_province_encircled` | it draws on no depot and its area has no working port - `on_encirclement`'s own test, asked every day. At peace too, as the original's: islands with no port and land beyond a neighbour count from the start |
| `openhoi_on_province_sieged` | an enemy holds land that touches it, and no land beside it is its holder's or a friend's |

- **Each fires on the first day and every seven days after** [exe] - days 1, 8, 15 - in the day's pass, right after every
  province's own day. All provinces are counted before the first event runs, and one that an event of the same pass
  hands over fires none: its new holder's count begins the next day.
- **What has to happen every time goes in the event's `immediate`**, not in an option. An event opens for a person only
  while that same event is not open already (section 4), whatever the province: of two provinces sieged on one day he
  gets one window, and a window left unanswered keeps the weeks after it from opening. `immediate` runs at every firing,
  for a person as for the AI; an option is for what may be missed.
- **They are written in `common/openhoi_on_actions.txt`** [mod], a file of ours in the form of the original's, which the
  original never opens. The events are `province_event`s in the mod's own event files. The first whose trigger holds
  fires, and the weights are not read, as above.
- **THIS is the country that holds the province**, and answers - not its owner, as with `on_encirclement`: a pocket on
  enemy soil is its garrison's. `FROM` is the enemy that holds most of the land beside it, the first met of equals; none
  where no enemy's land touches it. The seed is a draw of the game's generator, made only where the file names events, so
  that a mod without it plays as it did.
- **The days are asked by `openhoi_days_encircled = N` and `openhoi_days_sieged = N`** [mod]: **at least** N days
  so, today counted, of the scope's province; false with none. So `NOT = { openhoi_days_sieged = 2 }` is the first
  day. They answer in every trigger, a decision's too, whether or not the file names events.
- **Sieged, closely**: the sea is not asked, so a port can be sieged, and `port`, `is_blockaded` and `is_capital`
  tell those apart; an island with no land beside it cannot be. An impassable border is neither a way out nor an
  enemy's. A strait to friendly land is a way out, and one to an enemy alone makes no siege. A friend is who
  `CCountryLists.IsFriend` says, the holder's military access through the other's land counted and not the other's
  through his; a neutral's land and nobody's are no way out. Rebels are an enemy, and land they hold counts for neither.
  **It is asked province by province**: in a pocket of two or more, each still touches friendly land and none is sieged.
- **Whether anybody stands there is not asked**: `units_in_province` or `country_units_in_province` does.
- **A new holder starts both counts again**, and land that changed hands since the last hour's end is counted from the
  next day. They are saved (`savegame.md`, section 33) and a load leaves them as they were, where `out_of_supply_days`
  comes back one higher. A save from before them starts at nought.

    # common/openhoi_on_actions.txt
    openhoi_on_province_sieged = {
    	10 = 49100
    }

    # events/...
    province_event = {
    	id = 49100
    	is_triggered_only = yes
    	trigger = {
    		openhoi_days_sieged = 22
    		has_building = land_fort
    	}
    	immediate = {
    		land_fort = -1
    	}
    	option = {
    		name = "..."
    	}
    }

which takes a level of fort every week from the 22nd day on.

## 9. Decisions

**Offered**: a country's decisions are its **diplomatic** ones - the `diplomatic_decisions` blocks -
in file order, those whose `potential` holds, asked in a scope of the country with nothing else and a
seed of nought. **The political ones are read and never offered**, to a person or to the AI. A
decision **may be taken** where its `allow` holds too.

**Taking one** posts a command carrying the decision's **name** and the scope. It is asked again just
before it runs - its state of chance set back to its seed, then `potential` and `allow` - and dropped
where either fails or the name finds nothing (the diplomatic decisions first, then the political).
When it runs:

1. its state of chance is set back to its seed;
2. **its effects run**, in the scope;
3. the country's modifier is made again, and its province's where the scope has one.

**Nothing records that a decision was taken**: it may be taken again whenever `potential` and `allow`
hold - taking one once is the script's affair, a flag set in its effects and asked in its
`potential` by custom. *Ours*: the original files an entry in the country's history that it never
applies; there is no history here to file it in. Its message (`messages.md`, section 2) goes out before its effects run.

**The AI takes decisions in its Lua scripts** - the original's own C++ reads `ai_will_do` nowhere -
through its foreign minister, once a day: `ForeignMinister_EvaluateDecision` for each diplomatic decision
that may be taken, an answer above nought posting it, and a decision a script ties to a prepared war
posted when the war is ready. Built: `foreignminister.md`.

**A decision in a country's history** (`decision = X`) is run when a new game is made - **if** its date
is by the start; every one in the base game's and Their Finest Hour's history is dated after
1 January 1936, so none runs here, and none is read.

### 9.1 A decision against a country - ours, an enhanced game's

    buy_metal = {
        potential = { ... }
        target = { limit = { NOT = { war_with = THIS } metal = 500 } }
        allow = { money = 50  FROM = { metal = 1000 } }
        effect = { metal = 100  FROM = { metal = -100  money = 50 } }
    }

With a `target` block a diplomatic decision is **offered once for each country it may be taken against**, in place of a copy
of the decision for each:

- **`potential`** is asked first, once, of the country alone: there is no FROM in it yet. Where it fails nothing more is asked.
- **`target`'s `limit`** is then asked of every other country that owns a province, in that country's own scope, with **THIS who
  takes the decision** and FROM the country asked about. A block without one is reported and takes every other country.
- **`allow`, the effects and the texts have the target as FROM**: `$FROMCOUNTRY$` and `$FROMCOUNTRY_ADJ$` name it in
  `_title` and `_desc`.
- **In the list** its rows stand together, in the order the countries are declared: those that may be taken where the decision
  would stand among those that may, the rest among the rest. One tick takes the decision out of the alert, or puts it
  back, for every target (section 12).
- **Taking it** posts the command with the target in its scope, and `potential`, the `limit` and `allow` are all asked again as it
  runs. Without a target, or against a country that is none, it is dropped.
- **The AI** is asked `ForeignMinister_EvaluateDecision` once for each target; `scope:GetTarget()` is its tag
  (`foreignminister.md`, section 3).
- **A history's `decision =` and a headless game's list cannot name a target**; each says so and takes nothing.
- The playthrough record keeps who took a decision and not against whom, so the Wiki writes "another country" where a title
  names the target.

**The limit is asked of a hundred countries each time the list is made and each day the AI looks**, so a cheap condition in
`potential` that keeps the decision from most countries is worth writing.

## 10. The event window

The window is **`EventWindow`** - or **`Event_Province_Window`** where the event's scope has a
province, whatever kind of event it is - from the interface files, where the file puts it. Several
open events have a window each, at the same place; the newest on top.

**A window comes up over everything, and a country screen opened afterwards goes over it** (read in
`reversing/findings/FINDINGS-guistatic.md`, section 6.5; `confirmed`, and as the user saw
the original do it: an event a decision fires stands in front of the diplomacy screen, and behind it
once the screen has been shut and opened again). The original draws its windows in the order each
was last raised. An event's window is made as a window of its own, last of all - over an open
country screen, the top bar, every panel and every other event's window. Nothing moves it
afterwards; what changes is what is raised over it: a country screen as it opens, or the Statistics,
and with either the offers' icons and the top bar; and the offers' icons and the top bar alone as a
screen is shut. Built so, in three places of the HUD (`CEventWindows`): a window comes up over the
top bar, goes under it once a screen has been shut, and under the screens once one has been opened.
A message's popup comes up the other way, under everything, and stands where a new event's window does
once it is pressed (`messages.md`, section 4). *Ours*: where a mod's declaration of the window says `top_bar = over`, a message's too,
**the top bar stands over it all the same** (`COfferStage`, as over an offer's popup, `agreements.md`, section 10): while one is up in front of the bar, the
bar, the alerts and the offers' icons are put over the place it stands in, and back once it has gone - so a theme that darkens the map
about an event (BlackICE's Cold War and Military) leaves the bar clear. Nothing else changes: no veil, what lies behind takes its presses as
before, a screen opened goes over the window as ever. The bar stays where it is under a card that covers the whole screen, the Statistics or a page.
**Such a card has an event come up over it as any screen has**, the Statistics and the strategic warfare too, and opened afterwards goes over the event.
*Ours*, an enhanced game's
interface: where a mod declares the window in the interface language
(`uilanguage.md`, section 11.8), its options are put in its place of the options' name, the option taken is marked `chosen`, the window told `answered`, and it goes by its own
`leave` as it is answered - and while it goes, some 0.4 seconds, no card of another event is made, and after it one a
frame, since making one held the frames the answered one was shut in. *Ours*: the
offers' icons, the menu and what else the session keeps on top stay over a new window, where the
original has it over the icons too until the next screen is opened or shut; and a window a screen
has been opened over is under the panels here from then on, where the original leaves it over
those made before it.

| element | what it shows |
| --- | --- |
| `Title` | the event's `title`, localised (section 11) |
| `Subtitle` | its `subtitle`, localised - **only where it has one**; otherwise the file's text stays |
| `Description` | its `desc`, localised, and - where the `immediate` block's description is longer than a character - a blank line and that description in white |
| `event_images` | the picture `gfx/pictures/events/` + `picture` + `.tga`; `GFX_event_no_image` (`GFX_prov_event_no_image`) where none is written or none loads |
| `event_option<i>` | a button for each option, in file order and **with no cap**, made from the type `EventOptionButton` (`EventPOptionButton`) and saying the option's `name`, localised |

*Ours*, where a mod's declaration has a key for it: **all the open events closed at once** (`uilanguage.md`, section 11.8; `CDeckCloser`). The original has no
such key and closes no event unanswered; its one rule for an event nobody answers is its time running out, option 0 after four months (section 7), which says
nothing of what the player wants now. So an event with one option is answered with it - what a press on it would do, and there is nothing else to press -, one with
no option by option 0, which does nothing, and **one with a choice stays open**. Each answer is the command a press posts (`CSelectEventOptionCommand`), so a replay and
a game between machines hold it as any other.

**Button i** of n stands at x = the offset's x and **y = the window's height - (n + 1 - i) x the
offset's y**, the offset being the position the file gives `event_option_offset`
(`event_province_option_offset`): the last option always sits two steps above the bottom and more
options grow upwards. **The buttons cannot be pressed for the first second** the window is up.
Pressing one answers with its option and closes the window. **There is no close button**: an event is
answered or it times out. Both windows' files say `moveable`, so **the window is dragged by the left
button held anywhere on it but on an option** (`interface.md`, section 7).

**An option's tooltip is what its effects say of themselves**, asked in the player's country, and
the `immediate` block's effects go under the description where they come to more than a character
(`scripttext.md`, sections 1 and 4).

## 11. An event's text

A key of the localisation, with **`$NAME$` variables** replaced from the event's scope - not
`[This.GetName]`, which nothing in the original's files uses. C is the scope's country, or the
controller of its province where it has none.

| variable | value | only when |
| --- | --- | --- |
| `THISCOUNTRY` | THIS's country's name | THIS has a country |
| `FROMCOUNTRY`, `FROMCOUNTRY_ADJ` | FROM's name, and its adjective | the scope has a FROM country |
| `COUNTRY`, `COUNTRYNAME` | C's name | C exists |
| `COUNTRY_ADJ` | C's adjective | C exists |
| `CAPITAL` | the name of C's capital | C exists |
| `MONARCHTITLE` | C's government's ruler's title - the localised `<government>_ruler`, a message's title (`agreements.md`), looked up a second time; `nogovernment_ruler` with none | C exists - built, read on the listing |
| `YEAR` | the year | always |
| `PROVINCENAME` | the province's name | a province |
| `REGIONNAME` | its first region's name, localised; empty for none | a province |
| `CONTINENTNAME` | its continent's name **as the map writes it, not localised** | a province |
| `OWNERNAME` | its owner's name | a province |
| `PRIDE_SUNK`, `PRIDE_SINKER` | the name of the last pride of the fleet sunk, and of the ship that sank it (section 8) | one has been |
| `LAND_LOSER_LOSSES`, `LAND_WINNER_LOSSES`, and the `AIR_` and `NAVAL_` pairs | the world's last-battle figures, whole numbers (`triggers.md`, section 5.2) | always |

*Ours*: a country's adjective is the localisation of its tag with `_ADJ`, for both. The original
reads them out of a table nobody has read the filling of, and passes `FROMCOUNTRY_ADJ`'s through the
localisation and `COUNTRY_ADJ`'s not - which matters only if the table holds keys.

## 12. The decision list

On the diplomacy screen (`country_diplomacy`), in **`decisions_listbox`**, made again **each time the
screen is opened**: the decisions offered (section 9), **those that may be taken first, in reverse
file order, then those that may not, in file order**. Each row is a `diplomatic_decision_entry`:

| element | shows | tooltip |
| --- | --- | --- |
| `name` | the decision's `<name>_title`, localised (section 11) | `<name>_desc`, localised |
| `select_button` | the file's `SELECT`; **disabled where the decision may not be taken** | its effects' description (`scripttext.md`, section 4) |
| `info_icon` | the file's icon | its `allow` block's description, asterisks and all (`scripttext.md`, section 3) |

**While the screen is up**, each row asks again `allow` and then `potential`, and disables its button
where either fails - **and never enables it again** until the screen is opened again; a row whose
`potential` fails stays listed until then. **An enhanced game's fix `fresh_screens`**: each hour of
the game, and two seconds after an order has run, the list is made again where the decisions offered are others, or one
may now be taken that might not or the other way round - so a row comes, goes, lights and moves as the list of a
newly opened screen would have it, and the list stays scrolled where it was. An order runs while the clock stands
too, so a decision taken or an event answered in a paused game brings the list up to date. **Every decision taken
begins the two seconds again** (asked for), so that no row moves under the pointer of a player taking several in a row:
until they are over the list stands as it is, its rows greying as ever, and an hour that turns meanwhile waits with it.
The two seconds are the machine's own time and the engine's own figure, no define (`DecisionsDelayMs`) (*checked* in the client on BlackICE's
start as Germany, paused: "BlackICE 1936 Start" taken and its difficulty chosen each bring the new decisions in, where
the build before left the old list). Pressing the button takes the decision (section 9) - the
button does not ask `allow` itself; the command does when it runs. The rest of the diplomacy screen is
`diplomacyscreen.md`.

**An enhanced game's tick for the alert** (asked for: "a checkbox to the left of the '?',
which toggles whether a decision is considered for the 'decisions available' alert"). BlackICE's countries have
decisions they may take at any time, so the alert was always up and said nothing. Each row has a tick, on by
default: **a decision unticked is passed over by alert 12** (`alerts.md`) - it neither lights the alert nor is
named by it - **and is offered and taken as before**. A click switches the row's decision; **with Ctrl held, every
decision the list shows** takes the state the clicked one is given - the list's rows, which are the decisions
offered, and no decision that is not offered now. What is unticked is **the country's**
(`CCountry.QuietDecisions`, by name): everyone who plays the country shares it, it is changed by an order alone
(`CQuietDecisionsCommand`, refused in a faithful game and for a name that is no decision) and so is the same on
every machine and in a replay, and an enhanced save keeps it (`savegame.md`, section 24). It is no part of the
simulation: nothing but the alert reads it.

**The tick is not in the row's own declaration.** The original reads `diplomatic_decision_entry` too and would
draw an element it knows nothing of as a dead box, so the tick is a window of its own, `openhoi_decision_alert`,
in the mod's `interface/openhoi` folder, which the original never opens, holding a button named `alert`
(`CDecisionAlertText`). Declared as a `checkboxType` it is ticked while the decision counts - BlackICE's is the
original's own `GFX_checkbox_square`, the leader panel's auto-assign box (asked for; at first
a built-in field); any other button shows an X in its text instead. The screen puts one into every row at the
place the window declares, measured from the row's corner; a mod that declares none has no tick and every decision
counts. Its tooltip is `OPENHOI_DECISION_ALERT_ON` or `_OFF`, with `_ALL` under the dashes. A tick shows what was
asked at once and follows the game from the next frame the game has it - a fellow player's change too.

*Checked*: `QuietDecisionsTests` and `AlertPassTests`; and in the client on BlackICE's working
copy, as Germany with `--screen=diplomacy` and `--click`: the ticks in every row left of the `?`, one unticked by
a click with its tooltip's two halves, and all fourteen rows shown unticked by a Ctrl+click on another. **Not
looked at**: the alert's icon going out on screen, and two machines playing one country.

**An enhanced game's decision list folded into groups** (a contribution on the project's issue 13:
with dozens of decisions offered in one narrow list, a list read by topic, a part of it folded away, and a whole
group ticked in or out of the alert at once; amended in its review). `CDecisionGrouping`,
`CDecisionGroup`, `CDecisionGroupText`, `CDecisionGroupEntry`; `CDecisionCategoryConfig`, `CDecisionCategoryReader`.

**A mod turns it on by declaring the header**, a window `openhoi_decision_group` in its `interface/openhoi`
folder - never in `country_diplomacy.gui`, which the original reads too. With none, and in a faithful game, the
list is the flat one above. The screen puts one header above each group, as a row of the list:

| element | kind | what it is |
| --- | --- | --- |
| `toggle` | button | folds and unfolds the group; with no `name` it carries the header's text itself. A header with no `toggle` is never folded |
| `name` | text | `[-] Title (2/5)`, `[+]` while folded - or the title alone where `count` is declared |
| `count` | text, optional | `(2/5)`, how many of the group's decisions may be taken of how many it has, apart from the title so that a long title is cut (`fixedsize = yes`) and the count is not; `(3)` for the quietened group |
| `alert` | button, optional | the whole group's tick; hidden where the mod declares no `openhoi_decision_alert` |
| `toggle_available`, `name_available`, `count_available` | optional | shown in place of the three above while the group holds a decision that may be taken and that the alert counts (`CDecisionGroup.HasActiveAvailable`) - how a folded group says that it is worth opening |
| `available_icon` | icon or button, optional | shown only then; a button folds as `toggle` does |

    guiTypes = {
        windowType = {
            name = "openhoi_decision_group"
            backGround = ""
            position = { x = 0 y = 0 }
            size = { x = 300 y = 20 }
            moveable = 0
            dontRender = ""
            horizontalBorder = ""
            verticalBorder = ""
            fullScreen = no

            guiButtonType = { name = "toggle" position = { x = 0 y = -8 } built_in = { style = field size = { x = 300 y = 18 } } buttonText = "" buttonFont = "Arial12_bold_black" }
            instantTextBoxType = { name = "name" position = { x = 4 y = -5 } font = "Arial12_black" borderSize = { x = 0 y = 0 } maxWidth = 240 maxHeight = 20 text = "" orientation = "UPPER_LEFT" format = left fixedsize = yes }
            instantTextBoxType = { name = "count" position = { x = 248 y = -5 } font = "Arial12_black" borderSize = { x = 0 y = 0 } maxWidth = 48 maxHeight = 20 text = "" orientation = "UPPER_LEFT" format = right fixedsize = yes }
            guiButtonType = { name = "alert" position = { x = 305 y = -8 } built_in = { style = field size = { x = 18 y = 18 } } buttonText = "" buttonFont = "Arial12_bold_black" }
        }
    }

**A header is made as high as a decision's row**, `diplomatic_decision_entry`'s declared height, whatever height
its own declaration gives it: a list's rows all stand the first row's height apart (`interface.md`, section 2), and
a header is often the first.

**A decision names its group in its own block**, `openhoi_category = <id>` - one value, read in an enhanced game
alone. The original steps over a `key = value` it does not know in a decision; it does not step over a block, so a
block is reported here and gives no group. A faithful game reports the key as any it does not know. A decision that
names none falls in the mod's `fallback_category`, and where the mod gives none in the group of its file's name
without the extension. So a mod that declares the header and nothing else has its list folded by file.

**The mod's `interface/openhoi/decision_categories.txt` orders the groups** - optional, read in an enhanced game
alone, as every such file a byte a character, so an id is the same word here and in the decisions' files however
both were saved:

    group_quiet_at_bottom = no
    fallback_category = misc
    category = { id = economy }
    category = { id = war collapsed = yes }

The declared groups come first, in the file's order, then the rest by id; a group with no decision offered is left
out; within a group the list's own order stands (above: those that may be taken first). `collapsed = yes`
starts a group folded. An id is matched without regard to case; a category declared twice is one, at the place of
the first; anything else in the file is reported and ignored. With `group_quiet_at_bottom = yes` the decisions the
player has unticked leave their groups for one group at the bottom, folded at first. **The file is interface and
no part of a game**: it is held with the interface's types (`CGuiTypes.DecisionCategories`), as the built-in
styles' file is, and neither checksum counts it - two machines may have other groups for the same game. The key
in a decision's block is in `decisions/`, which the checksums do count, as any change to a decision.

**Folding** is the machine's own and is kept nowhere: not in the save, not sent, forgotten with the session and
when the country played is another. The list stays scrolled where it was. A fold makes the list of the decisions it was last made of - it asks nothing.

**A group's tick** shows an X where every decision of the group counts for the alert, a dash where some do and
nothing where none does. A click unticks the whole group, or ticks it where none counted; with Ctrl, every decision
offered, those of folded groups too - in a grouped list a row's tick with Ctrl does the same. It is the row
tick's own order, one `CQuietDecisionsCommand` naming the decisions offered now: a decision that comes into the
group later counts. So nothing new is in a game, a save or a recording.

**What was asked shows at once, and stands until the game has it.** It is given up for what the game has once an
order has run since - the queue is drained whole, so the order asked was among them. In a game that follows a
host's the order comes back among everybody's and nothing says which was it: there it is given up once orders have
run since **and two seconds are over**, so that a fellow player's order for the same decision, run after this one
in one batch, does not leave the tick standing against the game for good. While nothing comes from the host the
asked state stands.

**When the list is made again.** With the fix `fresh_screens` a grouped list, as a flat one, asks what is offered
each hour and two seconds after an order has run (above), so a decision taken while the clock stands leaves its group
and the counts follow. **Without the fix the list is the one the screen opened with**, as the original's: a row only ever
greys, and a group's count and its light are those of the list as it was made, a greyed row beside them or not.

**The words are the mod's.** A group's title is `OPENHOI_DECISION_CAT_<ID>`, the id in capitals and then as
written; with neither, the id itself with its underscores and dashes as spaces. The quietened group's is
`OPENHOI_DECISION_GROUP_QUIET`, and with no text the key shows, as any missing text. The group tick's tooltip is
`OPENHOI_DECISION_GROUP_ALERT_ON`, `_MIXED` or `_OFF`, `$COUNT$` in it the group's number of decisions, with
`OPENHOI_DECISION_GROUP_ALERT_HINT` under the dashes - none where the first is missing; the fold button's is the
title and count, with `OPENHOI_DECISION_GROUP_TOGGLE_HINT` under the dashes. The engine's own are the marks alone:
`[+]`, `[-]`, the counts in brackets, and the tick's X and dash.

*Checked*: `DecisionCategoryReaderTests` and `DecisionGroupingTests`; and in the client on BlackICE
with a scratch mod over it that declared the header - nothing of it is in BlackICE yet - as Germany with
`--screen=diplomacy` and `--click`. With no header the flat list as before, all its rows unticked by a Ctrl+click.
With it: the list folded by file; a group folded, and one folded twelve lines down with the list staying where it
was; a group unticked, one of its rows ticked again and the header's dash; everything unticked by a Ctrl+click on a
header; the highlighted header and icon of the one group with a decision to take. With a categories file and two
tagged decision files: the declared order, a group folded from the start, ids matched without case, the
localised titles, a row unticked gone to the bottom group, that group's key shown where it has no text, and
`fallback_category` gathering every untagged decision. The one decision that may be taken, taken with the clock
stopped: with `fresh_screens` the list made again at once and its counts with it; without it (a scratch
`without = { fresh_screens }`) the row greyed, the count standing, and a fold after it bringing nothing in or out.
**Not looked at**: two machines playing one country - the two seconds are reasoned, not seen - and a header whose
`toggle` carries the text.

## 13. The decisions a history has taken

`confirmed` (`reversing/findings/FINDINGS-startshares.md`, section 4, which gathers the record's reading of the original's
set-up of a country for a new game). A country's history may say `decision = <name>`, and
`remove_decision = <name>` takes it off again (*ours*: the first of that name, should one be there twice); the dated blocks up to the start count, in their order. **As a new game sets each country up, once its
order of battle is read, each decision on that list has its effect run** in the country's scope - FROM none, province
none, a state of chance of nought, **one scope for all the country's decisions**, so each draws on where the one before
left it. The name is looked for **among the political decisions first, then the diplomatic** - the reverse of taking one
(section 9). Neither `potential` nor `allow` is asked, nothing is told and nothing is filed in the history. A name no
decision has is reported (`<TAG> has unknown decision '<name>'`) and skipped. Never on a load.

(measured) The United States' history takes `new_deal` on 1 January 1936, the only decision of the base game's
histories dated by the start: the start save holds its flag `nd` and the modifier `us_new_deal`, and the United States'
manpower, 254.936, is the most that modifier's 40% less gives. Built (`CDecisions.TakeHistoryAtNewGame`): a
new game's manpower is the save's for 78 of 78 countries (`OpenHOI3.SaveCheck firstdays`). *Exe-hardcoded*: when, and
the order of the two tables; *mod-able*: the lines and the decisions.

## 14. An event ordered for a later day

*Ours*, an enhanced game's: `country_event = { id = N days = D }`, and `province_event` written so (`effects.md`, section
10.1; `CDelayedEvents`). The effect puts the event on the game's list with the hour it is due - D x 24 hours on - and
the scope it would have fired in: the country, the province, FROM, and its state of chance.

At the start of the hour's pass of events every one that is due comes off the list and fires, in the order they were
ordered. **Its own `trigger` is asked then, on the day it is due**, and not when it is ordered; one that does not hold is
gone and is not asked again. Days of nought or fewer fire it at once, as `country_event = N` does.

The list is in the save (`savegame.md`, section 34) and in the state's hash. An event that a mod's new version no longer
has is reported as the save is read, and dropped.

## Not established

- What the original draws when an event's picture does not load.
- The order several event windows are drawn in.
- How often the original's diplomacy screen asks its rows again.

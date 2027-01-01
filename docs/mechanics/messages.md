# Messages

What the player is told when something happens: a popup, a line in the log, text on the map, or
nothing, by the message's type. Built first for the messages an answered event and a taken decision
raise; every other part of the game that raises one raises it through the same machinery when it is
built.

Sources: `reversing/findings/FINDINGS-messageshow.md` (a type's settings, the post, the popup, the log,
the variables), `reversing/findings/FINDINGS-messages.md` (the registry and how a
message is raised) and `reversing/findings/FINDINGS-eventfire.md`, sections 1.4 and 2 (the messages
of an event answered and a decision taken). Nothing here was set beside a running game.

## 1. A type

`interface/messagetypes.txt` declares the types by name, each with seven keys:

| key | default | when a message of the type is posted |
| --- | --- | --- |
| `log` | **yes** | a line in the log (section 5) |
| `popup` | no | a popup (section 4) |
| `pausepopup` | no | a popup **too** - without `popup` - and in a game of one player the clock stops |
| `onmap` | no | `<TYPE>_MAP` as text on the map (section 6), built |
| `option` | no | the popup's buttons: one, or two with a "Goto" |
| `idle` | no | **nothing**: read, and read by nothing |
| `categories` | `cat_other` | the log's six filters: `cat_combat`, `cat_diplomacy`, `cat_units`, `cat_province`, `cat_events`, `cat_other` - matched exactly, anything else being `cat_other` |

**A type declared twice is the second, whole.** **A type nobody declared is not an error**: it is the
`NULL_MESSAGE` type, which logs a line and nothing else - its key `NULL_MESSAGE_LOG`, which no table
has, so the line is that key. *Stricter*: a type no file declares is reported, as is a key a type does
not take.

A type's text is in the localisation by its name: `_HEADER` and `_1` to `_6` for the popup, `_LOG`,
`_MAP`, and `_BTN1` to `_BTN3` for the buttons. **A text that is exactly `*` is empty**, everywhere.

## 2. Who is told

**A message is raised only for the player**: every place that raises one asks first whether it is
about the player's country, and raises nothing otherwise - with one exception that matters here, the
events'. Posting it does not ask again.

**An event answered** - whoever answered it, when its option runs and **before its effects** - raises
one message:

| | type |
| --- | --- |
| the event's scope's own country is the player's | `EVENTHAPPENUS` |
| otherwise, an event of at most one option | `MAJOREVENTHAPPENOTHER` where `major`, else `EVENTHAPPENOTHER` |
| otherwise | `MAJOREVENTHAPPENOTHEROPTION` where `major`, else `EVENTHAPPENOTHEROPTION` |

A province's event has no country of its own in its scope, so **its owner is told `...OTHER`**, never
`US`. **A decision taken**, before its effects:

| | type |
| --- | --- |
| the scope's country is the player's | `DECISIONUS`, or `PROVDECISIONUS` with a province |
| otherwise, with a province | `PROVDECISIONOTHER` |
| otherwise | `MAJORDECISIONOTHER` where `major`, else `DECISIONOTHER` |

Their Finest Hour declares neither `PROV...` type, so those are logged as `NULL_MESSAGE_LOG`. **That is
all `major` does.** As Their Finest Hour ships them: `EVENTHAPPENUS` is logged; the two `EVENTHAPPENOTHER`
nothing; the two `MAJOREVENT...` logged and popped up; `DECISIONUS` popped up; `DECISIONOTHER` nothing;
`MAJORDECISIONOTHER` logged and popped up.

## 3. The variables

A message carries named values, and **each value is itself looked up as a key** - so a value that is
some key's name shows that key's text, and any other shows as itself. An event's and a decision's
message has, in order:

1. for each post of the **player's** government, the post's key - `$foreign_minister$` - as
   MINISTER_MESSAGE_ENTRY ("$TITLE$ $NAME$"), the post's title and its minister's name - which is how a
   header reads "Foreign Minister Ribbentrop reports on";
2. `COUNTRY` - the scope's country's name, or for a province's scope its owner's, or the province's;
3. an event's `EVENT`, `EVENTDESC` and `OPTION` - its title, description and the option chosen, each
   through the event's own text (`events.md`, section 11); a decision's `EVENT` and `DESC` - its
   `_title` and `_desc` - and `PROVINCENAME` where its scope has a province.

## 4. The popup

`DefaultPopup` from `interface/eu3dialog.gui`, one for each message, **none queued** - each stands on its
own, at the window's place and then **10 to the right and 10 down for each before it, and 40 down**, the
count going back to nought after ten, so they cascade over eleven places. A place whose window would
cross the screen's right or bottom edge is moved to the screen's size less 10 (`CPopupPlacement.Place`).

**Ours, built**: in an enhanced game the player may have the popups come up at the screen's left or in its middle -
the game options' *Message popups*, `popup_window` in `openhoi_settings.txt` (`gameoptions.md`, section 5). The
window's place across the screen is set so first, nought or half of what the screen is wider than the window
(`CPopupPlacement.WindowX`), and the cascade counts from there; the height is the file's. Default is the above.

**What looks wrong and is built so: a popup comes up under every window there is** (read in
`reversing/findings/FINDINGS-guistatic.md`, section 6.5; `confirmed`). The original sends a popup's window
behind all the others as it builds it - so a new popup stands **under the older popups**, the cascade
running down and right underneath; **under an event's window**; under the panels and the bottom bar where
it is dragged onto them; and, where a country screen is up, under the screen and the picture behind it,
unseen until the screen is shut - a `pausepopup` among them, which stops the clock all the same. Built so:
the popups are the lowest thing in the HUD, each new one the lowest of them (`CMessagePopups.Open`). The four types left from EU3 that are raised instead are in no file of the
game's. At first a popup stood over the panels and the older popups, by our choice.

**A press on a popup brings it in front of every window** [exe] (`reversing/findings/FINDINGS-guistatic.md`, section 6.5;
`confirmed`, and seen by the user in the original: two laws changed leave two popups, and each comes in front as it is
clicked). It is the left button going **down on the popup's background**, a drag's among them, and not on one of its buttons;
and the popup is then over the other popups, the panels, an event's window, an open country screen and the top bar, until
something is made or raised after it. It is so of every window declared with `eu3dialogtype` that names a background,
whatever its file says, and of no other window (`interface.md`, section 3). Built so for all of them alike
(`CRaisedDialogs`), a country screen opened later going over the popup as over an event's window (`events.md`, section 10). Enter and Escape are the front popup's.
*Ours*, where a mod declares the popup: of a report under an event's window or an offer's popup neither key presses anything, wherever on the
screen the two stand (`CUiSurface.UnderAnotherDeck`); an event has no use for them, so they do there what they do with the event alone.

**What looks wrong and is built so: the soft shadow around a popup takes the press too.** A cornered tile is see-through to
the mouse nowhere, whatever its picture's alpha. The popups stand 10 apart and the shadow is some 13 wide, so the one
underneath is reached only on the 10 pixels at its right and its bottom that the upper one's rectangle leaves free - its own
shadow, mostly - or once the two have been dragged apart.

**What looks wrong and is built so: a popup taller than the screen cannot be seen, and still takes the keys.**
The window crosses the bottom edge, so its corner is put ten above the bottom and all of it but that strip is off
the screen - while its buttons hear their shortcuts as any popup's do. With a mod whose technologies do hundreds
of things this is an everyday matter: of the 246 technologies BlackICE's Germany may research a level of at the
start, 36 write more than twenty lines of effect and one 868 - of which a text box keeps 56, dropping what is past
its 55th line (`interface.md`, section 6), and 56 lines with the header and the buttons are taller than a screen
1080 high - and each such popup stands unseen until Enter closes it. Until then **Escape, which is its Goto, turns the technology screen on** where the player meant the menu -
reported as "sometimes when pressing escape, it opens the tech screen instead of the menu", "solved
by pressing enter a few times". The placing is the original's as read; that the original tests the window as its
text has made it, and so loses the same popups, is *inferred* from that reading and was not watched in the original.

*An enhanced game's* (the fix `popups_on_screen`): the popup is kept on the screen. A coordinate whose
window would cross the right or the bottom edge is moved back by what it crosses, and never past the left or the
top; and a popup may be no taller than the screen less 10 above and below, so a line of its text with more lines
than there is room for between its top and the 120 kept for the buttons is cut to those that fit, **the last of
them saying how many are left out** - the mod's text `OPENHOI_POPUP_MORE_LINES` with its `$COUNT$`, in
`localisation/openhoi/`, and three dots where the mod has none (`CPopupPlacement.LinesThatFit`, `Cut`). The count
is of the lines the whole text would come to in the box, those past its 55th among them (`CGuiTextBox.LinesInAll`). The Goto
and Escape are as they were: on a popup that can be seen. Display only. Seen in the client on BlackICE with a
technology of 868 lines: without the fix no popup on the screen, with it the popup from the top of the screen
down, its two buttons under the cut text.

- **Header**: `_HEADER` with its variables, its **first** `§W` turned to `§b`.
- **Line1 to Line6**: `_1` to `_6`, **every** `§W` turned to `§b`. **An empty line is left out**, and the
  rest stand one under the other from under Header - Line2 15 lower than where it would be, the others
  where they would - each the height of its text.
- **The background** is made as high as the last line's bottom and **120** more, and the buttons stand
  **70 above the bottom**.
- **Buttons**: with `option = no`, `CenterOK` alone, saying `_BTN1`, closing; with `option = yes`,
  `AgreeButton` saying `_BTN2` and closing, and `DeclineButton` saying `_BTN3`, the "Goto", **which
  closes only where what it goes to answers false** - an event's and a decision's go to nothing, and
  close. **Escape is the Goto** of a popup with two buttons.
- **The flags**: `LeftShield` shows the message's first country's flag and `RightShield` its second's;
  with one of them, both show it, and with neither the file's stays.
- A popup's window may be dragged (`interface.md`, section 7).

### 4.1 The Goto

*From `reversing/findings/FINDINGS-messagegoto.md`.* What the Goto does is handed over by the place that raises the message, so it goes with the type (`CMessageGotos`) and no file can change it; the file says only whether the button is there. **A left click on a row of the log does the same**, and takes no notice of the answer.

| what it does | the popup afterwards | types |
| --- | --- | --- |
| centres the map on the message's province, else the acting capital of its first country, else of its second | stays | 119 types: every diplomatic, trade, aid and faction message, the battles over, `ANNEX`, `DISBAND`, `PROVINCELOST`, `REVOLT`, `PARTISANS`, the undergrounds' |
| shows the province's battle and centres on it, an air battle for the two `AIR` types | stays; closes with no battle | the six `ATTACK` types, `SHATTERED` |
| shows the province's bombing and centres on it | stays; closes with none | `BOMBTHEM`, `BOMBUS` |
| centres on the first country's acting capital | stays | `INDEPENDANCE`, `GIESWAPOTHER` |
| centres as the first row | stays; closes with nowhere to go | `INVADEDUS`, `PARATROOPEDUS` |
| closes the orders window and clears the selection, and then by type | stays | the 21 of `CMessageGotos.Screens` |
| clears the selection, selects the message's unit - by its number, whoever holds it now - and centres on it | closes, whatever it found | the three `UNITARRIVED` (`movement.md`, section 6, step 10), `EXPRETURNED`, `EXPRETURNEDWE` (`expeditions.md`, section 3) |
| nothing | closes | events, decisions, laws and ministers, triggered modifiers and the like |

The fourth-from-last row's "then by type": `DIPLOEXPIRE` selects the capital of the agreement's other side and opens the diplomacy screen on it; `TECH_ONCE` and `TECH_REPEAT` turn the technology screen on or off - **with it already up a Goto shuts it**, the original's; `BUILDING_DONE` centres as the first row; the others do nothing more.

Which province a message is about is `CPactMessage.Province`, set where it names one. `INVADEDUS` takes the first landing unit's province: *inferred*, the raise was not read for it.

**A message carries a unit by its number** (`CMessage.Unit`, `CPactMessage.Unit`), as the original's carries a persistent id, which its unit Goto looks up in the whole game: an expeditionary force returned is the lender's by then, and the host's player told `EXPRETURNEDWE` has it selected all the same (`reversing/findings/FINDINGS-expedition.md`, the addition of 2026-11-14). `PATROLTRACK` carries its patrol too, and its Goto is the province's (`navalmissions.md`, section 3.1). The three `UNITARRIVED` are raised, and `EXPRETURNED` and `EXPRETURNEDWE` carry their unit. `TECH_ONCE` and `TECH_REPEAT` are raised as a level of the day's research is finished (`research.md`, section 11; `CResearchMessages`). `LEADERDIED`, `SHIPSUNK`, `MINISTER_DEATH`, `REINFORCE` and `RETURN_EXILE_US` are declared and raised by no code in the original either.

### 4.2 The settings of a type

A right click on a popup's background, its OK, Agree or Goto button, or on a row of the log, opens `MessageSettingWindow`
(`messagesettings.gui`) for that message's type: `title_text` is the type's `_SETUP` text, and four boxes are ticked from
the type - `log_button`, `popup_button`, `onmap_button`, `pause_button` (`pausepopup`). There is no box for `idle` [exe].
It stands at the mouse's x and 150 above its y, moved back only by what it passes the screen's right and bottom by [exe].
**OK writes the four into the type and the player's `messagetypes_custom.txt` at once**; Cancel closes. Each right click
opens another window. A change is to the type, so it holds for every later message of it.

*Ours*, an enhanced game's interface: a popup with a mod's motion is closed once its way out has played
(`CMessagePopup.Close`; `frontendlook.md`, section 8). One a mod declares in the interface language (`uilanguage.md`, section 11.8) goes by its own `leave`, stands where its declaration and its deck say and
not on the cascade, and is never cut: what is long in it scrolls. **Its lines from the second on are run together as the sentences they are**
(`CMessageText.Told`), the files breaking one over up to five lines for the original's narrow box: a line that breaks itself, a list, keeps its own,
and a whole sentence after one with no stop at its end begins a new one. An election's has the parties beside the pie where the mod declares
`openhoi_election_parties` and its row `openhoi_election_party`: each with votes, the strongest first, by its colour, its name and the fact `party_share`; a party without votes
has no slice of the pie either, where the original gives it one of a hundredth. A battle's names the units whole where the original cuts them to
twenty letters (`ATTDETAIL`, `DEFDETAIL` with `CMessages.Whole` after them), and its sentence that goes on with the two sides ends with a colon.

*Ours*, where a mod's declaration has a key for it: every popup of the deck closed at once, after a question (`uilanguage.md`, section 11.8). A popup closed so is closed as by its OK.

## 5. The log

**The message log** is `messagelog_window` in the `menubar` window of `interface/menubar.gui`: a list
box, `messagelog`, a close button and the button that opens it again, and six category checkboxes.

- **A line** is the message's **date** - " 13:00, 1 January, 1936", a space first - a space, and `_LOG`
  with its variables. It is wrapped to the `logtext` row's button less 10, and **each piece is a row of
  its own**; rows go at the end, the newest at the bottom.
- **200 messages are kept**, the oldest dropped; **the list is cut to 100 rows by one row for each
  message added**, so messages of several rows let it grow past 100.
- **A ticked category box hides its category**: its messages are kept and given no rows. Ticking or
  clearing one makes the list again from the oldest message kept, **stopping after 101** - so with more
  than that shown, the newest are left out until the next is added. Which boxes are ticked as a game is
  entered is the player's settings' (section 5.1).
- **The log is open as a game is entered**, whatever it was when the last was left [exe]: the original
  keeps that nowhere, and so it is here (the user's choice, with section 5.1's).
- A left click on a row of an event's or a decision's message does nothing.
- *Ours*: the list's rows are made once a frame, however many messages the frame brought. Each
  message made every row again before, and fifty units detached together stalled the game on fifty lists of a
  hundred rows - **measured**: 46 detached in BlackICE, 0.9 s in the making of rows with the log nearly empty. What
  the list ends as is the same. A row that is still there is kept and only moved (`docs/performance.md`, section 41).
- *Ours*: where a mod declares the row (`logtext`, `uilanguage.md`), it breaks its words itself, in its own typeface: a message is then one
  row, without the space before its date.

### 5.1 The filters and the player's settings

*From `reversing/findings/FINDINGS-settingswindow.md`, section C.8.* `CMessageLogFilter` in `Interface/Messages`,
`CMessageLogView`.

**The six numbers of `categories` in the player's `settings.txt` are the log's filters as a game is entered**
[settings; their meaning exe], one for each category in the order combat, diplomacy, units, provinces, events, others:

| number | the category | its box |
| --- | --- | --- |
| 1 | shown | clear |
| 0 | hidden | ticked |
| any other | hidden | clear |

- The original reads the file's numbers over six noughts of its own: **the first six are taken**, a seventh is
  dropped, and **one the file does not reach is 0**.
- A box ticked turns a 1 to 0 and a box cleared a 0 to 1; nothing else changes a number. The log shows a category
  only where its number is exactly 1.

**What looks wrong and is built so**: a number that is neither 0 nor 1 - only a file written by hand has one - hides
its category with the box clear, and no click brings it back: ticked, the box wants a 1 to change, and cleared a 0.

**Ours, two departures by the user's choice:**

- **The boxes are kept** (`docs/compatibility.md`, entry 55). The original never writes them back: its file keeps
  the numbers it was read with, so a filter changed in play is gone as the game is left. Here a box that changes a
  number puts the six into the player's settings, which are written as the game is left - as the outliner's switches
  are, in the original too. In every game.
- **Six noughts are every category shown, and so is a file with no `categories`** (entry 56). The original's
  constructor has six noughts - every category hidden - which no player of it meets, the `settings.txt` shipped
  beside its executable saying six ones. The first release here wrote those six noughts into every settings file it
  made, the key then being read by nothing.

A game saved and loaded is not touched by any of it: the filters are the player's, not the game's.

## 6. On the map

[exe; `reversing/findings/FINDINGS-messageshow.md`, sections 5 and 5.1.] Built (`CAnimatedMapTextTypes`
in `Content/Map`, `CMapTextRise` and `CMapTextLayout` in `Interface/Map`, `CMapTexts` in `src/Map`), looked at once
with a text made by hand; not set beside the original. ~~No type of Their Finest Hour says `onmap = yes`~~ **56 types of Their Finest Hour's
`tfh/interface/messagetypes.txt` say `onmap = yes`**, and 57 of BlackICE's - `UNITDEPLOYED`, `DETACHEDUNIT`,
`ATTACHEDUNIT`, `SHATTERED`, `BUILDING_DONE`, the declarations of war and the rest (counted 2026-11-21; the sentence
struck through was written off the wrong file). The player's "Show on map" in a type's settings changes it type by type.

- **The text** is `<TYPE>_MAP` with the message's variables, over the middle of the message's province's bounding
  box - with no province, the first country's acting capital, else the second's. An empty text is still made.
- **Its type** is the `animatedmaptext` named `MessageMapText` of the interface's `.gfx` files, of which only
  `speed` (0.005 in `core.gfx`; 0.01 unsaid) and its `textblock`'s `color` (yellow) do anything [mod]; the block's
  `font`, `size`, `position` and `format` are read by the original and used by nothing. **The font is the
  bitmapfont named `AnimatedMapText`**, whatever the block says [exe the name; mod its `fontname`], drawn in the
  block's colour and not the font's own.
- **Its life is counted in frames** [exe]: each frame its time grows by the game's speed, nought to four, and one -
  the clock running or paused - its height is `speed x 2 x time`, and it is gone the frame its height passes 2:
  drawn 200 frames at the slowest speed, 100, 66, 50, and 40 at the fastest. **An enhanced game's fix
  `map_text_by_time`**: each frame counts for its own length, a sixtieth of a second being one - so a
  text lives 3.3 seconds at the slowest speed down to 0.67 at the fastest on every machine, as the original's does at
  sixty frames a second. It still ages while paused, and still faster the faster the game runs. Built on the user's
  word, over his earlier one that kept the timed texts by the frame.
- **Drawn** [exe]: 3 world units up for each unit of height, so six in all; whole for three quarters of the rise,
  then fading evenly to nothing while it grows from its size to twice it; a font pixel is 0.05 world units, half a
  map pixel to the world unit, so it is sized in the world and grows with the zoom; it faces the screen and nothing
  hides it. Seen only with the camera under 500, and it ages unseen above that. **Up is towards the camera**, which
  looks straight down on a map of counters (`reversing/findings/FINDINGS-camera.md`; `mapunits.md`, section 7), so the
  original's text drifts a little out from the screen's middle and grows as it rises - about 2% of its distance at
  the starting height - rather than climbing the screen. **Here it stands where it was put**, the map being drawn flat
  (`docs/compatibility.md`, entry 38); at first it climbed straight up the screen.
- **A colour escape in the text colours what follows** [exe, the font's draw]: the type's colour at first and after
  `§!`, a letter the font's `color_override` or the shared `colorcodes` has its colour, any other letter swallowed with
  the colour left as it was (`interface.md`, section 6); measured without the escapes. No `_MAP` text of Their Finest
  Hour's has one. At first they were taken out.
- **Laid out** [exe] by the font's draw in the world: cut to 99 characters; measured as lines broken at 320 font
  pixels - at each space, where the line with that word and its space is strictly wider - and then **drawn in one
  row**, starting half the widest line left of its point, a line's top 15 font pixels above it.
- **Several texts over one province overlap**; the original's queue that would space them is fed by nothing.
- Nothing else writes such a text: the other types `core.gfx` declares - `ProvinceTaxText`, `CombatLoss` - are named
  by nothing in the original.

**What looks wrong and is built so** (`docs/enhanced.md`): the life in frames, shorter on a faster machine and at a
higher game speed, running while paused; a long text measured as several lines and drawn as one, off to the right;
the text growing as it fades.

*Ours*: with no `MessageMapText` declared nothing is written, where the original does not test for it.

## Ours

- ~~**A type's own settings window is not built**, the one a right click on a popup or a log row opens.~~
  Built (section 4.2; `CMessageSettingWindow`). The in-game menu's panel and the player's file
  `messagetypes_custom.txt` are read at every start over `messagetypes.txt` and written by the
  panel's Close (`ingamemenu.md`, sections 4 and 5).
- ~~**No text on the map** (`onmap`)~~ - built, section 6.
- ~~A right click on a popup or a row - the original's way to its type's settings - does nothing.~~ It opens the
  type's settings window (section 4.2).

## Not established

- How long a message's text stays on the map.
- ~~What colour `§b` is in the original's table for the popup's fonts; here it is black, as everywhere
  (`CTextColours`, `docs/compatibility.md`, entry 5).~~ The font's own `color_override`, else the shared
  `colorcodes` table, as everywhere (`interface.md`, section 6): black in both games.
- ~~Which popup draws on top of which.~~ The older over the newer, as read (section 4).
- Whether the first post of the government is a placeholder, which the variables begin after.

## 9. A battle's message and its popup, and an election's

*From `reversing/findings/FINDINGS-smallbatch.md`, sections 2 and 5, and `FINDINGS-messageshow.md`, section 3.* `CMessages.CombatBegan`, `CMessagePopup`.

As a battle first runs, a player on either side is told: `ATTACKTHEM` or `ATTACKUS` with `NAVAL` or `AIR` before it by the kind, or for a bombing `BOMBTHEM` or `BOMBUS`. A convoy raid's battle says nothing, and a battle with nobody left on a side nothing either - but a bombing of a province with no unit in it is told, and has no second country, so both flags are the first's; a raid has three messages of its own, `CONVOY_TOO_STRONG`, `CONVOY_ATTACK_ON_US` and `WE_ATTACK_CONVOY` (`navalmissions.md`, section 8.2; `CMessages.ConvoyRaid`). Whether it pops up, goes on the map or the log is the type's in `messagetypes.txt`, where only `ATTACKUS` pops up by default.

The six battle types use `CombatStartPopup`. Under the six lines the divider and the two lists of names stand at the same height, a side's first six units, each to twenty letters and then `AND_MORE`; the two totals stand under them by the height of the right-hand names; and everything below goes under the totals by the right-hand total's height. **Goto** shows the province's battle - for an air type its air battle - and the popup stays; with no such battle it closes.

**A bombing's `DEFUNIT` is the defenders' summary with what the mission bombs straight after it** - the same words a bombing's row adds (`combatview.md`, section 12) - and any other battle's the summary alone. `confirmed` (`reversing/findings/FINDINGS-smallbatch.md`, section 5; the append read on the listing). Built; before that a bombing's was the summary alone. ~~A click on a battle's line in the log does not go to it.~~ It goes where the message's Goto goes (section 4.1).

`ElectionResultPopup` carries `_HEADER` and `_1` with no colour changed; a pie of every party but the null one at no less than one percent, so that a party with nothing shows one and the slices can come to more than a hundred, its tooltip the party and its percent; and the new cabinet in two lists split as the politics screen's. OK stands 53 above the picture's foot.

### 9.1 A battle decided

*From `reversing/findings/FINDINGS-battleover.md`.* `CBattleOverMessages.BattleOver`, raised by
`CGameState.CombatConcluded`. Everything here is the executable's [exe] but the texts, which are the localisation's
[mod: `unit_messages.csv`], and whether a type pops up, is logged or stands on the map [mod: `messagetypes.txt`].

As a battle on land, at sea or in the air is decided - once, after the relation a land battle changes and **before the
battle's on_actions** - the player is told `LANDBATTLEOVER`, `NAVALBATTLEOVER` or `AIRBATTLEOVER`: one message, only
where he is among the countries of one side and both sides have a country. A sea battle with an empty side says
nothing and still runs its on_actions (`events.md`, section 8).

Whose side he is on is asked of the attackers first; whether he *lost* is the attackers' result turned round where he
is among the defenders. After the standing values (section 3):

| | land | air | sea |
| --- | --- | --- | --- |
| `OUREXHAUSTION`, `ENEMYEXHAUSTION` | the constant `WE: §Y0.00`, both | - | - |
| `WINORLOSE` | the text of `YOU_WON` or `YOU_LOST` | same | same |
| `MESSENGER` | `MESSAGE_HEAD_MARS` | same | same |
| `NAME` | the text of `BATTLE_OF`, a space, the province's name | same | same |
| `USLOSS`, `THEIRLOST` | each side's losses, cut to a whole number | same | - |
| `USNUM`, `THEIRNUM` | each side's size: every type's tally cut to a whole number, added | same | - |
| `OTHER` | the other side's units' countries by name | same | same |
| `RESULT` | `RESULT_WON` or `RESULT_LOSS` | same | same |
| `OTHERRESULT` | the other of the two | same | `COMBAT_FLEE` where we won, `COMBAT_TRIUMPH` where we lost |
| `SHIPS` | - | - | our side's sunk ships and two line feeds |
| `THEIRSHIP` | - | - | the other side's sunk ships |
| `WINNER` | - | - | `COMBAT_WINNERTYPE_OUR` or `_THEIR` |

A side's sunk ships are the text of `NONE`, or for each ship a line feed, `@` and its owner's tag, a space, `£` and
its type's key, a space and its name - a flag, a counter and a name a line (`tooltips.md`). A side's size on land is
its men, a hundred to a point of strength of every brigade as it joined; in the air a whole one a wing.

The message is the battle's province's; its countries on land and in the air are the player and the defenders' first
country, whichever side he is on, and at sea the attacking side's - the player where he attacks, else the attackers'
first - and the defending side's the same way. Its Goto goes to the province (section 4.1).

*Kept as the original's and listed in `docs/enhanced.md`:* the two exhaustion values say the same constant whatever
happened.

*Ours:* the countries of a side are those still standing on it (`CCombatSide.Standing`), as the message of a battle's
start and the last battle's losses take them.

### 9.2 A bombing ended

*From `reversing/findings/FINDINGS-bombend.md`.* `CBattleOverMessages.BombingEnded` and `Damage`,
raised by `CGameState.BombingEnded` as a bombing is taken off the list, its units still on it. All [exe] but the
texts and the type's settings, as above.

Nothing is said of a convoy raid, of a bombing whose bombers have no country or no unit left, or whose first unit has
no order. The player among the bombers' countries is told `BOMBENDTHEM`; failing that, among the bombed side's,
`BOMBENDUS`; anyone else nothing. **It is told whatever was hit.** After the standing values: `PROV` the province's
name, `ATTACKER` the bombers' first country's name and `ATTACKER_ADJ` its adjective, `ORDER` the name of the first
bomber unit's order, and `DAMAGE` and `DAMAGE_SHORT`, which are the same text. Both of the message's countries are the
bombers' first, on the bombed player's message too; its Goto goes to the province.

The damage, a line each, each ending in a line feed:

1. every building in the building file's order of which something was destroyed: `BOMB_DAMAGE_BUILDING` with `NAME`
   its name and `SIZE` the levels to three places, cut;
2. each good - supplies, fuel, money, crude oil, metal, energy, rare materials - of which something was taken from the
   stockpile: `BOMB_DAMAGE_STOCKPILE`, `NAME` the good's name (its `*_IRO` text) and `SIZE` as above;
3. each good, in that order, of which production was destroyed: `BOMB_DAMAGE_PRODUCTION`.

Then one last line with no line feed, by the first bomber unit's order and by *d*, the strength the bombs dealt times
10 over 1000, cut - so under a tenth of a point it is nought:

- ground attack or interdiction and *d* not nought: `BOMB_DAMAGE_MEN`, `SIZE` *d* written as men (`builders.md`), which
  comes to **the strength dealt in whole points** - 46.039 dealt reads 46;
- naval strike, port strike or carrier protection: `BOMB_SINK_SHIP` with `SUNK` the ships sunk, as 9.1 writes them,
  where any were; else `BOMB_DAMAGING_SHIPS` where *d* is not nought;
- any other order, nothing.

A text of under three characters is the text of `NONE`.

*Kept as the original's and listed in `docs/enhanced.md`:* `DAMAGE_SHORT` is the whole text again - the original makes a
copy for it and hands over the long one.

*Ours:* the ships a bombing sinks are kept on the bombed side here and read from there (`bombing.md`); the original
keeps them with the bombers. The original writes *d* back over the strength dealt before its strategic-warfare tally
reads it; here the tally scales its own share (`strategicwarfare.md`) and nothing is written back.

## 10. A unit put on the map

*From `reversing/findings/FINDINGS-messages.md`, "A unit put on the map".* `CDeployment`.

**The player is told `UNITDEPLOYED` of every unit of his put on the map** [exe]: one he places, and one that joins a
unit in the field - a finished upgrade's brigade joining the unit its line was ordered for among them
(`upgrades.md`, section 4), told before the join's own `TRANSFEREDSUBUNIT`. Nothing else is asked: not the unit's
kind, not who placed it. Nobody is told of another country's.

- `UNIT` the unit's name and `LOCATION` the province's, after the country's own variables [exe];
- the message's province is the one the unit is put in, so its Goto goes there and its text is written over it;
  the first country is the owner and there is no second [exe];
- the type logs it and writes it on the map and does not pop up, in Their Finest Hour's file and BlackICE's [mod:
  `interface/messagetypes.txt`]; its `_MAP` text is "$UNIT$ deployed." [mod: the localisation].

Not raised until a deployment was seen to write nothing on the map.

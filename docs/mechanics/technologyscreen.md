# The technology screen: what goes in each element

What the original's technology screen writes into its elements, where it puts a
technology, and what its entries show, written as rules this project can implement. No
addresses and no offsets. Each rule says how sure it is - `confirmed`, `likely`,
`inferred` in the fact base's vocabulary. Where this project chooses its own behaviour
the paragraph is marked **Ours**.

Source: `reversing/findings/FINDINGS-countryviews.md`, section 5, read for this. **Nothing
in it was checked against a running game** but what a section says was.

What the screen shares with the others the top bar opens is `countryviews.md`; its four
sliders are `sliders.md`; what research does is `research.md`. Colours are written `§R`,
`§G`, `§Y` and `§W`: the escapes for red, green, yellow and white.

In what follows *level* is the level of a technology the country has, and a technology is
*of one level* when its file gives it no `additional_offset` (`research.md`, section 1).

## 1. The window

`confirmed` The screen is the window `country_technology` of
`interface/country_technology.gui`. The code finds these by name:

| kind | names |
| --- | --- |
| text boxes | `leader_ship_label`, `current_research_label`, `automation_setting` |
| icon | `bg_countryskin`, and one named `bg_tech_` + folder for each folder |
| buttons | `close_button`, `mode_arrow_left`, `mode_arrow_right`, and one named `techtree_` + folder for each folder |
| list box | `current_research` |
| windows | `tech_tree`, `tech_categories`, `tech_details` |

and four windows of the type `tech_slider`, at `leadership_slider_start` and each next one
further by `leadership_slider_offset`. The original makes those children of a third
top-level window, `country_leadership_sliders`, which lies exactly over the screen.
*Ours:* they are children of the screen itself, which comes to the same place.

## 2. The two lines of figures

`confirmed` **`leader_ship_label`** is the text of `DISPOSAL_OF_LEADERSHIP`, then `:§Y `,
then the country's leadership to two decimals: `Distribution of leadership:§Y 27.31`.

`confirmed` **`current_research_label`** is the text of `CURR_RES_LABEL` with two places
filled:

- `$MAX$` is what the research slider holds, to two decimals;
- `$CURR$` is the number of projects on the queue, between a colour and `§W`: **`§G`
  unless the projects outnumber `$MAX$` by a whole one or more, then `§Y`**. The routine
  has a red arm that cannot be reached.

In English: `§G7§W projects of §Y6.82§W possible.`

## 3. The folders, and where a technology goes

`confirmed` The folders are those `common/technology.txt` lists under `folders`. For each,
on every pass: the icon `bg_tech_` + folder is shown if it is the folder chosen and hidden
if not, and the button `techtree_` + folder is set to **frame 2 if chosen and 1 if not**.
The first folder that has a button is the one chosen when the screen is made.

`confirmed` **The tree is one `tech_entry` window for each technology of the folder
chosen** - each technology's file names its `folder` - made as children of the window
`tech_tree`, which is emptied first. **An entry is put at the `positionType` named after
the technology: its key + `_position`.** A technology with no such position stays at the
corner of `tech_tree`.

That is the whole of the layout. The lines and arrows between technologies are the
folder's picture, not anything drawn from the data; a mod that adds a technology gives it
a position and, if it wants one, paints its arrow.

*Not read:* what the folder buttons do. *Ours:* pressing one chooses its folder.

## 4. An entry in the tree

`confirmed` throughout. The window type `tech_entry` has:

| kind | names |
| --- | --- |
| buttons | `bg_finnished`, `bg_endless`, `bg_oneshot`, `bg_cant` |
| icons | `progress`, `icon_finish_type`, `tech_status_researching` |
| text boxes | `name`, `difficulty`, `year` |
| box of overlapping elements | `input_box` |

**The background** is one of the four buttons; the other three are hidden.

| the technology | shown |
| --- | --- |
| of one level, and the country has it | `bg_finnished` |
| of one level, not had, and may be researched | `bg_oneshot` |
| of many levels, and the next may be researched | `bg_endless` |
| may not be researched | `bg_cant` |

"May be researched" is `research.md`, section 5. A technology of many levels is never
shown finished: with every level had, the next may not be researched and it is `bg_cant`.

**`name`** is the technology's name for one of one level. For one of many it is the name,
`: `, **the level being worked towards** - one more than the country has - ` / `, and the
last level there is: `Small Arms: 3 / 12`. With every level had it is the name, `: ` and
the text of `TECH_AT_MAX`: `Small Arms: (Max)`.

**`progress`** is a bar, filled to `level * 100 / last level` hundredths, cut off - the
levels had, of those there are - and empty for a technology of one level. It is not how
far the current level has got; that is on the queue.

**`difficulty`** is the technology's difficulty behind `§G` under 3, `§Y` from 3 to 5 and
`§R` above 5.

**`year`** is the year the level being worked towards is due (`research.md`, section 3):
the start year for level 1, the first offset for level 2, and so many years more for each
level after.

**A technology of one level that the country has shows no difficulty and no year.**

**`tech_status_researching`** is shown while the technology is on the queue.

**`icon_finish_type`** is given the sprite `icon_` + the category the technology adds to
when a level is finished + `_small`, and **`input_box`** one `tech_category_entry` window
for each category that makes it cheaper, whose icon `tech_icon` gets `icon_` + category +
`_small`. In both, with no sprite of that name the icon keeps what its file gives it.

*Not read:* what clicking an entry does. The original's own tooltip keys say
`TECH_DC_TO_START` and `TECH_DC_TO_STOP`. *Ours:* a click chooses the technology for the
panel of section 7, and a double click puts it on the queue or takes it off.

## 5. Theories and practicals

`confirmed` The window `tech_categories` holds one `tech_category_skill_entry` window for
each theory and practical, put at the `positionType` named after it - its key +
`_position` - and filled on every pass:

- the icon `tech_cat_icon` has the sprite `icon_` + key;
- **`skill`** is how much of it the country has, to one decimal, cut off; **a dash when it
  has a tenth or less**; behind `§G` when the figure is another country's being shared
  with it;
- **`tech_skill_indicator`** is a bar of twenty steps: the whole part of the figure, at
  least one for any at all, at most twenty.

`likely` The bar's sprite has 21 frames, the first of them empty, and twenty-one settings
from nought to twenty: so the icon's frames are counted from nought, where a button's are
counted from one (`interface.md`, section 5). *Ours:* drawn that way.

A theory another country shares is built (`aid.md`, section 2): its figure is the sharer's where
that is above the country's own, and shows green then (`CTechSkillEntry`).

## 6. The queue

`confirmed` throughout. The list box `current_research` holds one `current_research_entry`
window for each project on the queue, in order. It is made again when its length or order
is not the queue's, and each line is filled on every pass. *Ours:* a project still on the queue keeps its line and only a
new one's is made (`CGuiListBox.Arrange`), so the list stays where it is scrolled to, as near as the shorter list lets it.

| kind | names |
| --- | --- |
| buttons | `bg_current_green`, `bg_current_orange`, `bg_current_red`, `cancel`, `tech_prio_maxup`, `tech_prio_up`, `tech_prio_down`, `tech_prio_maxdown` |
| icon | `progress` |
| text boxes | `name`, `level`, `data` |

**The background** says how well the project is manned, from the leadership it is given a
day (`research.md`, section 2): `bg_current_green` with a whole point - 0.99 of one or
more - `bg_current_orange` with part of one, `bg_current_red` with none. The projects are
manned in the queue's order, so with 6.82 to spend the seventh is orange and an eighth
red.

**`name`** is the name, and for a technology of many levels `: ` and the level being
worked on: `Small Arms: 2`.

**`level`** is the level being worked on **in roman numerals**: `II`.

**`data`** is the day the level will be finished, **year first**: the year, the month's
name and the day, as `1936 April 14`. It is `?` when a day adds nothing. The days it takes
are what is left of the level over what a day adds, and one (`research.md`, section 3).

**`progress`** is how far the level has got, in hundredths.

**A project that may not be researched is red with a `?` too, wherever it stands**: its `allow` has stopped holding, so it is
passed over, keeps its place and uses nothing, and those under it are manned (`research.md`, section 2). The original shows
the same red for it as for one the leadership did not reach. *Ours:* a line publishes `allowed` (`yes`, `no`), by which
BlackICE's declared line says `OPENHOI_TECH_HELD`, on hold, and not that it waits for leadership; and its tooltip says what it
needs (section 9). `measured`, a BlackICE game: Italy on 5 June 1936, 36.617 to spend on 40 projects, Industrial
Efficiency second and Industrial Production third at nothing since the peace with Ethiopia in March - both ask for a war or the sixth level of
Industry -, Political Integration likewise the 32nd, and the 40th with the 0.617 left.

*Not read:* what the five buttons do. *Ours:* `cancel` takes the project off the queue;
`tech_prio_up` and `tech_prio_down` move it one place towards the front or the back, and
the two `max` buttons all the way. Clicking the line chooses the technology and brings up
its folder.

### 6.1. Auto renew, the player's tick

*Ours*, asked for by the user: the research puts the next level of a technology at the end of the queue as a level is finished
(`research.md`, section 4), and the player may switch that off for himself. **The rule stands and the game holds nothing of the
tick**: with it off, the client orders each such level off the queue again as the hour that finished it is over (`CAutoRenew`,
`CSession.FollowRenewals`), by `CStopResearchCommand`, an order of the player's like any click. So it runs before the next day's research gives
the level anything, goes to a host as his orders do, and is in the recording.

- **Declared by the mod** [gui]: the window `openhoi_tech_renew` with the checkbox `auto_renew_checkbox`, put in the screen's window; its words
  are the mod's. With none declared every level renews, whatever the player's file says.
- **Only what finishing put back is taken off**: the technologies of the hour's `TECH_REPEAT` messages for his country (`research.md`, section 11),
  where they are on the queue once the hour is over. A level he queues himself stays until it is finished in its turn; one ticked off later takes off nothing renewed before;
  a technology with no level left, or whose next may not be researched, was never put back. A level an event gives renews nothing and takes nothing off.
- **The progress carried over is kept**, as with `cancel`: what was over of the finished level stands with the technology, in the save too, and
  the level goes on from there when it is queued again.
- **Ticked is the default.** The choice is `auto_renew_research` in `openhoi_settings.txt`, written as it is pressed, and holds for the next game.
- **With Ai Control, Research AI or Slider AI the tick does nothing and is greyed**, the mod's `off_tooltip` saying why: the country has a tech minister then, who
  takes every finished level of a technology of several off himself (`ministers.md`, section 2).
- **A game played back, or watched, orders nothing**: what was ordered is in the recording.
- **An autosave of the same day runs those orders first** (`CSession.TakeHeldAutosaves`), for the game loaded from it would hold the renewed level and no
  order to take it off. Any other autosave is made as it was.

Between machines a client's order takes the way any of his does, so the level stands on the queue until it is back from the host.
`measured`, BlackICE as Italy from 5 June 1936, the tick off: five levels finished by 13 June and three more on the 20th, the eight gone from the queue, the rest in
their order, `mass_events` at level 1 with the 0.00104 carried over; the autosave of the 20th without the three. Ticked on again on the 19th, the levels finished on the 20th,
the 22nd and the 23rd stood at the end as ever. The game's recordings, crossing two loads, played back to the same queue.

## 7. The panel for one technology

`confirmed` unless said. Choosing a technology hides `tech_categories` and shows
`tech_details` in its place:

- **`photo`** is the picture `gfx/pictures/tech/` + key + `.tga`, if the install has one;
- **`name`**, the heading, is the name of the level - **where a model's name comes from**:
  the text of `TAG_key_level` if there is one, `TAG` the played country's, else of
  `key_level`, else the technology's own name, with `: ` and the level for one of many. The
  level is the one it would be, the country's plus one; **for a technology of one level it is
  the country's own**, 0 until it has it and 1 after. The texts are the localisation's, `[mod]`;
  the keys' pattern and the order they are tried in are `[exe]`;
- **`name_expl`**, the line under it, is the technology's name and, in brackets, the level it
  would be: `Agriculture (5)`; a technology of one level always reads `(1)`. **These two were
  built the other way round at first**, as the reading had them; the user saw it
  against the original, and the routine read again agrees with the original's screen;
- **`desc`** is the text of key + `_desc`;
- `difficulty`, `year` and `input_box` as on an entry - but the input icons are the
  larger `icon_` + category, `likely`;
- **`icon_finish_type` is the full picture here, `icon_` + category with no `_small`.**
  The routine for the panel builds the name without it. This was drawn small until
  review in play showed it was the wrong size: the reading had it right and the
  first write-up of it said "as on a tree entry";
- `tech_status_finnished` is shown for a technology of one level that the country has,
  `tech_status_researching` for one on the queue;
- **`start`** reads the text of `ITEM_RESEARCH_START` and is disabled when the technology
  may not be researched; for one already on the queue it reads the text of `cancel`;
- **`effects`** is a list of what the technology does, one `detail_entry` window a row, its text box `text` holding
  the row (`reversing/findings/FINDINGS-countryviews.md`, section 5.5, `confirmed`):
  - **the text is a tree entry's tooltip's what-the-levels-do** (section 9), **at the same level**: the country's
    level plus one, or 1 for a technology of one level - no cap, so one at its last level is described a level past
    it, and a finished one-level technology shows what it did before, the units and buildings it allows among it.
    Every figure is the total at that level, not the step to it;
  - **laid out at the row text box's `maxWidth`** in its font, whole: a line breaks where it and one `O` are wider,
    at the last space that leaves it narrow enough, the space dropped, or - its first word too wide - after the most
    characters that fit. A colour escape measures nothing. *Ours*: what is cut from a line starts with the spaces the
    line began with, as in a tooltip (`tooltips.md`, section 3; `docs/compatibility.md`, entry 58);
  - **then split at its line breaks**, and a row made of each piece as it is - **a piece under two characters is no
    row**, so a blank line vanishes; no colour is carried onto a continuation, no space trimmed. A first row is made
    before any piece, and a new one after a piece only where another follows - so **the list always ends in an empty
    row**, and a technology that does nothing shows one empty row;
  - **made only when the panel is**: a technology pressed in the tree or the queue, the same one again included. A
    level finished, a law or a minister changed meanwhile leaves the panel's name, year, difficulty and rows as they
    were until something is pressed - the original's, kept (`docs/enhanced.md`). The width, the font and the row's
    size are the `.gui`'s; the two characters and the rule are the executable's.

*Ours, where a mod declares them*: **`openhoi_tech_effect_entry`** in place of `detail_entry`, a row for each thing the
level does it to: the fact `of`, the unit types by their whole names, those it does the same for in one row, and its text `text`, all
of the figures, broken by the row itself (`CTechnologyEffectsText.Rows`) - the original's short names and lines cut to 180 wide could not
be made out ("Gar: Weight -9000.00"). A technology had to its last level is said at that and not a level past it. **The place
`openhoi_tech_needs`**, a window `openhoi_tech_need_entry` in it for each technology the `allow` block asks for, each once at the
highest level asked, none of a "none of" (`CTechnologyNeed`): its facts `technology`, `level` (`1/3`), `met`, `one_of`, and a press of its
key `open` goes to it. And the panel's own facts: `standing` (`open`, `queued`, `done`, `locked`), `level`, `days` at one leadership a
day, `adds_to`, `cheaper`, `asks` (`no`, `few`, `yes`), `does`, and `technology`, its name where the heading has a model's.

*Ours:* `start` puts the technology on the end of the queue, or takes it off; the panel's own `close` goes back to the
theories and practicals. Where a mod declares the screen's home (`openhoi_tech_home`), a press of `start` that was taken shuts the panel too,
the user's wish of 2026-12-31; one that was not leaves it up, and without the declaration it stays up as before. `start` and the two status icons are kept up to date as the panel stands, the original's
routine for them past the panel's making not being read.

**A row a piece is put in is made 180 wide and as tall as its text** - its text box's own account of it, its lines
times its font's line height and its border twice: Arial12's 14 for every filled row, a piece never wrapping again. A
row left empty - the last, or the only one of a technology that does nothing - keeps its window's file size, 1024 by 16.
`confirmed` (read in `reversing/findings/FINDINGS-countryviews.md`, section 5.5). **What that does to the list**,
by the list box's rule (`interface.md`, section 2): each row is put in the list before its text is set, so the list
counts its rows by the 16 of the file - five in the box's 82 - and then lays them out **a first row's height apart, 14**,
where they were 16 apart before; `spacing` plays no part, so the empty row last is 14 below the last line, not 2.
`confirmed` from the two readings together; nothing measured on the original's screen. Built
(`CTechDetailsRows.RowSize`) and tried with `--click`: Small Arms pressed in the tree, its rows 14 apart, two presses of
the list's down arrow moving it two rows. **A line wider than its row (180) or than the list (310) is drawn whole**,
past both (read in `reversing/findings/FINDINGS-listbox.md`, section 4; `interface.md`, section 2): the row's
text box is an `instantTextBoxType`, whose letters are drawn with no test against any rectangle, and nothing in the
original's interface clips - its draw list's scissor cuts to a rectangle that is only ever zeroed, for an object no
code flags. So a line laid out to 330 less an `O` - 321 units for "SS: Sea Defence +2.00 , Convoy Attack +4.00 , Sea
Attack +2.00" of Acoustic Torpedo (`electric_powered_torpedo`), Arial12 - stands 11 past the list's right edge,
inside the 1120-wide panel. `inferred` as a whole (a store through a computed pointer cannot be ruled out by a scan);
nothing measured on the original's screen. Here nothing is cut either, as before the reading, and tried with `--click` -
the top bar's Technology, the Secret tab, Acoustic Torpedo: that line whole past the list's edge, and
cut at it after "+2." with the list box made to clip for the trial, as a control.

## 8. Ours

- **The screen is opened by the top bar's Technology button**, or with
  `--screen=technology`. `--research=key,key` queues technologies and `--technology=key`
  chooses one, for looking at the screen without a mouse.
- **What each element says is worked out in `OpenHOI3.Interface`** -
  `CTechnologyScreenText`, `CSliderText`, `CRomanNumerals` - and tested.
  `src/Screens/CTechnologyView.cs` and the four entry classes beside it find the elements
  and set them.
- **Every change to the queue is one command carrying the whole queue**
  (`CSetResearchQueueCommand`), which the game refuses if a technology it adds may not be
  researched. A project already queued whose `allow` has stopped holding - a technology
  that asks for a war, once the war is over - may stay, be moved and be cancelled: the
  research gives it nothing and it keeps its place (`research.md`, section 2). Until a
  player's report, the command refused it too, and with two such projects queued nothing
  on the queue could be changed.
- **What each project is given is worked out for the screen as the day's research would
  work it out** (`CResearch.ShareOut`), so the backgrounds and dates are right the moment
  the queue is changed, before a day has run.

- **A mod's home of the folders** (`frontendlook.md`, section 8.2), an enhanced game's alone: the screen opens on the
  mod's `openhoi_tech_home`, no folder chosen, and its tiles open the folders, a back key on `openhoi_tech_bar` leading
  home. Nothing the game holds changes: the folder open is the screen's, as the original's is, and the queue, the
  choice and the tooltips are as without it. Without the window, the original's folder buttons, one folder always open.
- **That home in branches, and the screen in pages** (asked for by the user in his review: "the technology tab has
  to be redone entirely"), by what the mod declares in `interface/openhoi/` and nothing without it. Everything the game holds
  is as it was.
  - `openhoi_tech_tabs` [gui]: the window of the keys over the screen - `openhoi_tech_page_tree` and `openhoi_tech_page_skills`,
    its two pages, and `openhoi_tech_tab_<branch>`. A branch is a window of the home's, `openhoi_tech_branch_<branch>`, with the
    tiles of its folders; which folder is whose is read off that. **With a skills page the theories and practicals have
    that page to themselves and the panel for one technology no longer takes their place**: the mod lays it over the screen, and
    Escape shuts it first (`CTechnologyView.HasPages`). A double press of a tree's entry starts or stops its research as ever:
    the panel its first press brought up goes with the second.
  - **A click of the right button on an open folder's tree, on a technology of it too, goes back to the home** as the back key does, by the
    declaration's `press_right` (`uilanguage.md`, section 16; asked for by the user); with the button held and moved the tree is dragged, as ever. With the panel for one
    technology over the screen - a technology found by the search brings it up - the click shuts that first, as Escape does, and the next goes back.
  - A branch's window is told of each of its folders `<folder>_open`, how many of its technologies may be researched now,
    `<folder>_queued`, how many are, and `<folder>_known`, the share of all its levels the country has (`CTechBranch`). Counted
    behind the loading screen, and again as a day turns or the queue changes, **a folder a frame**, those in sight first.
  - `openhoi_techtree_<folder>` [gui]: a window that draws the folder's tree, its groups, headings and arrows, in place of the
    folder's picture, **each technology at the declaration's place `<technology>_position`** in place of the files' position of that
    name; one it names no place for goes to its `openhoi_tech_others`, so that a technology a file adds is never lost. Made as
    the folder is opened and let go as another is, its technologies with it (`CTechnologyView.LetGo`; `performance.md`, section 58).
    A folder without one is drawn as before.
  - **What a submod adds is not lost**: a folder no branch has a tile for is a key, the window `openhoi_tech_other_folder` (`open`; the fact `folder_name`), at the place
    `openhoi_tech_other_folders` of the branch that has it, which is told `more_folders`, and in a theme with the folders' own keys at the screen's place of that name; a theory or practical
    with no place `<category>_position` goes to the skills' `openhoi_tech_others`, and they are told `more_skills`.
  - `openhoi_tech_search`, the box `search_text` and the key `clear`, and `openhoi_tech_found`, its list `lines` of
    `openhoi_tech_found_entry` windows with a key `open` (`CTechFinder`, `CTechnologySearch`): what is typed is looked for in
    every technology's name and folder, all its words, the names that begin with it first, twenty-four at the most, in lines made
    once. A press, or Enter for the first, chooses the technology, its folder coming up with it. **A line left out by what is typed
    next is hidden and stays so** (`CGuiListBox.Filter`): in a list of `uneven` rows it was shown again where it had last
    lain, a technology not found that no press chose - under the two of "die" stood seven of "di".
- **A theme may have the original's arrangement though the mod has a home**: where the window as the theme chosen declares it
  whole for itself (`uilanguage.md`, 8.4) holds no `openhoi_tech_home`, the screen stands as the original's - the folders' own keys
  shown, one folder always open, the panel for one technology in the skills' place, Escape letting the technology go before it shuts the screen
  (`CTechnologyView.TakeArrangement`, asking `CGuiWindow.HasNow`). Taken as the player chooses the theme, with the screen up too; nothing is made
  again: the trees' technologies stand at the same places' names in either theme's `openhoi_techtree_<folder>`. BlackICE's "Classic".
- **Each folder's tree is made once and kept**, the folders not open hidden: the original empties the tree
  and makes it again for each folder chosen, which shows the same entries; here every folder's is made where the screen
  is first made - behind the loading screen, where a mod's declaration says so (`prepare = at_load`; `CCountryView.DrawUnseen`, `FilledUnseen`) - so that
  choosing a folder makes nothing. Only the open folder's entries are filled each pass, as the original fills its tree.
  BlackICE's tree cost some 60-80 ms a folder made as it was opened.

- **What the screen says of itself** to a window a mod declares (`uilanguage.md`, 13.4), nothing of it shown by the original's: each entry of
  the tree the facts `technology`, its name, and `level`, the level worked towards of how many (`3/12`), the words for one had to its
  last, or nothing, `complete`, whether the country has all there is of it - the original shows one of many levels as one that
  cannot be researched then -, `looked_at`, the one the panel is about while it is open, `standing`, the word a line of the search has (`queued`, `done`, `open`, `locked`), and how its research stands, `research`: `no`, not on the queue, `worked`, given leadership, `waits`,
  on the queue and given none because it ran out before it, `held`, passed over because its `allow` has stopped holding (section 6). While it is on the queue an entry has **the figures of its line there, worked out by the
  same routines from the same share of the day's leadership** (`CResearch.ShareOut`, once a pass for the queue and the tree together): `research_percent`, `progress`'s hundredths; `research_share`, the same to the thousandth as a share of
  one, for a meter; `research_date`, `data`'s day as the line writes it, nothing where it has a question mark; `research_soon`, whether that is within a year, so that a day and a month say it; and `held_why`, while it is `held`, the sentence and the needs the
  line's tooltip gives. `years_ahead` is how many years before its time the level worked towards is - what the year's penalty counts (`research.md`, section 3) -, nought once it is due. BlackICE draws the card as the bar of its
  research from these (the user's choice, 2027-01-01), one card in every theme, each in its own colours; its "Classic", a window of its own, does not ask for them. **The card is never made again for them**: a day's progress is a fact that changes, and the bar runs on to it by its `change`; the screen `tree_folder`, the folder whose
  tree is up, which stays as a mod's home comes over it, `tech_page` (`tree`, `skills`), `tech_branch`, `tech_open`, whether a folder is, and
  `leadership`, the figure of the heading alone; a line of the queue `dated` (`yes`, `no`), whether there is a day it will be done, and `allowed` (section 6), where the
  original writes a question mark; a theory or practical `skill_name` and `skill_kind` (`theory`, `practical`). Each theory and practical is put at its `<category>_position` (`AddBeside`),
  and in a window a mod draws says its tooltip wherever on it the pointer is, not on its picture, its bar and its figure alone.

## 9. Tooltips

Source: `reversing/findings/FINDINGS-techtooltip.md`. Tried with `--click`;
reviewed in play: "Looks good". How a tooltip is shown is `tooltips.md`; the sliders' own are
`sliders.md`, section 6. `confirmed` unless said.

**`leader_ship_label`** says where the leadership comes from:

    base = the sum over the provinces the country controls of
           (its leadership + local_leadership) * (1 + local_leadership_modifier), none below nothing

`BASE`, ` §Y`, the base to two places, cut, `§W` and a line; the sources of `global_leadership` and
then of `global_leadership_modifier`, straight on; and where technology adds leadership, a line,
`FROM_TECHNOLOGY`, `: §G+`, it times a hundred to two places, `%§W` and a line. The original adds a
line for each technology the country shares with another, `SHARE_TECH_TOOLTIP` with what it costs, and so does this
since sharing was built (`aid.md`, section 2; `CTechnologyTooltips`).

**An entry of the tree** says the same over any of its elements:

- the name, ` (`, the level - the one the country would research next, or **1 for a technology of
  one level, had or not** - and `)` and two lines;
- where it may not be researched: `TTE_ALREADY` where it is on the queue, else why not - for a
  technology of one level had already `ALREADY_RESEARCHED`, otherwise its `allow` block's account
  of itself, below - and a line;
- what that many levels do, below;
- the third part, under its own line once the mouse is still: `TECH_DC_TO_STOP` for one on the queue,
  else `TECH_DC_TO_START`.

**A theory or practical** says its name - and, *ours, where the mod words it* (`OPENHOI_SKILL_GROWS` and its kind,
`CSkillGrowthText`), how it grows: the technologies whose levels add to it, the units and buildings that do as they are finished, the
battles that do (`research.md`, sections 4 and 10), how many technologies it makes cheaper, and that it fades by the month. Where another country shares it, the second half is
`TW_SKILL_SHARE` with the sharer and both levels, built (`CTechnologyTooltips.SkillShared`).

**A line of the queue** answers by its element: `tech_prio_maxup` `PEN_MAX_PRIO`, `tech_prio_up`
`PEN_PRIO`, `tech_prio_down` `PEN_NON_PRIO`, `tech_prio_maxdown` `PEN_MAX_NON_PRIO`, `cancel`
`TECH_SUSPEND`, anything else `TECH_TREE_INFO` with the level being researched for a technology of
many levels and nothing for one of one. *Ours, where the mod words it* (`OPENHOI_TECH_HELD_TIP`): under that, over the line
and not its buttons, for a project that may not be researched, the sentence that it is on hold and its `allow` block's account
of itself, as on an entry of the tree. **Then, whichever it was**, research efficiency: where its
sources come to two characters or more, or technology adds above nothing, a line,
`MODIFIER_RESEARCH_EFFICIENCY` and `:` and a line; what technology adds as on the leadership label,
where above nothing; and the sources, where two characters or more.

*Ours:* **how a line's cost and days were come to**, an enhanced game's, asked for by the user beside
the production queue's (`productionscreen.md`, section 8; `CResearchCostText`). Under everything above, over the
line itself and not its five buttons, a blank line, the heading `OPENHOI_RESEARCH_COST_HEAD` and a table of one column
of figures, worked as `research.md`, sections 2 and 3, have it:

- **the cost**: the plain cost of the technology's difficulty, in leadership-days; for each category it names in
  `research_bonus_from` its share of the bonus, with the country's level in it and its weight - a level under 5 makes it
  dearer; nuclear research for a technology marked `is_nuclear`; what the most bonus, nine tenths, gives back where the
  bonus comes to more; the multiplier, where there is any bonus; and the cost, `CResearch.Cost`;
- **the days**: the research efficiency the cost is divided by, and the least it may be, a tenth, where that bites; the
  year's penalty it is multiplied by, for a level researched before the year it is due; the leadership the queue gives
  the project a day (`CResearch.ShareOut`), which divides it; what is left of the level, where some is done; and the
  days, `CResearch.DaysToFinish` - the line's own date's, `?` where a day gains nothing.

A level researched early ends with `OPENHOI_RESEARCH_COST_NEWYEAR`: the days are today's penalty's, as the line's date
is, and the penalty falls every New Year. Fourteen keys `OPENHOI_RESEARCH_COST_...` in the mod's
`localisation/openhoi/texts.csv`, the heading's switching the block on. A divisor is written `/`: the tooltip's font
drew `÷` so like `+` that it read as one. The figures between the first row and each total are each rounded to a
thousandth, so they need not multiply out to it exactly; the totals are the two functions'. Display only. Seen
with BlackICE, the mouse's own events: Germany's Small Arms on 1 January 1936, 162.5 with two categories and
Grand Battleplan Doctrine at nought adding a twentieth, x0.942, 153.075 leadership-days; efficiency 1.21, x6 for
1938, one leadership a day - 763 days, the line's 3 February 1938.

**The panel for one technology:**

- **a category icon** of `input_box`: `TECH_ICON_SPEED_MOD` with the category, the country's skill
  in it to one place, its weight for this technology times a hundred to no places, and what the skill
  does to the speed - `§R` below nothing or `§G+` above, then it times a hundred with only the places
  it needs (`research.md`, section 3: the skill's term of the bonus);
- **`start`**: `TTE_ALREADY` for one on the queue; why not for one that may not be researched;
  otherwise `START_RESEARCH` with the days, below;
- **`icon_finish_type`**: `ICON_FINISH` with the category a level adds to;
- **`difficulty`**: `DIFFICULTY_TECH`.

**The start button's days** are those at one leadership a day, from nothing done, ignoring what the
country gives research:

    level = the country's level + 1
    work  = what a level costs / research efficiency
    days  = work * this year's penalty for that level           if that is no more than the year has left
    else    the year's days left, and of the work what they do at this year's penalty taken off;
            then year by year, what is left at that year's penalty, a whole year at a time
    $DAYS$ = days, cut

The penalty is the year's of `research.md`, section 3; a year has 365 days and today counts as left.

**Why not: the `allow` block's account of itself** (`reversing/findings/FINDINGS-techtext.md`;
tried with `--click`). The original draws it with the routine a decision's
`allow` is drawn with, in a scope of the country alone, and so does this: the block
is the script's own (`research.md`, section 5) and its account is `CConditionText`'s
(`scripttext.md`, section 3), so **every condition the script's text has words for says itself
here**, BlackICE's `year`, `war` and `has_country_flag` among them - tried with `--click` on
Hungary's Submarine Technology, the same before and after. Every condition is written, met or not,
each with an asterisk, `(§G*§W)` where it holds and `(§R*§W)` where not. A level of indent is three
spaces. **The indentation is the one the mod's DLL corrects the original's to, by
decision** (`docs/compatibility.md`, entry 10); the words and the order are the
original's:

- at the top the block is a plain list: each condition at no indent with its asterisk;
- "one of" (`OR`) is `OR_TRIGGER_STARTS` and `:`, with its own asterisk only at the top; "all of"
  (`AND`) below the top is `AND_TRIGGER_STARTS` and `:`; each of their conditions follows a level
  deeper than the group, its asterisk, and its own line or block;
- "none of" (`NOT`) writes its conditions **in the opposite words**, an asterisk green where the
  condition does not hold, and stands on its parent's line;
- `any_owned_province` is `ANY_PROVINCE_STARTS (country):` and its condition a level deeper with no
  asterisk;
- the lines: a technology `§Y` name ` (` folder `)§W` `TECHNOLOGY_HIGHER_THAN` - or
  `TECHNOLOGY_LOWER_THAN` inside a "none of" - `§Y` the level `§W`; `num_of_ports`
  `HAVE_MORE_PORTS_THAN` (`HAVE_LESS_PORTS_THAN`) `§Y` n `§W`; `has_building` `HAVE_A_X_INY`
  (`DONT_HAVE_A_X_INY`) with the building and **the province of the scope, which for a country is
  the province numbered nothing**.

**What levels do** (`CTechnologyEffectsText`; the same reading). Every figure is the technology's
per level **times the level the entry speaks of** - so an entry at its third level says three
levels' worth:

- **for a first level only**: `ENABLE_UNIT_TECH §Y` and each unit type it activates that the country
  may use, and `ENABLE_BUILDING_TECH §Y` and the building it activates;
- for each unit type it changes that the country may use, in the file's order: the type's `_short`
  name, `: `, and its figures on one line - each a label, ` §G` where it helps or ` §R`, `+` above
  nothing, the figure to its places, `§W `, its unit, the lines joined with commas - then the night,
  fort, river and amphibious adjusters and each terrain's, as the designer writes them
  (`builders.md`, section 11). **Here the figures go under the name, a level (three spaces) in, every
  line of them** (`docs/compatibility.md`, entry 58): where a
  technology changes many types - BlackICE's change nearly all - the original's lines run on over several, each
  continuation at the left edge, and where one type ends and the next begins cannot be seen. The tooltip and the
  panel's rows keep a line's indent where they cut it (`tooltips.md`, section 3), so the figures stay in under their
  type however many lines they take. A ship's list of levels in the designer, which names one type, writes its
  figures a line each after `name: ` as before;
- for the whole country, 46 figures in the original's order, each `label: ` and green with a plus
  where it helps, red where not, two places of a percentage for most - some whole, some in hours,
  two with less better - then the two yes-or-no lines, the tactics (**green with a plus whatever
  the sign**), the combined-arms groups, each mission's efficiency and organisation penalty, and
  last, after a line break, decay. The table is the findings file's, section 7.

**Kept as read**, though they look odd: an entry of one level says `(1)` whatever the country has;
the start button's days are at one leadership a day; a tactic's penalty is written `+-100%`; radar
efficiency has no `%` and radio strength one; a building under `any_owned_province` is said to be
"in" the province numbered nothing; what a level allows is said only of the first.

*Ours:*

- ~~**A condition the reading has no words for is left out**: a category's name as a condition, and
  every trigger the base game's technologies do not use - BlackICE's `war`, `faction`,
  `has_country_flag` and the rest (*Not established*).~~ Now every condition says
  itself as `scripttext.md` writes it; a category's name is no condition and is not in the block.
- **A text box lets the mouse through** to what is under it; over an entry's name it is the entry's
  background that answers, which says the same.

## What is not established, in one place

1. **Little was compared figure for figure.** The screen was used in play,
   which found the folder buttons, the queue's priority and cancel buttons,
   `start` and the queue's dates reading year first all right.
2. **What the buttons do**: the folders, an entry's click and double click, `cancel`, the
   four priority buttons, `start`, the panel's `close`.
3. ~~**The panel's `effects` list.** The original makes it from the text section 9 gives an
   entry's tooltip, cut into rows and for a level of its own, and neither was read; its rows are
   ours (section 7).~~ Read and built (section 7); ~~how a wide row is clipped is still open~~ - it is
   not clipped, as read (section 7).
4. **Whether an icon's frames count from nought.**
5. **The separator in a level's name key.**
6. **Sharing.** A category another country shares shows green, and an entry's input icons
   may show the sharer's figure. Sharing is built (`aid.md`, section 2) and a shared theory's
   figure shows green (section 5); what the input icons show of a sharer's figure is still open.
7. ~~**The words of every other condition** a mod's `allow` block may hold, and which condition a
   category's name makes~~ - settled: the block is the script's, its words
   `scripttext.md`'s, and a category's name makes none (`research.md`, section 5); still open,
   **the name of the province numbered nothing**, which the original gives a building under
   `any_owned_province` and is empty here.

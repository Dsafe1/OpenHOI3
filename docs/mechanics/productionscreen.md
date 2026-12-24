# The production screen: what goes in each element

What the original's production screen writes into its elements, written as rules this
project can implement. No addresses and no offsets. Each rule says how sure it is -
`confirmed`, `likely`, `inferred` in the fact base's vocabulary. Where this project
chooses its own behaviour the paragraph is marked **Ours**.

Source: `reversing/findings/FINDINGS-countryviews.md`, section 4, read for this. **Nothing
in it was checked against a running game**; the formats are from the original's own
format strings and the tests hold them.

What the screen shares with the others the top bar opens is `countryviews.md`; its six
sliders are `sliders.md`; what the shares do is `production.md`. Colours are written `§R`,
`§G`, `§Y` and `§W`: the escapes for red, green, yellow and white.

## 1. The window

`confirmed` The screen is the window `country_production` of
`interface/country_production.gui`. The code finds these by name:

| kind | names |
| --- | --- |
| text boxes | `energy_value`, `metal_value`, `rm_value`, `oil_value`, `fuel_value`, `supplies_value`, `money_value`, `nukes_value`, `ic_value`, `transports_value`, `escorts_value`, `automation_setting` |
| icon | `bg_countryskin` |
| buttons | `close_button`, `mode_arrow_left`, `mode_arrow_right`, `build_division_button`, `build_air_button`, `build_ship_button`, `brig_attach`, `convoy`, `escort`, `underground`, `convoy_button`, `theatres_calc_button`, `theatres_assign_button`, `auto_deployment_checkbox`, and **one named after each building** (section 5) |
| list boxes | `build_queue`, `ai_need_queue`, `trade_list`, `convoy_queue` |
| box of overlapping elements | `strat_resources` |

and six windows of the type `domesticpanel_slider`, put at the `positionType`
`domestic_eco_slider_start` and each next one further by `domestic_eco_slider_offset`.

The headline, the labels beside the figures and the pictures are found by nothing: a text
box shows the text of the key its file writes in it.

## 2. The seven resources

`confirmed` throughout. Each is one line: **what the country holds and, in brackets, what
the day did to it**, both in whole units, cut off and not rounded. The original's own
format is `%i (%s%i§W)`.

    change = going out - coming in

over the same ledgers the top bar reads (`topbar.md`, section 2), with what is traded for
counted as coming in.

| the day | the bracket | example |
| --- | --- | --- |
| brought more than it took | `§G+` and the gain | `26820 (§G+459§W)` |
| took more than it brought | `§R` and the loss, **with no minus sign** | `7169 (§R9§W)` |
| neither | `§Y0` | `0 (§Y0§W)` |

So a falling stock is a red number and a rising one a green number with a plus; the sign
is carried by the colour. **That was confirmed of the running game.**
A change of less than one unit a day is written as a nought in
the colour of the way it goes.

The stock is the capital's pool, or the country's own for a government in exile, as on
the top bar. There is no `K` here: the figure is written in full.

*Ours:* the bracket is the top bar's own sums - the day's expense less its income with what was
traded for, every ledger the top bar reads (`CTopBarText.DayOut` and `DayIn`) - where at first it summed five
ledgers out and four in and left trade, debt, tribute and what exiles hand over out of it. The supplies and fuel taken
out of the capital are in the usage (`supply.md`, section 11).

## 3. IC, bombs and convoys

`confirmed` **`ic_value`** is the country's IC, a plain whole number: the middle figure of
the top bar's three.

`confirmed` **`nukes_value`** is the bombs the country holds, to two decimals.

`confirmed` **`transports_value`** and **`escorts_value`** are how many the country has,
followed by ` (+N)` when `N` are being built and by nothing when none are.

The first is the stock the month's `nuclear_production` builds (`nukes.md`, section 1). *Ours:* the
other two are the
transports and escorts the country has on no convoy (`convoys.md`, section 3), and `N` the
ships the queue's convoy lines still have to give, ten an item (`convoylines.md`, section 4).
That "how many the country has" means the free ones and not those on convoys as well is
`inferred` from the two counts the original keeps.

## 4. The strategic resources

`confirmed` The box `strat_resources` holds one small window, of the type
`production_strat_resource`, for each strategic resource the country has the use of any of
(`modifiers.md`, section 6). The window's icon `strat_icon_in_prod` is given the sprite
named `GFX_` + the resource's key + `_small` - **if there is a sprite of that name**; with
none it keeps the one its file gives it.

## 5. The buttons

`confirmed` **A building's button is found by the building's own key.** For every building
whose file says `capital = yes`, the window is asked for a button of that name -
`industry`, `anti_air`, `radar_station`, `nuclear_reactor`, `rocket_test`, `underground`,
`air_base`, `naval_base`: the eight the base game marks so, and the eight its file has
buttons for - and if there is one it is enabled when the country's technology allows the
building and disabled when it does not. A mod's building gets a button by being given one
of its name.

`confirmed` `theatres_calc_button` is hidden whenever the screen is drawn. `escort` is
disabled until a technology allows escorts - one whose file says `allow_escorts = yes`.

`confirmed` **Four buttons order units, each by bringing up a window of its own**:
`build_division_button` the division designer, `build_ship_button` the ship builder,
`build_air_button` the air builder, and `brig_attach` the brigade builder. Each puts away
everything in the screen's own window but its frame - the country's picture, the shadow,
the top piece, the close button, the headline and the automation line with its arrows -
and the window comes up over that. `builders.md` has the four.

The building buttons open the confirm-build dialog (`buildinglines.md`, section 2), and so
do `convoy` and `escort`, for transports and escorts (`convoylines.md`, section 1). `convoy_button` shows the convoy
settings (`convoywindows.md`, section 3), and `auto_deployment_checkbox` is the automatic deployment
(`frontend.md`, section 4.4). **`theatres_assign_button`, "Theatre Forces", is the order of battle
browser's button over again**: one handler for the two, which sorts the player's whole order of battle into the
theatres its units stand in (`oobbrowser.md`, section 3; `agents.md`, section 2.1) - and it takes the mouse with
production delegated (`frontend.md`, section 4.4). `confirmed` (`reversing/findings/FINDINGS-oobbrowser.md`, section 3).
`theatres_calc_button` the original hides whenever the screen is drawn; what it would have done is rebuild the
player's theatres and repaint the theatre mode, which nothing reaches. *Ours:* both Theatre Forces buttons post
`CTheatreForcesCommand`, where the original calls the sort straight from the button; and the original calls it with
the flag that spares, under a theatre whose headquarters has an agent, a unit whose nearest agent answers a question
nobody has read - which this sort does not have, for either button. Built; at first the button did
nothing. `escort` is disabled as above.

## 6. The four lists

`confirmed` `build_queue`, `ai_need_queue`, `trade_list` and `convoy_queue` are each made
again when their length is not the model's, and otherwise have each line filled.

*Ours:* `build_queue` is made again also when its lines are in another order, and **a line still in the
queue keeps its row** - only a new line's row is made, one gone is freed, and the rows are put in the new order
(`CGuiListBox.Arrange`). What shows is what making every row again shows, the list where it was scrolled to; the target
unit's name is set again on each. Made whole again, a move of one line in a queue of 268 took three
quarters of a second, and a player's queue of over 400 made every move a wait.

### A line of the build queue

`confirmed` Each line of `build_queue` is a window of the type `queue_entry`, for one line
of the country's queue (`buildqueue.md`, section 1). Source:
`reversing/findings/FINDINGS-buildqueue.md`, section 8.

| element | what goes in it |
| --- | --- |
| `production_queue_green`, `production_queue_orange`, `production_queue_red` | one of the three: green for a line paid more than 0.990 of a day the last time the queue was worked through, orange for one paid anything, red for one paid nothing |
| `production_speed` | what it was last paid, as a whole percentage: `100%` |
| `ic_cost` | what a full day of it costs, to two decimals, cut, with the text of the key `IC` straight after: `7.02IC` |
| `eta_date` | the day it will be done at the pace it was last paid, or `---` for a line paid nothing |
| `series_info` | `+` and how many more of the unit follow, for a series; nothing for a line of one |
| `prodqueue_progress` | how far the one being built has got, as a whole percentage |
| `production_queue_naval`, `production_queue_division`, `production_queue_air`, `production_queue_buildings` | one of the four, by what the line builds |
| `counter_type` | the sprite `GFX_counter_` and the first brigade's type key |
| `unit_name` | the line's name, or its first brigade's where it has none |
| `unit_target` | `=> ` and the name of the unit the line is built for |
| `original_country` | a shield, for a line built for another country |

and five buttons: `cancel`, `max_prio`, `prio`, `non_prio`, `max_non_prio`.

**The date:** a line no day has yet worked on is taken to be paid in full.

    left = (duration - progress) / what it was last paid          a part of a day counts as a whole one
    the date that many days on

**The text of `IC` is put straight after the number, with nothing between.** The German
table gives the key a space of its own, ` IK`; the English has none. `confirmed`

**`cancel` asks first, and with Ctrl asks for every line like it** - read and built
(`CBuildQueueCancel`, `CCancelConstructionPrompt`; `reversing/findings/FINDINGS-buildingqueue.md`, section A.5.1)
[exe; mod: the texts]:

- **A press** opens `DefaultConfirm`, another at each press: `CONFIRM_CANCEL_CONSTRUCTION_TITLE` "Cancel
  Construction?" and `_DESC` "Are you sure you wish to cancel this construction?". Ok cancels the line
  (`buildqueue.md`, section 7); Cancel closes.
- **With Ctrl held** it takes **every line of the queue of the same kind with no more progress than this one** - the
  days of work done, so a line further on is spared - in any province: for a building line the same building, for a
  convoy line the same of transports or escorts, for a unit line the same brigade types in the same order. The pressed
  line is among them.
- **Two or more** ask once, `DefaultConfirm` with **no title** and `CANCEL_MULTI_CONSTRUCTIONS_PROMPT` "Are you sure
  that you want to cancel 4 constructions?", the count in yellow. Ok cancels each of them that is still in the queue,
  in the queue's order; Cancel closes. **One** - the pressed line alone - asks as a press does.
- The tooltip's second half has said so all along: `CANCEL_MULTI_CONSTRUCTIONS_DESC`.
- At first a press cancelled the line at once, asking nothing, and Ctrl did nothing more.

*Not read:* what the other four buttons post, and how the date is written. *Ours:*

- **The four other buttons** move the line to the front, one place towards it, one
  place back and to the back (`buildqueue.md`, section 7), which is what their sprites are
  called: top, up, down, bottom.
- **The date** is written as the research queue's is, year first
  (`technologyscreen.md`, section 6).
- `unit_target` names the headquarters a line is aimed at, where it is aimed at one - the theatres screen's Build
  aims its lines so (`theatresscreen.md`) - and is empty otherwise. `original_country` is **the builder's shield** [exe],
  where the line has a builder that is not the country it is for - a licence's seller, or a file's `builder` - and is
  hidden otherwise; its tooltip is `PW_ORIGINAL` "Production licence from $COUNTRY$" with the builder's name. A line
  for another country with no builder, as Britain's for Poland, shows none (read in `CBuildQueueEntry`'s
  constructor). Shown now; it was hidden at first.

### The other three

~~*Not read:* the lines. *Ours:* all three are empty: no AI asks for anything, and there is
no trade and no convoy.~~ Built since: the trade list (`trade.md`), the convoy list (`convoywindows.md`, section 2)
and the AI's needs (`theatresscreen.md`; `messages.md`, section 4.1).

## 7. Ours

- **The screen is opened by the top bar's Production button**, or with
  `--screen=production` after `--` on the command line.
- **What each element says is worked out in `OpenHOI3.Interface`** - `CProductionScreenText`,
  `CBuildQueueText` and `CSliderText` - and tested. `src/Screens/CProductionView.cs` finds
  the elements and sets them, and `CBuildQueueEntry.cs` those of a queue's line.
- **`--order=type,type`** after `--` on the command line orders one unit of those brigades,
  ships or wings for the country played, each called by its type's own name. And
  **`--builder=division:type,type`** - or `ship:`, `air:`, `brigade:` and one type - opens
  the window that orders one with that in it; an exclamation mark at the end gives the
  order as well.
- ~~**`slider_automation_setting`** and the two arrows beside it are drawn as their file has
  them; what the original writes there was not read.~~ Read and built: the slider automation
  (`frontend.md`, section 4.4).

## 8. Tooltips

Source: `reversing/findings/FINDINGS-productiontooltip.md`. Tried with `--click`;
reviewed in play: "Looks good". How a tooltip is shown is `tooltips.md`; the sliders' own
are `sliders.md`, section 6. `confirmed` unless said. By the element's name, all in the first half:

| element | what it says |
| --- | --- |
| `energy_icon`, `_label`, `_value`, and the same for `metal`, `rm`, `oil`, `supplies`, `money`, `fuel` | that good's day, as the top bar's number of it says (`topbar.md`, section 14) |
| `strat_icon_in_prod` | the resource, below |
| `nuke_icon`, `nukes_label`, `nukes_value` | `NO_NUKE_PRODUCTION` where the country's technology makes no bombs, else `NUKE_PRODUCTION` with what it makes, two places |
| `theatres_calc_button`, `theatres_assign_button` | `THEATRE_RECALC_DESC`, `THEATRE_ASSIGN_TROOPS_DESC` |
| `escort` | `LEDGER_ESCORTS`; while the button is disabled, a line more: `NEED`, ` §Y` and the name of the first technology that allows escorts |
| `convoy` | `CONVOYS` |
| `underground` | only while the button is disabled: why it may not be used |
| a building's button | the building's name and a line break; while the button is disabled, `NEED`, ` §Y` and the technology that unlocks it |
| a line of the build queue | below |

Nothing else on the screen says anything - not the IC figure, the counts of transports and
escorts, nor a slider's title, value or need.

**A strategic resource** is `STRAT_DET_RES_TT` - in English its name, a line, what the country has
of the resource's modifier a line a value, a line, and **one line for each province whose resource
reaches the country**:

    "@" + its controller's tag + "  " + its name + " - " + colour + share * 100 to two places + "%§W"

    standing = infrastructure * (1 + local + global infrastructure), held between 0.01 and 1
    share    = standing / what it was built to, or -1 where it was built to nothing
    colour   = §R under 0.330, §Y under 0.990, §G from there

The provinces are those of the resource whose controller gives the country its resources
(`modifiers.md`, section 6), for a country that holds land. **Kept as read**: a province's line
leaves out the flat term its yield has, and one with nothing built reads `-0.10%` in red.
`inferred`: the provinces come in the order the map numbers them.

**A line of the build queue** answers by which of its elements is under the mouse:

| element | first half | second half |
| --- | --- | --- |
| `cancel` | `PEN_CANCEL_PRODU` | `PEN_CANCEL_PRODU_DRO`, a blank line, `CANCEL_MULTI_CONSTRUCTIONS_DESC` |
| `max_prio`, `prio`, `non_prio`, `max_non_prio` | `PEN_MAX_PRIO`, `PEN_PRIO`, `PEN_NON_PRIO`, `PEN_MAX_NON_PRIO` | |
| `counter_type`, `production_queue_division`, `production_queue_air`, `production_queue_naval`, `series_info`, `unit_target` | one line per brigade, `£` + its type's key + ` ` + its name, and `BRIGADE_MIL_CON_CUMULATED_EXP` with the experience gathered, two places | |
| anything else | `PEN_FULL_SPEED` for a line paid a full day, `PEN_PARTIAL_PROGRESS` with the part as a whole percentage, cut, or `PEN_NO_PROGRESS` | |

`£` and a name draw a unit's counter (`tooltips.md`, section 7). A line that upgrades a brigade
says `BRIGADE_UPGRADE_MIL_CON_INFO` instead - a brigade's change of type, built (`upgrades.md`,
section 3).

*Ours:*

- **A building's button opens the confirm-build dialog**, enabled where a technology makes the
  building available, the underground's where the country may train one (`buildinglines.md`, section 2). The escort
  button is disabled until a technology allows escorts, as
  section 5 says it is - `allow_escorts = yes`, which the technology files are now read for.
- **A text box lets the mouse through** to what is under it, as before: over `series_info` it is the
  line's background that answers, which is the speed and not the brigades.
- **How a line's cost and days were come to**, an enhanced game's, asked for by the user
  (`CProductionCostText`). Under the speed - wherever a line answers with it - a blank line, the heading
  `OPENHOI_PRODUCTION_COST_HEAD` and a table with a column of IC a day and one of days, worked as
  `buildqueue.md`, section 2, has it: for each brigade - its type's name over its rows where the unit has several - the
  type's own `build_cost_ic` and `build_time` at the levels it is built with; then each term of the bracket, as what it
  adds: the levels, a hundredth each; what technology does to the type, where it does anything; the practical, with the
  country's level of it, always; industrial efficiency and its technology, where not nought; what the most discount,
  0.99, gives back where the three come to more; and for the days alone the training law. Then what the bracket comes
  to, the build speed of the type's kind, the least the days may be, a twentieth, where that bites, the reserves' share
  for the IC alone, and what the brigade costs a day and takes. A unit of several ends with what it costs and takes, and
  a line saying how; every line with the IC one of the unit comes to in all, `OPENHOI_PRODUCTION_COST_TOTAL`. The
  result is the queue's own pricing (`CBuildQueue.PriceUnit`, `CBuildCosts`), so it is today's: **a line is priced again
  only on certain days** - every day's end under the fix `queue_prices_current` (`buildqueue.md`, section 2) - and where
  its figures are not today's, `OPENHOI_PRODUCTION_COST_STALE` says what it still holds. The other three kinds of
  line, each by its own price:
  - **a brigade's change of type** (`upgrades.md`, section 3): the new brigade's rows and the old type's, plain and at
    the new brigade's levels, each under its name; then `OPENHOI_PRODUCTION_COST_CREDIT`, what is taken off for the old -
    the share of its IC a day by the cost define and the strength the brigade had, the share of its days by the time
    define - and `OPENHOI_PRODUCTION_COST_CHANGE`, what the change costs and takes, its days with their thousandths;
  - **a building** (`buildinglines.md`, section 3): its own `cost` and `time`, the discount's rows in its
    `on_completion` category, the multiplier and the result;
  - **a convoy** (`convoylines.md`, section 2): the two defines of transports or escorts, the country's technology and
    the multiplier where it has any, the least, 0.01, where that bites, and the result. A convoy's line is priced once,
    when it is ordered, so where today's figures differ `OPENHOI_PRODUCTION_COST_ONCE` says what it was ordered at.

  **The working is shown while Alt is held** (asked for by the user: a unit of seven brigades made a table of some
  sixty rows). Without Alt, `OPENHOI_PRODUCTION_COST_HOLD_ALT` alone stands in the block's place, after its blank
  line; the tooltip is asked again every frame, so pressing Alt over a line opens the working at once and letting go
  shuts it, and Alt with the wheel or the arrow keys scrolls one taller than the screen (`tooltips.md`). A mod whose
  localisation has no such key sees the working whole, as before.

  Twenty-four keys `OPENHOI_PRODUCTION_COST_...` in the mod's `localisation/openhoi/texts.csv`, the heading's
  switching the block on. The figures are a table the tooltip box draws (`builtin.md`, section 8; the
  columns were spaces in the tooltip's font before): the column names over a rule, a type's name a group across the
  table with its rows set in under it, and each result - a brigade's, a unit's, a building's, a convoy's, a change's - a
  total row under a rule. Each kind's result is its
  own pricing's (`CBuildQueue.PriceUnit` and `PriceUpgradeOf`, `CBuildingLines.PriceOf`, `CConvoyLines`). Display only.
  Seen on 2026-12-12 with BlackICE, by scripted hovers: Germany's Admiral Hipper, 3.05 IC and 371.75 days at x1.418 and
  x1.768, 4.324 IC for 657 days; a convoy, 3 IC for 40 days; industry in Eisenach, 5.4 IC and 240 days at x1.058, 5.713
  for 253 - each as its line shows. A change of type is tested and was not looked at on screen.
- ~~**The trade list's and the convoy list's lines, and the AI's needs**, are not read and are empty~~ - built since:
  `trade.md`, `convoywindows.md`, `theatresscreen.md`.

## 9. What the screen says of itself

*Ours*, for a mod's declared window (`uilanguage.md`, section 13.4); nothing of the game is read for it.

- `inactive_on`, under each line of the trade list: `import` or `export`, the column whose side its route's standing still is laid to
  (`trade.md`, section 13) - in the original's window the marker is put beside that column.
- A slider's limit is marked on its bar (`CGuiScrollbar.Mark`) beside the `limit` icon's place.
- `amount`, under each good of a trade's line (`production_trade_goods`): how much of it a day, to two places, which the original
  says in the icon's tooltip alone.

## 10. A theatre's needs in a window

*Ours*, where a mod declares it: `openhoi_theatre_needs` (`CTheatreNeedsWindow`), which `build` on a line of `ai_need_queue` opens in
place of ordering at once. A long list of needs does not fit its line, and the order cannot be taken back in one press.

| element | |
| --- | --- |
| `title` | the headquarters' name |
| `needs` | a line `openhoi_theatre_need` for each type wanted, in the database's order: `counter_type`, `name`, `count` |
| `build` | orders it all, as the line's own button does without the window, and shuts it; off with nothing wanted |
| `close` | shuts it |

It is filled again as the needs change while it is up. BlackICE declares it in `interface/openhoi/theatreneeds.gui`.

**A page's opener in the screen**: where the declared `country_production` places the window a native page names as its `opener`, the
opener is a part of the screen's window (`CNativePages`): under what the screen puts over itself, and gone with it. Elsewhere it stands over
the screen and is put away while a window of the screen's own is up, as before.

## What is not established, in one place

1. **Little was seen running.** One thing was confirmed: a
   falling resource is a red number with no minus sign. The rest is from the bytes.
2. **What the buttons do**: the theatre buttons - and the five on a line
   of the build queue. The building, convoy and escort buttons are read (`buildinglines.md`,
   `convoylines.md`), and the checkbox (`frontend.md`, section 4.4). The four that order units are
   read (`builders.md`).
3. ~~**The lines of three of the four lists.**~~ Read since: the trade list's, the convoy list's and the AI's needs
   (section 6). The build queue's are read (section 6), all
   but how its date is written; **none of it has been looked at beside the running game**.
4. ~~**`slider_automation_setting`** and its arrows.~~ Read and built (`frontend.md`, section 4.4).
5. ~~**The trade list and the convoy list**, whose builders were found and not read.~~ Read and built (`trade.md`,
   `convoywindows.md`).
6. **The tooltips of the trade and convoy lists' lines**, and of the builder windows, which the
   screen asks first (section 8).

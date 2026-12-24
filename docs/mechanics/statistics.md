# The Statistics screen

*Spec for `ledger`, behind the top bar's Statistics button: `reversing/findings/FINDINGS-topscreens.md`, section B, and for the pies `reversing/findings/FINDINGS-ledgerpies.md`. Read out of the original, tried with `--click`, and it has not been reviewed in play. The file's elements are `interface/hoi3ledger.gui` and `tfh/interface/hoi3ledgericons.gui`.*

`Interface/Ledger` (`CLedgerPages`, `CLedgerPage`, `CLedgerColumn`, `CLedgerRow`, `CLedgerCell`, `CLedgerPie`, `CLedgerSlice`, `CLedgerPieShape`, `CLedgerPieFan`, `CLedgerPiePlacement`), `src/Screens/CLedgerView`, `CLedgerPieChart`.

## 1. Opening and closing

The top bar's button toggles it, and it and a country screen shut each other. **It pauses a game while it is up** and leaves it as it found it (*single player only* in the original; there is nothing else here). `close_button` and Escape shut it. It opens on the page it was last left on. The picture behind it is the country's own where the install has one.

**The map under it stays where it is** (the user's word: "the map scrolls while it is up"): the screen is one of the main windows the map's arrows, wheel and edges are held for, as the menu and the country screens are (`map.md`, section 8). Until then it was left off that list, and nothing held the three while it was up. *Ours* for how; what the original does with the map's own scrolling under a window was not read. Not seen in a run: a run driven by a script has the edges off, and its key presses moved the map in neither build.

## 2. Pages

26, from nought, written one higher in `page_number`. `next_button` (Right) and `previous_button` (Left) go round. `ledger_overview` is page 0, `ledger_economy` 6, `ledger_misc` 12, `ledger_military` 13. `ledger_overlay` is hidden on the four pages of pies. **The graph section is dead in the original**: `graph_background` and `no_graph_data` are hidden and nothing shows them; `checkbox_autosend` and `textbox_autosend` too. Each page is made from the world when it is shown.

| page | what |
| --- | --- |
| 0 | every country with land: faction and victory points held |
| 1 | every province with points: holder, and its points under the holder's faction or Neutral |
| 2, 3, 4 | the player, its allies and its puppets: brigades of each buildable type of the kind |
| 5 | every ship sunk, and what sank it: the ship or the wing, by its own number and not its fleet's, while it is in the game or among the ships sunk itself (`CLedgerPages.Sinkers`; `sunk_by` in the save). Until 2026-12-24 it was looked for among the fleets' numbers, and the three columns were always empty: a slip of ours, not the original's - its save gives the sinking ship's own number, by which its brigade card counts what a ship has sunk (`brigadecard.md`). That it looks among the ships sunk too is *inferred*, from its trigger `total_sunk_by_us` (`triggers.md`) |
| 6, 7 | the provinces held: resources, men and leadership; each building's level |
| 8 | a row for each of the country's goods pools |
| 9, 10 | a province for each strategic resource, the holder's flag under the resource: the first nine, then the rest |
| 11 | every convoy |
| 12 | each minister in each post open to them |
| 13, 14, 15 | the player's brigades, ships and wings, with the chain above each |
| 16, 17, 18 | the same with each figure of its type |
| 19, 20, 21 | the player's land, sea and air leaders in service; a click selects the leader's unit and shuts the screen |
| 22 | four pies of the player's units by land, air and sea: numbers, supplies, fuel, what reinforcement needs |
| 23, 24, 25 | the same by type, for land, air and sea |

The number the screen shows is one higher: its "23" is page 22.

Page 8's `LEDGER_USED_INDUSTRY` ("Used by Industry") is **what a day of the country's IC would cost in resources** - its IC before the shortage cap and lend-lease times 1 metal, 2 energy and 0.5 rare materials, a need and not a use (`ic.md`, section 4) - and `LEDGER_USED_TROOPS` ("Usage") beside it is everything that left the stockpile, industry's metal, energy and rare materials among it. `confirmed` (`reversing/findings/FINDINGS-supplypass.md`, section 11; `FINDINGS-uinumbers2.md`, section 2). Built and looked at with `--click` through the top bar's button: Germany's first screen at 1936 has 201.0, 402.0 and 100.5 there, beside a usage of 121.2, 242.4 and 60.6.

*Ours*: the original's page 12 and the rest of the politicians' columns are as read. Page 0's points off the map (`Offmap VP`), and of page 8 what is paid and owed in debts, are kept in no pool here and read nought; what passes between puppets and overlord is kept since tribute was built (`stockpile.md`, section 7; `CCountry.TributeReceived` and `TributeSent`, which the top bar reads), and page 8's two rows show it - `LEDGER_PUPPET_FROM` the day's tribute received, `LEDGER_PUPPET_TO` the day's sent, below nought as it is held, the original's two pools (`reversing/findings/FINDINGS-topscreens.md`, page 8); the `Order` column of the unit pages and a brigade's model on the figures pages are left empty, how the original writes them not having been read.

## 3. Tables

Rows start in the order of their names, compared as bytes. A left click on a header, its icon included, sorts by that column, again the other way, and each page keeps its own; `equal` cells keep the order they stood in. A cell compares as a whole number, a figure or text, in that order. A figure is written to one place and a share as a whole percent.

A header is its icon where it has one, and `TableHeaderText` after the icon, as wide as the column; cells are `TableItemText` as wide as the column, cut with three dots. The table starts at (66, 139) in the window: `ledger_UL` from the middle of the screen. The header's row stands at nought and the rows at 35, 30 apart, sixteen of them. `standardlistbox_slider` stands at (1033, 167); a bar that runs up and down has its greatest value at the top. The wheel over the window moves the rows and goes no further.

**Each page's columns are its own, figures in the original's code** (`CLedgerColumns`), some overlapping and some leaving gaps, kept as they are. Only page 0 asks the files, for `ledger_nat_stat<i>` and the two default widths. *Measured* no more: `ledger_columns.dds`'s bands agree with the rows.

**The strategic resources' pages**: a column is a resource, in its file's order, with its icon and name, each 996 / n wide and stopping 12 short. **Row r is the r-th province of each column's resource**: a flag in text and the province's name; the rows are in province order and the page sets no sort. Its tooltip gives the holder, its faction in brackets - green for the player's own, red for another, white when the player has none - and the province.

The tooltips of the column icons and of the cells (`BUILD_*_IRO`, `BUILD_*_DRO`) are not built; the other cells say nothing.

## 4. Pies

Read whole (`reversing/findings/FINDINGS-ledgerpies.md`); until then the place, the size, the angles, the labels and the colours by type were guesses, and wrong. Everything here is hardcoded [exe] but the positions, the two text types and the words, which are the files' [install].

**Where a pie stands** (`CLedgerPiePlacement`). Four pies, each from one position, `pie_one_offset` to `pie_four_offset`, and one size for all, **`pie_LR` less `pie_UL`** - 70 by 70 in the shipped file. A pie's point is **the screen's middle less its offset**, each half a whole number: so the first, (220, 180), is up and left of the middle and the fourth, (-120, -60), down and right. **The circle hangs under that point by its size down**: its middle is (x, y + size.y) and its radii are the size - 70, so 140 across. From the same point:

| what | where | without the position |
| --- | --- | --- |
| `pie_heading` | the point + `pie_header_offset` | the point + (-70, -170) |
| a slice's `pie_text` | (x + `pie_text_offset`.x - size.x, y + `pie_text_offset`.y + run) | (x - size.x + 30, y + run - 140) |
| its colour, from | (x + `pie_line_offset`.x - size.x, y + `pie_line_offset_two`.y + run) | (x - size.x + 10, y + run - 132) |
| its colour, to | (x + `pie_line_offset_two`.x - size.x, y + `pie_line_offset_two`.y + run) | (x - size.x + 15, y + run - 132) |

`run` is the heights of the labels before, each `pie_text`'s `maxHeight`, 16 (`likely`: the original adds a figure of the text box that the file's 16 and a screenshot's 16 both fit). The colour is **a line ten wide between the two points** - with the shipped positions a block 4 by 10 left of each label, its top the label's - and not a line from a slice to its label; nothing joins the two. A label is in its type's own colour, black. With no slices at all a pie is its heading and the window `no_pie_data_window` at the point.

*Ours*: the screen's middle is asked of the window - the view's middle less where the window stands, in the window's own units - so that the pies keep their place under the interface's scale.

**How a pie is drawn** (`CLedgerPieShape`, `CLedgerPieChart`). **A hundred wedges of a hundredth of the round each, begun at three o'clock and going against the clock.** A slice is a whole number of hundredths and takes that many wedges, after the slice before; one below 1 is not drawn. **A slice's percent is its figure over the pie's total times a hundred, cut off and not rounded**, so the slices rarely add to a hundred and **what is left is not drawn - a gap under the three o'clock line**. A total of nought gives no percent at all and nothing is drawn. (The politics screen's popularity chart is the same object in the original, drawn the same way.)

**Page 22.** Every pie's slices are land, air and naval, in red (1, 0, 0), green (0, 1, 0) and blue (0, 0, 1), each labelled `name - figure word` with the name `LEDGER_LAND`, `LEDGER_AIR` or `LEDGER_NAVAL`:

| pie | heading | figure | word |
| --- | --- | --- | --- |
| 1 | `LEDGER_UNIT_SPLIT` | the brigades, ships and wings of the kind, by each one's own kind | `LEDGER_BRIGADE_TITLE`, `AIRWINGS`, `LEDGER_SHIP_TITLE` |
| 2 | `LEDGER_SUPPLY_CONSUMPTION` | what the units of the kind use of supplies, asked of each unit (`CUnitSupply.SupplyConsumption`) | `LE_SUPPLIES` |
| 3 | `LEDGER_FUEL_CONSUMPTION` | of fuel (`FuelConsumption`), whether or not it burns any today | `LE_FUEL` |
| 4 | `LEDGER_UNIT_REINFORCE_NEED` | what the brigades' reinforcement needs | `IC_MOD_TECH`, "IC" |

A count is written as it is, the others with no decimals, rounded. **Pies 1 to 3 always have their three slices**, a kind with nothing among them ("Air - 0 Air Units"); **pie 4 has its three only where the three needs added are above 0.1**, and none otherwise. *Checked*: Germany's first screen at 1936 gives 144 brigades, 11 air units and 17 ships; 66, 6 and 19 supply units; 20, 9 and 34 fuel units; and no data for the fourth - figure for figure the user's screenshot of the original on that screen (2026-12-05).

**Pages 23 to 25.** A slice for **each type the player has a brigade of, in the database's order**, in pies 1 to 3; in pie 4 only where all the need added is above 0.1, every type or none. The label is `the type's name - figure word`, the words page 22's. **What a type uses is each brigade's own figure, as its card shows it** (`CUnitSupply.SubUnitSupply`, `SubUnitFuel`), and not a share of its unit's - so a page's fuel goes with strength where page 22's does not, the original's. **The colours are the original's list of sixteen**, the k-th type met taking the k-th and the seventeenth the first again: white, red, yellow, cyan, orange (1, 0.6, 0), magenta, (1, 1, 0.5), (0, 1, 0.5), (0.5, 0.5, 1), (1, 0, 0.5), (0.2, 0.2, 1), (1, 0, 0.2), (1, 0.2, 0.2), (0.6, 0, 0.2), (0, 0.5, 0.5) and (1, 0, 0.2) again. With no brigade of the kind all four pies have no slices.

*Ours*: **what a brigade's reinforcement needs** is here the reinforcement pass's own price for it in IC a day with men enough (`CReinforcement.DailyCost`: nought for a unit told not to reinforce and a brigade that may not be, `upkeep.md`, section 4). The original's is a routine only its ledger calls, of the same makings - the unit's switch, whether the brigade may be reinforced, its type's costs, its strength, its base's crowding - which was **not read through**; that the two give one figure is not established. At first it was the strength a brigade lacked of its type's full strength, which gave Germany's reserves a need of 1655 where the original shows none.

Not built: whether a slice has a tooltip - the original's pie can say which slice the pointer is in, and who asks was not read.

### What looks wrong and is built so

- **In pies 2, 3 and 4 of page 22 the air's figure stands under the navy's name and the navy's under the air's.** The first pie is right. The original adds what is used by the unit's kind in the order land, naval, air and what is needed by the brigade's in the order land, air, the rest, and then writes the second sum of each under `LEDGER_AIR` in green and the third under `LEDGER_NAVAL` in blue. So Germany's "Air - 6 Supply Units" is its 17 ships' and "Naval - 19 Supply Units" its 11 wings'. **An enhanced game's fix `shown_figures`** (the user's word; `docs/enhanced.md`, *Interface*) writes each under its own name and in its own colour - "Air - 19 Supply Units" in green, "Naval - 6 Supply Units" in blue; a faithful game and an enhanced one that goes without the fix keep the original's. `LedgerTests` has both arms.
- **A pie's slices do not fill the round**, each being cut to a whole percent: up to as many hundredths as it has slices, less one, are a gap.
- **The first type on a page by type is white**, and the twelfth and the sixteenth are one colour.
- **A legend longer than about eleven lines runs into the heading of the pie under it**: the pies are 240 apart and a label is 16 high. BlackICE has that many land types.
- **A colour's two ends are both at `pie_line_offset_two`'s height**; `pie_line_offset`'s is read and not used.

*Ours*, in a mod that declares the window with a `table` called `openhoi_ledger_table` ([`uilanguage.md`](uilanguage.md), section 10.2; `CLedgerPagesView`): the screen makes none of its own nodes for the pages. It gives the table the page's columns and rows, puts a window `openhoi_ledger_pie` for each pie at the place `openhoi_ledger_pies` (`heading`, `pie`, the list `legend` of `openhoi_ledger_slice` rows with `label` and `share`) and an index of every page at the place `openhoi_ledger_pages` (`openhoi_ledger_page` rows, a key `page` and a text `title`, each group begun by an `openhoi_ledger_group`), and publishes the facts `page`, `page_count`, `page_title`, `page_kind` (`table`, `pies`) and `rows`; a page's row `number` and `chosen`; a group's `group` (`overview`, `economy`, `misc`, `military`, `charts`); a pie's `slices` and `pointed`, the share of the slice under the pointer; a slice's `slice`, counted from one, and `pointed`. These windows are the mod's own (`interface/openhoi/`). What each key does is unchanged; a table scrolls by the pixel, and its columns stand by what they hold and not at the file's spans.

By the user's review (2026-12-24) such a window is also told, and shows, what the original's does not:

- **A column that is empty in every row is left out** - the units' `Order`, a brigade's model, which nobody has read - and, on the pages that count kinds (2, 3, 4 and 7: `CLedgerPages.CountsKinds`), a kind of which there
  is none in any row: BlackICE has some 150 kinds of brigade and 60 of building. The total stays.
- **A page is shown sorted by the names it is made in the order of** (`CLedgerPages.OrderedBy`), so the first press of that head turns it round; any other sorts words from their beginning and figures from the
  greatest. Rows with nothing in the column they are sorted by - ships the AI never named, countries in no faction - stand last, whichever way it goes.
- **A pie's slices are its figures' true shares** (`CLedgerSlice.Share`, `CGuiIcon.SetShares`) and not the original's whole percents cut off, so the ring is whole; a figure or a share that would read nought is
  written `<0.1`, a small one to one place. Its facts: a pie's `pie` (`units`, `supplies`, `fuel`, `reinforcement`), which the mod heads in its own words; a slice's `name` and `figure`.
- **A ship sunk whose sinker the game has forgotten** has `OPENHOI_LED_NOT_KNOWN` in the sinker's place and dashes for its type and its country; an empty cell said nothing. The two pages of the strategic
  resources are lists of provinces side by side, and their first column is written as the others.
- **The mod's words**: a page's title `OPENHOI_LED_PAGE_<its number from one>`; `OPENHOI_LED_TIP_<key>` in the tooltip of the column whose head has that localisation key, and of a pool of goods on page 8;
  `OPENHOI_LED_SORT_TIP` under every head's.
- **The groups as tabs**: a window `openhoi_ledger_tab` (a key `group`; facts `group`, `chosen`) for each at the place `openhoi_ledger_tabs`, turning to its first page, and a page's row told `open`, whether it is of the group
  shown: BlackICE's compact has the tabs over one line of pages, and the table the whole width.

## 5. What is saved

Only `nation_size_statistics` is ever filled in the original, yearly, and nothing reads it; `income_statistics` and `inflation_statistics` stay empty (`reversing/findings/FINDINGS-topscreens.md`, B.6 and B.7). **The graphs it would feed are dead in the original**: the file's graph section is hidden and never drawn, so nothing here draws one either.

**Kept for the save** (`CNationSize`, `CStatisticsSeries`): as each year begins, for the null country `---` and then every country in `common/countries.txt`'s order, the provinces it owns are added to its line with the year - a line made at the end for one that has none - so a 1936 start's lines begin at 1937. A save writes the three blocks after the wars, every time: the two the original never fills empty, and each line of the nation size as a `ledger_data` block of its figures (`ledger_data_y`), its years (`ledger_data_x`) and its `name`, read back whole; one of the empty two that holds anything is reported. A save of the original's four years in - the Irish watch at 23 May 1940 (`docs/savecheck.md`, *The games the checks were run on*) - comes back with all three blocks the same, as any save's should. Where the yearly pass stands beside the day's and the month's was not established. Hardcoded [exe].

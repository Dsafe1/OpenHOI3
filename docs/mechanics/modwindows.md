# Windows a mod defines

**Ours**: an enhanced game's only (`docs/enhanced.md`, *The shape*), and the way BlackICE's utility comes to this
engine (`docs/blackice.md`, step 6). Nothing of it is in the original. Built as far as the window, pages
that read, and the first page that changes the game, by an order (section 6.1).

**They are drawn with Dear ImGui**, by a page's own Lua - the user's decision, on seeing the first
shape of this, pages laid out in the original's `.gui` elements: "I don't really like the way it looks. Maybe instead
of trying to make use of the existing gui framework, we use imgui as a base for the modded ones." That shape lasted
half a day and is gone. What stays of the rules given for it, all the user's:

- **Every word is the localisation's**; the engine words nothing. A page's Lua asks for each text.
- **Nothing registers the pages in one file**, which a submod would have to overwrite: a page is there by its file
  being there.

What a mod declares in `.gui` files for this engine - the game options' rows (`gameoptions.md`, section 5) - is for
what stands inside the game's own windows. A page of a mod's own is Lua and its texts, and no `.gui`.

## 1. A page is one file, and its texts

| | where |
| --- | --- |
| the page | a `.lua` file of the mod's `script/openhoi/windows/`, or of a folder below it |
| its texts | a `.csv` of the mod's `localisation/openhoi/` |

Both folders are read in an enhanced game alone, and the original opens neither: its listing of `localisation`
takes one folder and drops directories, and it does not list `script` at all
(`reversing/findings/FINDINGS-guifolders.md`).

**A page's text is in the game's character set**, its tables' and its Lua's alike: held a character a byte, and in
a Chinese game read as GBK where it is drawn (`CImGuiCanvas`; `interface.md`, section 6, *Text of another character
set*). A page's Lua is saved as UTF-8, and each file is made the game's character set as it is read - GBK in a
Chinese game, Windows-1252 in any other - unless its mod's own `common/openhoi_enhanced.txt` says
`lua_encoding = "game"`, when it is written in that set already and run as its bytes. What a page reads back from a
widget - an input's value - is left as the page holds it.

**The engine lists `script/openhoi/windows/*.lua` over every layer** (`CLuaWindows`), each name once, from its
frontmost layer, as every listing of a folder goes. So a submod adds a page by adding its file, and replaces one by
shipping a file of the same name.

**And the folders below it, however deep** - the user's, for a mod to keep its pages in order by
("either add a prefix to the LUA files to group them by page, or enable the use of subfolders"): each folder listed
the same way, a folder's own files before its subfolders' (`CDirectorySettings.ListFilesRecursive`). **A folder
says nothing to the engine**: the tab a page stands under is its `group` and nothing else, so a mod may sort its
files a folder a tab, as BlackICE does, or any other way. A file is one page by its path below the pages' folder:
a submod replaces `country_info/conversion.lua` by a file at that path, and two folders may each hold a `flags.lua`.

## 2. The page's file

It is run once, as the pages are first asked for, as the body of a function - so what it declares `local` is its own
and is kept from frame to frame: a filter's text, a ticked box - and what it returns is the page:

    return {
        title = "OPENHOI_WIN_FLAGS",             -- the localisation key of its name, in its tab's list
        order = 20,                              -- its place in that list: lower first, then by the page's name
        group = "OPENHOI_WIN_GROUP_INSPECTOR",   -- the localisation key of the tab it stands under
        group_order = 40,                        -- where that tab stands among the tabs (section 5)
        Collect = function(player) ... end,
        Draw = function(data, player) ... end,
    }

- The file's path below the pages' folder, without `.lua`, is the page's name - `flags`, `country_info/conversion`:
  letters, digits, `-` and `_` in the file's name and in each folder's. A file named otherwise is reported and is no
  page.
- A file that does not parse, fails as it runs, returns no table or has no `Draw` is no page, and is reported with
  the Lua error, as every Lua error is.
- `player` is the tag of the country played on this machine, as text. `CCurrentGameState.GetPlayer()` answers the same
  country while a page gathers or an article is built. The game's own scripts are answered the first country played on
  every machine alike, since what they decide has to be the same on each.

**The pages run in the Lua state the screens have for themselves** - the one a dialog asks an AI's opinion in
(`docs/multiplayer.md`, section 12), with the install's scripts loaded and the classes the AI's scripts are given -
never the state the AI's ministers run in.

## 3. `Collect` reads the game, `Draw` draws

They are two because of when each runs.

- **`Collect(player)` reads the game** and answers whatever the page will show - any Lua value, kept for it. It is
  asked as the page opens and then **every two seconds** of real time while the page is open, and **never while the
  game's hours run beside the frame** (`tick.md`, section 2): a page opened then waits for them, undrawn.
- **`Draw(data, player)` draws the page** from what `Collect` last answered - `nil` where the page has none - with
  the widgets of section 4. It runs **every frame** the page is open, the frames the hours run in among them, as the
  library asks of a window that is to stay on screen. So it is **given no game to ask**: a class of the game's called
  there raises a Lua error. Anything of the game a page shows, its `Collect` has put into the data.

**A `Draw` that fails is said in its window**, the Lua error's text in the place of the page, and its Lua is not run
again until the page next gathers: one line in the log, not one a frame. A page that asks the game while it draws
fails so.

## 4. The widgets: `OpenHOI3.ImGui`

A page draws with a table of functions under the names Dear ImGui gives them, so that what is known of that library
carries over (`CLuaImGui`; `IModWindowCanvas` is the list). The window itself - its title bar, its close box, its
place and size, which the library remembers - is the engine's; a page draws what is inside.

| | |
| --- | --- |
| text | `Text`, `TextDisabled`, `TextWrapped`, `TextColored(r, g, b, a, text)` |
| layout | `Separator`, `SeparatorText(text)`, `SameLine`, `Spacing`, `NewLine`, `SetNextItemWidth(width)` |
| pressed, answering true or false | `Button`, `SmallButton`, `Selectable(label, selected)`, `CollapsingHeader` |
| a value, answering `changed, value` | `Checkbox(label, value)`, `InputText(label, text [, most])`, `InputInt(label, value)`, `SliderInt(label, value, least, most)`, `SliderFloat`, `Combo(label, choice, list)` - the choice counted from one |
| tables | `BeginTable(id, columns)`, `TableSetupColumn(label [, width])` - a width is the one the column begins at - `TableHeadersRow`, `TableNextRow`, `TableNextColumn`, `EndTable`. A table has 1 to 64 columns, a count outside that taken as the nearer, and a column set up past the count is not: the library stops the program on a table of none or of 512, and on a column too many |
| sorted tables | `BeginSortedTable(id, columns)` - a table whose headings are clicked to sort by them, an arrow on the one it is sorted by; set up, filled and ended as a table is. **It sorts nothing itself**: `TableSort()`, asked once the columns are set up, answers `column, largest_first` - the column counted from one, nought where nothing is sorted - and the page gives its rows in that order. `TableSetupColumn(label, width, sort)` takes a third value there, words in any order: `start` - the column the table is sorted by until a heading is clicked - `largest` - a first click puts the largest first, for a column of figures - `never` - its heading sorts nothing. Asked for, for the profiler page |
| panes | `BeginPanes(id, columns)` - columns side by side with a divider between them that the player drags, with no border, stripes or heading; set up, filled and ended as a table is, by `EndTable` |
| a picture | `ImageSize(path)`, answering `width, height` in the picture's own pixels and nought where there is none; `Image(path, width, height)` - the path below the install, a mod's own file by its folder (`tfh/mod/<mod>/gfx/...`) or a file of the game's found through the layers; decoded once and kept |
| keyboard and clipboard | `IsWindowFocused()` - the part being drawn, or one within it, was the last thing clicked; `IsKeyPressed(name)` by the library's name, `DownArrow`, `Home`; `SetScrollHereY([share])` - the item last drawn scrolled to that share of the height, its middle with none given; `SetClipboardText(text)` |
| tabs | `BeginTabBar(id)`, `BeginTabItem(label)`, `EndTabItem`, `EndTabBar` |
| a box of text | `InputTextMultiline(label, text [, width, height, read_only])`, answering `changed, text` - several lines, which may be selected and copied; read-only, a page's way of showing a long text |
| room | `GetContentRegionAvail()`, answering `width, height` - what is left to the right and below, for sharing out |
| parts | `BeginChild(id [, width, height])`, `EndChild`, `TreeNode`, `TreePop`, `PushID`, `PopID` |
| greyed | `BeginDisabled(disabled)`, `EndDisabled` - what stands between is greyed and takes no press where `disabled` is true; ended whatever was given |
| another colour | `PushStyleColor(element, r, g, b [, a])`, `PopStyleColor([count])` - one of the library's colours in another until popped, the element by the library's own name - `Text` for a label's or a `Selectable`'s words, `Button`, `FrameBg` - and the alpha opaque where none is given; `count` pops so many. Answers whether it was pushed: a name the library has not, or a number, pushes nothing, and its pop is an end with nothing open. Kept paired as the rest, so a colour pushed inside a child is popped before the child ends, which the library asks of a window's colours. Asked for by the OOB Browser, whose rows are red where a commander is missing |
| the item before | `IsItemHovered`, `IsItemActive` - held, or typed into - `IsItemDeactivatedAfterEdit` - let go of this frame, changed: a slider released - `SetTooltip(text)` |
| a number and a bar | `InputFloat(label, value [, decimals])`, answering `changed, value` - a box with no buttons beside it; `ProgressBar(share [, width, text])` - filled to a share of its width, the text over it |
| a tooltip of the page's own | `BeginTooltip()` ... `EndTooltip()` - what is drawn between them is the tooltip at the mouse, for more than `SetTooltip`'s one text: a coloured line, several. Left open, it is ended with the page's drawing |
| several lines | `PlotMany(id, series [, height, axes])`, answering the step under the mouse or nil - with `axes`, `{ x = , y = , from = , to = }`, the least and the most value stand left of the frame, `y` over it, and under it `from` and `to` at its ends with `x` between them; while the mouse is over the frame an upright line stands at the nearest step, which is what the call answers, for the page to say that step's values in a tooltip ("make the cursor show a tooltip with the values at that point"). every series `{ first = , colour = { r, g, b, a }, values = { } }` in one frame as wide as the room there is: across from the earliest `first` to the latest last step, so that a series beginning later stands where it belongs; up from the least value among them all to the most; each line in its own colour, a pixel and a half thick. Built for the Statistics page's "One plot" |
| a line | `PlotLines(label, values [, width, height, text])` - a line through a list of numbers, one after another at even steps across the width, between the lowest and the highest of them; the library's own, which says the value under the mouse. The list crosses into the engine as one text, a series being longer than a call takes arguments |
| a long list | `for first, last in ImGui.ListClipper(count [, height]) do for row = first, last do ... end end` - only the rows in view of a list of `count` rows of one height are drawn, the library's list clipper: the loop gives each run of rows to draw, counted from one, both drawn. A height of nought or none is measured on the first row. A loop left early is ended with the page's drawing. Under it `ListClipperBegin(count, height)` and `ListClipperStep()`, answering `more, first, last`. Built for the Logs page, whose list runs to tens of thousands of lines |
| scrolling | `GetScrollY()`, `GetScrollMaxY()` - how far the part being drawn is scrolled down and how far it can be, in pixels: at its foot where the two are equal, which is how a list that follows its newest line knows to go on following |

**A text is a text**: a percent sign in what a page gives `TextDisabled`, `TextWrapped`, `TextColored` or
`SetTooltip` is drawn as one. The library takes those four as a format in the C manner, and a page's "100%" lost its
sign and what stood behind it until the canvas doubled the sign for it (`CImGuiCanvas.Plain`).

As in the library, a `Begin...` answers whether what it begins is open - a table off screen, a tab not chosen - and
only an open one is filled and ended, but a child, which is ended whatever it answered.

**The engine keeps the pairing for the page.** The library forgives neither an `End` too many nor one too few, and a
page's Lua may fail half way through a table. So what a page began and did not end is ended for it when its drawing
is over, the last begun first; and an `End...` with nothing of its kind open is passed over, the page told so in its
window as a failed drawing is.

**More widgets are added as pages need them** - "lets not limit ourselves" (the user's). The list is a
choice, not the library's whole.

## 5. The one window: tabs, a list of pages, a page

**One window holds everything** - the user's: where BlackICE's overlay has a small main window that
switches others on and off, here "only … a single window. The tabs on this window are the ones from the original
main, and the pages from those windows should be listed vertically on the left side." Its first shape here, a menu of
tick boxes with a window to each page, lasted an afternoon.

The **Insert** key shows and hides it - the key the overlay had - until the player chooses another (section 6.4).
**Escape hides it** too (the user's word), as it shuts the Wiki (`wiki.md`, section 5, which has the
order): while the window has the keyboard - clicked last, nothing outside it since, the console and the chat shut -
and nothing of it uses the key - no box typed into, no popup, no element being picked (section 6.9), no key being
chosen (section 6.4) - Escape hides it and nothing behind it sees the key (`CModWindows._Input`); shown but not clicked
last, it is hidden by an Escape the game leaves - after a selection on the map lets go - instead of the in-game menu
opening, the Wiki first where that was focused later. It is titled by the key `OPENHOI_WINDOWS_MENU`, and
within it (`CModWindows`):

- **a tab along the top for each group of pages**, named by the group's key localised;
- **the tab's pages listed down its left side**, each by its title localised (its name where it has none), the one
  chosen marked;
- **the page chosen on the rest of the window**, drawn by its Lua.

**Nothing declares the tabs**: a tab is there because a page names it. Two pages whose `group` is the same key stand
under one tab; a page naming none stands under a tab named by `OPENHOI_WINDOWS_UNGROUPED`. So a submod's page joins a
tab, or brings a new one, by its file alone (`CModPageGroup`).

- **The tabs' order**: by the lowest `group_order` any of a tab's pages gives - one not given counts as nought -
  and then by key. BlackICE's follow its overlay's: Setup 10, Country Info 20, Game Info 30, Inspector 40, Stats 50,
  Options 60, Help 70, Debug 80.
- **A tab's pages**: by `order`, then by the page's name, its folders with it.
- **Each tab keeps the page chosen under it** while another tab is looked at, and while the window is hidden; a tab
  first looked at shows its first page.
- **Only the page looked at runs**: it alone gathers and draws. Chosen, it gathers before it is first drawn, and
  shown again after the window was hidden it gathers afresh.

## 6. What the engine gives a page

Under the global `OpenHOI3`, beside the `Files`, `Enhanced`, `Fixes` and `Log` every state has (`mods.md`, section 6),
once the pages are loaded.
**This list is the whole of it**, and `LuaGlobalTests` holds the same names: a member that comes or goes without that
list fails there. In the code each group is a part of its own in `lib/OpenHOI3.Lua/Global`, added in order in
`CLuaWindows`' constructor (`mods.md`, section 6, has how the global is put together).

- `OpenHOI3.ImGui` - section 4;
- `OpenHOI3.Gui` - what a native page fills its window with (`nativepages.md`, section 4);
- `OpenHOI3.Window` - the window's own settings, section 6.4;
- `OpenHOI3.Localise(key)` - the key's text, or the key where no table has it; it asks no game, so `Draw` may call it;
- `OpenHOI3.CountryFlags(tag)` - the names of the flags that country holds, sorted by name without case; a flag set
  and cleared again is not among them; empty for a tag that is no country's, and where no game is asked;
- `OpenHOI3.GlobalFlags()` - the same of the game's own flags;
- `OpenHOI3.CountryVariables(tag)` - that country's variables, each `{ name, value }`, sorted by name without case;
  one at nought is among them, and leaving it out is the page's;
- `OpenHOI3.CountryModifiers(tag)` - the modifiers it was given for a time (`add_country_modifier`), in the order
  given, each `{ name, expires, never }`: `expires` the hour it ends at as `year.month.day hour:00` unpadded, `never`
  true for one that does not end, which the original keeps as a date in year one;
- `OpenHOI3.LeaderDetails(id)` - where the running game has the leader of that number: nil for none, else
  `{ active, unit_name, province_id }` - whether he is in service, and the name of the unit he commands with the
  province it stands in, both nil where he commands none. The shape is the one BiceLib's read has on the original,
  so that the mod's data function asks whichever is there;
- `OpenHOI3.ProvinceDetails(id)` - a province's own figures, nil for a number the map has not: `id`, `supply_pool`
  and `fuel_pool` (what lies there), `oil`, `metal`, `energy`, `rares` (what it makes now), `manpower`,
  `leadership`, and `modifiers` with `local_ic`, `local_oil`, `local_energy`, `local_metal`, `local_rares`,
  `local_leadership` - its own modifier of the kinds `local_ic`, `local_crude_oil`, `local_energy`, `local_metal`,
  `local_rare_materials`, `local_leadership`. **All in thousandths**, which is the shape and the scale BiceLib's
  read has on the original and the mod's data divides. No test of what the country knows of the province, as on
  the original;
- `OpenHOI3.OrderOfBattle(tag)` - every unit of a country, each before what stands under it, as a list of
  `{ id, parent, branch, kind, name, province, leader, supply, fuel, supply_used, fuel_used, dug_in,
  combined_arms, cooldown, orders, regiments }`: `parent` the number of the unit over it and 0 for none; `branch`
  `land`, `air` or `naval`; `kind` its level in words; `leader` `{ name, skill, max_skill }` or nil; `supply` and
  `fuel` the shares it gets; `supply_used` and `fuel_used` what its own regiments use a day, as the game works it
  out; `combined_arms` a division's bonus as a share; `cooldown` the hours it may not attack; `orders` the words
  `priority`, `reinforcing`, `upgrading` that apply; `regiments` each `{ name, type, strength, organisation }`. A
  name's colour escapes are taken out. **A whole order of battle is thousands of small reads**: a page asks for it
  on a button and when the country is another, not every two seconds. No test of what the player knows of it
  either;
- `OpenHOI3.CombatTally(tag, from_day, to_day)` and `OpenHOI3.LastCombats(tag, count)` - a country's finished
  battles counted over days, by kind, and its last ones, from the record an enhanced game keeps
  (`combatreports.md`, section 4);
- `OpenHOI3.Today()`, `OpenHOI3.DayNumber(year, month, day)` and `OpenHOI3.DateOf(day_number)` - the game's date,
  and a date as its day's number and back (`combatreports.md`, section 4); the last two ask no game;
- `OpenHOI3.Refresh()` - section 6.2;
- `OpenHOI3.Conversion(tag)` - a country's two conversions (`ic.md`, section 4.1), or nil for no country or no game:
  `played`, `oil_rate`, `energy_cap`, `energy_floor`, `crude_cap`, what it holds as `energy`, `crude_oil` and
  `fuel`, and `energy_conversion` and `crude_oil_conversion`, each `{ own, per_day, keep, target }` - figures in a
  stockpile's units;
- `OpenHOI3.OffmapIc(tag)` - a country's off-map IC in whole IC, as the day's IC last made it (`ic.md`, section 3);
  nought in a game without the fix `offmap_ic`, nil for no country or no game;
- `OpenHOI3.Trickleback(tag)` - the share of a country's casualties that returns to its manpower, as a fraction:
  its modifier's and its technologies' `casualty_trickleback` together, held at nought, which is what a battle
  applies; nil for no country or no game;
- `OpenHOI3.SetConversion(tag, which, own, per_day, keep, target)` - **an order**, section 6.1: `which` is `energy`
  or `crude_oil`. Answers whether it was understood;
- `OpenHOI3.SliderAutomation(tag)` - a player's slider automation (`frontend.md`, section 4.4) as `{ level, delegated }`: the level, 0
  Manual Control to 3 Prioritize Reinforcement, and whether the AI runs his whole production; nil for a country nobody plays or no game;
- `OpenHOI3.SetSliderAutomation(tag, level)` - **an order**, section 6.1: what the production screen's arrows do, a level above nought
  setting the sliders at once. Answers whether there is such a level;
- `OpenHOI3.Profile` - the engine's own timing, section 6.5;
- `OpenHOI3.Rules()`, `OpenHOI3.SetFix(name, on)` and `OpenHOI3.SetChoice(name, on)` - an enhanced game's fixes and
  its mod's choices, read and switched, section 6.6;
- `OpenHOI3.Seed()` and `OpenHOI3.Reseed([seed])` - the game's seed, read and given again, section 6.6.1;
- `OpenHOI3.Logs` - the program's log, section 6.7;
- `OpenHOI3.Wiki` - the Wiki opened at a page, section 6.8;
- `OpenHOI3.Interface` - the interface on screen: what is under the mouse, and an element's font changed, section 6.9;
- `OpenHOI3.Map` - the map's camera moved over a province, section 6.10;
- `OpenHOI3.Memory` - what the program holds, and a memory report written, section 6.11;
- `OpenHOI3.Sounds` - the sound effects: each one's volume read and set, and a sound tried, section 6.12;
- `OpenHOI3.Statistics` - an enhanced game's statistics record (`statisticsrecord.md`, section 7);
- `OpenHOI3.Playthrough` - an enhanced game's playthrough record (`playthrough.md`, section 6).

### 6.1 A page that changes the game

**A page changes nothing itself: it gives an order**, as a player does, and the order is a command of the game's.
An order asks no game, so a page gives it as it draws - on a button's press. What a page gave is kept
(`IModPages.TakePosted`), and the screen posts it when the page's drawing is over, through the one way into the game
from outside (`CSimulation.Post`): so it waits by itself where hours run beside the frame, goes to the host between
several machines, and is recorded and replayed like any order. A quarter of a second on the page gathers again, to
show what came of it.

A page holds what is typed until its own button sends it - BlackICE's conversion page has an Apply for each half -
so that half a number is never an order.

**The orders a page may give are the ones the engine names**, each a function under `OpenHOI3` that makes one
command: the conversion's is the first. A command a mod defines itself, its body an effect block
(`docs/enhanced.md`, *What mods build on*), is not built.

**And the original's own commands, posted the original's own way.** A mod's Lua that already changes the game by
`CCurrentGameState.Post(CSetVariableCommand(tag, name, value))` - every setter of BlackICE's data functions does -
may go on doing so from a page, **in its `Collect`**, where the game's classes answer: while a page gathers, what
the Lua posts is kept with the page's orders (`CAiScripts.CallInGame` with a place for it) and the screen posts it
as it posts the others. It does not go into the game's outbox from there - a page's Lua is the player's hand and
not a script of the game's - so it reaches the host between several machines and a recording like any order. So a
press that sets something is noted as the page draws and done as it next gathers, which it asks for at once
(section 6.2); BlackICE's `pagekit.lua` has that as `Kit.Ask`. **A page may so post for any country**, as on the
original, where nothing checks whose variable a machine sets: no rule for it is decided.

### 6.2 A page that shows what was just chosen

A page that lists things and shows the chosen one reads the chosen one's figures in `Collect`, the only place the
game may be asked - and `Collect` comes every two seconds. So **a page may ask, as it draws, to gather again at
once**: `OpenHOI3.Refresh()` (`IModPages.TakeRefresh`). The screen then gathers the page after that frame's drawing,
or as soon as the game may be read where hours run. The page notes the choice in a `local` of its own, asks, and
its `Collect` answers for what is noted; until the answer is for the choice now made, it draws a "loading" line.
What a press asks of the mod's own state that needs the game - BlackICE's Units page changing an assumed level -
goes the same way: noted while drawing, done in `Collect`.

### 6.3 What BlackICE's pages are made from

**The mod's own data functions run here unchanged.** BlackICE's overlay on the original keeps its data apart from
its drawing: `BiceLibGui.<Page>.<Function>` in the mod's Lua parses the mod's files and asks the game's Lua
classes, and the DLL only draws. `autoexec.lua` loads them in every Lua state, the screens' own among them, and on
2026-11-22 they answered here as they are - 343 traits, 1,175 technologies, 1,650 unit types, Germany's 2,016
leaders and 1,919 unit models. So a page of BlackICE's for this engine is a `Collect` that calls them and a `Draw`
in `OpenHOI3.ImGui`; `script/openhoi/pagekit.lua` holds what the pages share. Where a data function asks BiceLib
- where a leader stands - the mod's function asks the engine's read of the same shape here
(`OpenHOI3.LeaderDetails`), which is the one line of the data layer that knows which engine it is on.

### 6.4 The window's own settings: `OpenHOI3.Window`

The window the pages stand in is the engine's, and so are its settings; a page offers them to the player -
BlackICE's Utility Options - through `OpenHOI3.Window`, which answers while a page draws and asks no game:

- `Key()` - the name of the key that shows and hides the window, as the engine names keys: `Insert`, `F10`,
  `Page Up`. `CaptureKey()` makes the next key pressed that key, which nobody else then hears; Escape, or
  `CancelCapture()`, gives the choosing up; `Capturing()` says whether it is under way. **The key is asked for where
  the game's own keys are** (`CSession._UnhandledInput`), before them, so a key of the game's given to the window is
  the window's, and a letter typed into a box of the game's or of a page's still types.
- `Theme()`, `Themes()`, `SetTheme(name)` - its look: the three the drawing library has of its own, `dark`,
  `light` and `classic`, and **`army_green`**, olive panels and amber headings - the user's, on seeing
  the three: "Please also Army green theme", after the look of that name BlackICE's overlay has on the original.
  Its colours are this engine's own (`CModWindows.ArmyGreen`), made from the description "olive panels, amber
  headings" and the overlay's amber, 226,162,38, which BlackICE's own page on its features gives; BiceLib's colours
  were not read. The overlay's Grey is not here.
- `Scale()`, `SetScale(factor)` - the size of its text as a factor, held between 0.6 and 2.
- `ResetLayout()` - the window back where and as large as it first stood.

**The key and the look are the player's and are kept**, in `openhoi_settings.txt` with this engine's other
settings (`gameoptions.md`, section 5; keys `window_key`, the name in quotes, and `window_theme`), written as they
change; the game options' rows show neither and leave them as they are. **The text's size is not kept**, as the
overlay's was not. The layout the library keeps itself (section 7).

More reads come page by page (`docs/enhanced.md`, *What mods build on*: modifier totals, a province's figures, a
leader's state, the selection).

### 6.5 The engine's own timing: `OpenHOI3.Profile`

For a page that says where the engine's time goes - asked for: "a profiling page which details the
time taken for different parts of the engine". BlackICE's is Engine Profiler, under its Debug tab. Nothing like it
is in the original or in BiceLib.

- **`OpenHOI3.Profile.Read()`**, asked in `Collect`: **asking starts the timing** - the game keeps a profile
  (`CTickProfile`, the one `OpenHOI3.SaveCheck profile` has always set) from the first asking on, also while the
  page is closed - and answers, nil for no game:

  | | |
  | --- | --- |
  | `seconds` | how long the timing has run, in real seconds |
  | `hours`, `hour_ms`, `hour_most` | the hours that turned no day: how many, their milliseconds together, the longest |
  | `days`, `day_ms`, `day_most` | the same of the hours that turned a day |
  | `last` | the last 240 hours' milliseconds, the oldest first |
  | `steps` | every step, the longest first, each `{ name, ms, calls, part, parent }` |
  | `decisions` | the orders to take a decision by the decision, the longest in all first, each `{ name, orders, taken, ms, ask_ms, most_ms }` |
  | `engine` | what the program says of itself, by key |

- **`OpenHOI3.Profile.Reset()`** forgets what was counted and begins again; **`OpenHOI3.Profile.Stop()`** ends the
  timing. Both ask the game, so a page calls them in its `Collect`, a press noted while it draws.

**An hour** is one hour as the simulation runs it, the orders it drains with it (`CSimulation.RunOneHour`).

**A step** is one of the tick's, by the engine's own name for it - `Trade.CTradeAi.RunHourly`,
`CSupplyPass.RunDaily` - which a page shows as it is: it is the name a developer looks the code up by, and no word
for a player. **A part** (`part` true) is a piece of a step timed inside it, and `parent` names that step; it is
counted in its step as well. **Parts that run side by side on several threads - the unit AI's - add up to more
than their step**, which is the time that passed. **`the orders drained`** is a step of the simulation's own:
every order an hour runs but its tick - the players' and the AI's - each kind of order a part of it by its class's
name. What the steps do not come to is not timed: the events the clock raises for the screens, mostly.

**A decision's orders** - asked for: "an overview on the debug profiling page for the execute
decision command". The orders' part `CExecuteDecisionCommand` is one line for every decision any country takes, so
the same orders are kept a second time by the decision's name as the script has it (`CTickProfile.AddDecision`,
from the simulation's drain): `orders`, how many were drained; `taken`, how many of them were then taken - the
others refused, the decision's `potential` or `allow` no longer holding when the order ran; `ms`, their whole time,
which over all decisions is the part's; `ask_ms`, the piece of that spent asking whether the decision may be taken,
the rest being its effects; and `most_ms`, the longest single order. Whose order it was is not kept. **What the AI
spends choosing which decisions to take is not here**: that is a step of the tick's, timed among the steps.

**The program's figures**, each under a key the page words: from Godot's own monitors `fps`, `frame_ms` (a
frame's process time), `draw_calls`, `primitives`, `nodes` and `video_memory_mb`, and `memory_mb`, the whole
process's working set as the system counts it - given by the client (`CLuaWindows.EngineFigures`), so absent where
there is no screen - and from the runtime `managed_mb`, `collections`, `collections_full` and `threads`, the
processor's. **`memory_mb` was Godot's static memory monitor at first**, which counts only in a debug build:
it read nought in every export, which was noticed, and even in a debug build left out the C# heap.

**A profile is no part of a game**: it is not saved, not in the hash, and a game plays the same with one. It costs
two readings of a clock a step and an order, so it is left running once asked for.

Checked with `OpenHOI3.SaveCheck pages`, which draws a mod's page with no screen: on BlackICE's first three days
the page's steps come to all but a hair of the hours' time, 44% of it the orders drained and 36% the AI's
decisions among them. Not looked at on screen.

### 6.6 The game's rules: `OpenHOI3.Rules`, `OpenHOI3.SetFix` and `OpenHOI3.SetChoice`

For a page that switches the enhanced mode's fixes one by one in the game being played - asked for:
"a page to the debug section of the utility in which we can enable/disable each patch individually", and "Host
only." BlackICE's is Engine Fixes, under its Debug tab. Nothing like it is in the original or in BiceLib.

- **`OpenHOI3.Rules()`**, asked in `Collect`: nil with no game, else `enhanced`, whether the game is an enhanced
  one; `may_change`, whether this machine may switch a fix - an enhanced game's host, or whoever plays alone
  (`CLuaWindows.MayGiveHostOrders`, which the session sets); and `fixes`, every fix in the names' order as
  `{ name, on, at_load }`. `at_load` marks a fix that acts only as the files are read
  (`CFixes.IsReadWithTheFiles`): it cannot be switched, and its `on` is the folders' answer, which decided it,
  and not the game's own line - a save made without it still plays with it where the folders have it.
- **`OpenHOI3.SetFix(name, on)`** - **an order**, section 6.1: `CSetFixCommand`, which may be given while
  drawing. Answers whether it was taken: not for a name that is no fix, and not on a machine that may not change
  the rules. The command itself refuses the rest (`enhanced.md`, *What is built*).
- **The mod's choices beside them** ("Please add the page for it in the utility"): `OpenHOI3.Rules()`
  answers `choices` too, every choice in the names' order as `{ name, on }` - none acts as the files are read, so
  each can be switched - and **`OpenHOI3.SetChoice(name, on)`** is the order for one, `CSetChoiceCommand`, by the
  same terms as `SetFix`: given while drawing, the host's alone, false for a name that is no choice. BlackICE's
  page is Rule Choices, beside Engine Fixes.

A switched fix is seen at the page's next gathering. BlackICE's page shows a tick as asked until then, and says
what each fix does by a text of its localisation, `OPENHOI_FIX_` and the name in capitals.

Checked by `LuaPagesTests` - a page reading the rules, giving the order, the order run and seen at the next
gathering, and a machine that may not - and `MultiplayerJoinTests`: the order refused from a client, and written
for the wire and read back. `OpenHOI3.SaveCheck pages <install> engine/fixes mod="BlackICE GitHub"` draws the
page with no screen. And on 2026-11-27 in the client, on BlackICE's working copy with
`--screen=modwindows:fixes`: the page under Debug, 41 of 43 fixes on - the two the mod's file goes without - and,
with a line put into the page for the run and taken out again that gave the order for `air_defence_counts`, 42 of
43, the game paused. **No box was ticked by the mouse** - a scripted click does not reach the library's window
(section 8) - so the ticking is to be tried by hand, and so is what a client sees between two machines.

#### 6.6.1 The game's seed: `OpenHOI3.Seed` and `OpenHOI3.Reseed`

For testing by hand (the user's word: a colleague testing the balance found "the battles always play the
same"). A game's rolls follow from its seed and the order they are made in, and a save keeps both - which is what a
replay needs - so a battle played again from one save goes the same way every time. Nothing like it is in the
original or in BiceLib.

- **`OpenHOI3.Seed()`**, asked in `Collect`: nil with no game, else `seed`, the seed the game rolls from now, and
  `may_change`, whether this machine may seed it again - the host, or whoever plays alone
  (`CLuaWindows.MayGiveHostOrders`).
- **`OpenHOI3.Reseed([seed])`** - **an order**, section 6.1: `CReseedCommand`, which may be given while drawing,
  with the seed given - a whole number from 0 to 4294967295 - or one drawn at random over the whole range, from the
  program's own source. **Not from the clock**, as a new game's is: its ticks' two halves folded together change only
  in their low digits from one press to the next minutes later, so every seed of an afternoon began with the same
  figure (the user's, on the first build). Answers the seed ordered, or nil for a seed that is no such number and on a machine that may not
  give it. **The seed is chosen where the order is given and carried in it**, so every machine playing runs it with
  the same, and a recording keeps it and plays it back; the host's alone, an `IHostOrder`. Run, it seeds both of the
  game's generators again - the game's own and the AI's, which the AI's runs side by side and the scripts' draws come
  from (`CGameState.Seed`) - each from its first draw; a save made after holds the new seed and the draws since, and
  goes on from there. A command runs between hours, never inside a step of the AI's, so a recording's check that no
  step seeds a generator again (`CReplay`) is not crossed.

BlackICE's page is Random Seed, under its Debug tab after Rule Choices: the seed, a button that reseeds at random,
and a box for a seed to give again. Checked by `LuaPagesTests` - the seed read, a seed given, refused and drawn at
random, the order run and seen at the next gathering, a machine that may not - and `MultiplayerJoinTests`:
the order refused from a client, written for the wire and read back with its seed, and both generators after it
drawing as a new game's of that seed. `OpenHOI3.SaveCheck pages <install> engine/seed mod="BlackICE GitHub"` draws
the page with no screen: on 2026-12-15, BlackICE's checkout, 39 pages, the page between Rule Choices and Logs, "Seed:
1" - a tool's game's seed - the button and the box, no Lua error. **The button has not been pressed by the mouse**
(section 8): that is to be tried by hand.

### 6.7 The program's log: `OpenHOI3.Logs`

For a page that shows every log line - asked for: "a "logs" page to the debug imgui page which acts as a
sink for all logs, but include filtering options too". BlackICE's is Logs, under its Debug tab. Nothing like it is in
the original or in BiceLib.

- **`OpenHOI3.Logs.Read(after [, most])`** answers `{ first, last, lines }`: the number of the oldest line still kept,
  the number of the last line logged, and the lines after the number given, the oldest first - at most `most` of
  them where it is given - each `{ number, time, kind, text }`. `time` is `HH:MM:SS` on the clock of the machine;
  `kind` is `info`, `warning`, `error`, `problem` or `script`; `text` is the line as it was logged, and may run over
  several lines - an engine error with where it was raised.
- **It asks no game**, so a page reads it as it draws: `Read(last)` every frame costs only what is new.

**What the lines are**: everything `openhoi3.log` and `openhoi3_validation.log` are given, from the program's start
(`logs.md`, section 5) - kept in memory by `CLogLines`, the last 100,000 - and **the lines a script
sends through `OpenHOI3.Log(text)`**, of the kind `script`, which are in neither file: a mod's own debug output, sent
from any of its scripts and read here (`logs.md`, section 5). Characters outside Latin-1 come into the Lua as `?`, as
every text crosses into it.

Checked by `LuaPagesTests` - a page reading the lines, the oldest gone from a full ring, and the next frame given
only what is new - and `LogLinesTests`. `OpenHOI3.SaveCheck pages <install> engine/logs 0 GER mod="BlackICE GitHub"`
draws BlackICE's page with no screen, the tool's own reports as its lines. And on 2026-11-30 in the client, on
BlackICE's working copy with `--screen=modwindows:logs`: a new game's 32,091 lines - 56 plain, 4 warnings, 32,031
problems - the page opened at the newest line; and, with a filter put into the page for the run and taken out
again, `Stand-In` without `GARAMOND` and the problems switched off, 28 lines, matched without case. **Nothing was
typed by the keyboard or ticked by the mouse** - a scripted click does not reach the library's window (section 8).

### 6.8 The Wiki: `OpenHOI3.Wiki`

Every page here is a page of the Wiki's too, at `wiki://page/` and its name, drawn by the same Lua the same way
(`wiki.md`, section 6). `OpenHOI3.Wiki.Open(address)`, called as a page draws, shows the Wiki at a page of its own -
`wiki://leader/272`, `wiki://country/GER`, `wiki://battle/2206`, any address it knows.

### 6.9 The interface on screen: `OpenHOI3.Interface`

For a page that says which element of the interface is under the mouse and draws an element's text in another font -
asked for: "a page in the debug category of the utility to switch out the font used by a UI element,
and also make it show which UI element is under the cursor when that page is open". BlackICE's is UI Fonts, under
its Debug tab. Nothing like it is in the original.

**It reads the screen and not the game**, so every call is made as a page draws - also while hours run beside the
frame. The client answers (`CInterfaceInspector`, through `IInterfaceInspector`); in a tool with no screen
`UnderMouse()` is nil and the rest answer nothing.

- **`UnderMouse()`** - `{ held, elements }`: **every element shown whose box holds the mouse**, the furthest back
  first as drawn - by canvas layer, then a parent before what it holds and a later sibling over an earlier - each
  `{ id, name, kind, file, line, takes_mouse, shown, has_font, font, declared_font, text }`: `kind` the keyword
  it was declared with, `file` and `line` where; `takes_mouse` marks the one element a click goes to, Godot's own
  hovered control or what holds it; `has_font` an element that draws text in a font the page may change, `font`
  the one it draws in now and `declared_font` its file's; `text` what it shows, colour escapes and all, a line break
  as a space. **Not only the element that takes the mouse**: a text box lets the mouse through to the button under
  it and is still what the words on screen are. **`held`**: while the mouse is over a window of the drawing
  library the answer is the last one taken over the interface, its fonts and texts brought up to date - so that it
  does not follow the mouse across the interface on its way to the page.
- **`Element(id)`** - one of them by its number, nil once it is gone: its window closed or made again.
- **`Fonts()`** - every font the interface files declare, `{ name, true_type, file }`, by name without case: each
  `bitmapfont` entry with its file, each `font = { }` entry (`true_type`) with none - `CTrueTypeFont` keeps no file.
  A name a file uses with no entry, which the engine takes for a descriptor's (`interface.md`, section 6), is not
  among them; a name with both entries is the bitmap font's, as the engine finds it.
- **`SetFont(id, font, every)`** - the element's text in that font from now on, laid out again in it - with
  `every`, each element shown of the element's name, without case - answering how many changed, and nil for a font
  that could not be loaded. A text box of either kind and an edit box (its typing kept) are changed, and a button's
  words where it draws them; a button on a plain picture or with blank words draws none and is not changed, nor is
  anything else.
- **`Restore()`**, **`Changed()`** - every element changed and still there given its file's font back, answering
  how many; how many are changed now.
- **`Pick()`**, **`CancelPick()`**, **`Picking()`**, **`TakePicked()`** - **the next press of the left button on
  the interface picks** the element under it and presses nothing: neither it nor its release goes further
  (`CModWindows._Input`, which is asked first). A right press or Escape gives the picking up; a press on the window
  is the window's. `TakePicked()` answers the element picked, once. **What a pick takes of all under the mouse**:
  the frontmost with `has_font`, else the one that takes the mouse, else the frontmost - BlackICE's page marks the
  same one and names it at the mouse.

**The mouse is taken from the events**, the last of the mouse's that `CModWindows` saw, and not from the system:
a run a script drives clicks without moving the pointer, and in play the two agree. Godot's hovered control, behind
`takes_mouse`, is Godot's own and follows the system's pointer.

**A change of font is the screen's alone**, as a page's own look is: no order, no part of the game, not in the hash,
not saved, not sent to the other machines - and gone when the element is made again, which is why a page shows what
its file names beside what it draws in. A text box keeps its file's size and cuts what does not fit, as it would in
that font in its file: the top bar's date in `Garamond_40` shows the top of "0:00 1" in a box 32 high.

Checked by `LuaPagesTests` - a page reading what is under the mouse, the fonts and an element again, changing a font
and restoring it, a font no file declares, a pick taken once, held, and nothing to inspect - and in the
client, on BlackICE's working copy with `--screen=modwindows:uifonts` and a line put into the page for the run and
taken out again that started a pick: a scripted click at (150, 40) picked `DateText` (`textBoxType`, `topbar.gui`
line 463, `Arial14`) out of `menubar`, `topbar`, `topbar_bg`, `topbar_overlay`, `DateText` and `pause_bg` - the one
that takes the mouse - with 68 fonts declared; and with the line also changing what it picked to `Garamond_40`, the
date was drawn in it, set beside a control run without. **The page's own buttons and list were pressed by nobody**
- a scripted click does not reach the library's window (section 8) - so picking by the button, choosing a font,
Every element of this name and Restore all are to be tried by hand.

### 6.10 The map's camera: `OpenHOI3.Map`

`OpenHOI3.Map.CentreOn(province)`, called as a page draws, moves the map's camera over that province at the zoom it
has - what the unit panel's location button and the Wiki's "show on map" do (`CMapView.CentreOn`). Asked for by
BlackICE's OOB Browser, whose "Move to" moves the map to the unit chosen, as the overlay's does on the original.

- **It is the screen's alone**, as a change of font is (section 6.9): no order, nothing of the game's, not in the
  hash, not saved, not sent to the other machines. So it is not one of the orders of section 6.1, and it asks no
  game.
- **It is done in the frame's own turn**, once a frame, by the session (`IModPages.TakeMapCentre`) - **also while
  hours run beside the frame**, when the map moves its camera and nothing else (`tick.md`, section 2). A page in the
  Wiki's window asks the same way.
- **The last asked in a frame is the one done.** Nothing, a 0 or a number that is no province of the map's leaves
  the camera where it is: a unit being built stands in none, and a page may ask with its province as it is.
- **Nothing is selected and no window shuts**: the mod's window stays up over the map, as the overlay's did.

Checked by `LuaWikiTests` - a page's button asking, taken once, and an ask for no province taken as none.

### 6.11 The program's memory: `OpenHOI3.Memory`

For a page that shows what the program holds and has a memory report written - asked for: "a button in the debug
utility to manually dump a "memory map" and object counts". BlackICE's is Memory, under its Debug tab. Nothing like
it is in the original or in BiceLib.

- **`OpenHOI3.Memory.Read()`** answers the figures of the log's memory line (`logs.md`, section 6) by key, memory in
  megabytes:

  | | |
  | --- | --- |
  | `private_mb`, `resident_mb`, `peak_resident_mb` | the process's own memory, what of the process is in physical memory, and the most that ever was |
  | `managed_mb`, `managed_committed_mb` | the collector's heap, and what it holds from the system for it |
  | `collections`, `collections_full` | collections since the start, and those through the whole heap |
  | `video_mb`, `textures_mb`, `buffers_mb` | the video memory the engine counts, and the textures' and the buffers' part of it |
  | `objects`, `nodes`, `resources` | the engine's objects alive, and the nodes and the resources among them |

  The last six are the client's (`CMemoryLog.Figures`) and are absent where there is no screen - `SaveCheck pages`,
  a test. **The figures read are answered again for half a second** (`CLuaMemory.KeptMs`): a page reads them as it
  draws, a frame after a frame, and asking the system for the process's is a millisecond or more of each.
- **`OpenHOI3.Memory.Report()`** has a memory report written (`logs.md`, section 7) and answers its file's path, or
  nil where it could not be written - the log says why - or where there is no screen to write one.
- **`OpenHOI3.Memory.Objects()`** counts the engine's objects the program's code holds and answers the head of them,
  as a report's part "The most and the largest" has it (`logs.md`, section 7): `numerous`, the ten classes there are
  most objects of, the commonest first, each `{ name, count }`; and `largest`, the ten largest single objects whose
  size can be told - images, textures, meshes, Lua states - the largest first, each `{ name, mb, about }`, `about`
  true where the size is worked out from a size and a format and not counted. Nil where there is no screen, or where
  the engine's list of its objects cannot be read. **It walks every object held**, some tens of milliseconds of a
  game's, so a page asks on a press or once as it is first shown, not each time it draws.

**None of them asks a game**, so a page calls them as it draws: the figures move while the game is paused, which is
when a player watches them. None is an order (section 6.1): nothing of a game's is read or changed, on any machine.

A page made for an engine from before this asks `OpenHOI3.Memory ~= nil` first.

Checked by `LuaPagesTests` - a page reading the figures, a report's path and the two lists as it draws, each nil
where no screen gives it - and in the client: BlackICE's page on a new game as Germany, its thirteen figures and its
two lists shown. **Neither button was pressed on screen**: a scripted click does not reach a Dear ImGui window
(section 8). What the report's button calls is what `--memory-report` calls, which wrote its file, and what the
other calls is what the page calls as it is first shown.

### 6.12 The sound effects: `OpenHOI3.Sounds`

For a page that lets the player set how loud each sound effect is - asked for by a player whose battles were too loud late at
night. BlackICE's is Sound Volumes, under its Options tab. Nothing like it is in the original. What a volume does is in
`sound.md`, section 9.

- **`List()`** - every sound's name, in the order of `interface/sound.sfx`; empty in a tool, which has no sounds.
- **`Volume(name)`** - 0 to 100; 100 where the player has set none.
- **`SetVolume(name, percent)`** - from now on, held between 0 and 100 and heard at once by a sound that is playing. The
  engine keeps it with the player's settings, half a second after the last change, so a page calls it on every frame a slider
  is dragged. A name the file has not got is passed over.
- **`Play(name)`** - the sound, to hear it, answering whether it plays: not where its volume, the master volume or the
  effects volume is nought. **`Stop(name)`**, and **`Playing(name)`** - whatever started it.

**None of them asks a game** and none is an order (section 6.1), so a page calls them as it draws. A page made for an engine
from before this asks `OpenHOI3.Sounds ~= nil` first.

## 7. How it is drawn

- **The library** is Dear ImGui through ImGui.NET, drawn by the plugin "Dear ImGui for Godot", which is kept in
  `addons/imgui-godot` as it was released, its C#-only package - somebody else's code, to which this project's rules
  of style are not applied; `addons/imgui-godot/third-party.txt` says where each part is from. All of it is under
  the MIT licence, and their notices go with an export (`tools/build_engine.ps1`). The plugin's root is an autoload
  of `project.godot`.
- **The typeface is one of ours**, Liberation Sans at 16, as everything drawn is: the library's own default is a
  bitmap a dozen pixels high.
- **The windows are over everything** and scale with the canvas. The node that draws them is the session's own and
  is processed always (`CModWindows`) - not the HUD's, which is not processed while hours run.
- **What the player arranges** - where each window stands, its size - the library keeps in its own `imgui.ini`, in
  Godot's folder for this game's user data and nowhere in an install.

### The title bar

**Ours**, on the three windows the engine draws with the library: this one, the Wiki's (`wiki.md`, section 5) and the
AI debugger's (`docs/aidebug.md`, section 3). Asked for: "instead of that make it a more normal window,
with the usual minimize, fullscreen, close buttons" - tried on the debugger first, then, the same day, "add it to the
wiki and the mod window". The video export's two dialogs keep the library's own bar: they are as large as what they
hold.

The library's title bar, without its collapse arrow, and left of its close box two buttons drawn as that box is -
nothing while idle, a disc under the pointer, the sign in the text's colour. They have no words and no tooltip:

| | | |
| --- | --- | --- |
| **minimise**, a line at the foot | the title bar alone, where the window stood and as wide as it was; the bar still drags, and nothing of the window is drawn | pressed again - its sign then a square before another - or the bar double-clicked: what the window was before, where the bar stands now |
| **full screen**, a square | the window over the whole screen, square-cornered, neither moved nor sized, following the screen's size | pressed again - the same sign of two squares - or the bar double-clicked: where and as large as the player left it |
| **close**, the library's cross | shuts the window, as before | |

A double click on the bar of a window as the player left it fills the screen, as a desktop's does; the library's own
double click, which collapsed the window, is gone with its arrow. A window minimised from the whole screen goes back to
the whole screen, and its bar stands meanwhile where the window stood before it filled the screen.

**How it is made** (`CImGuiWindowFrame` in `src/Screens`, the three states and the place to go back to in
`CWindowFrame`, `OpenHOI3.Interface/Windows`, tested in `WindowFrameTests`):

- **The library has no way to add a button to its title bar.** The two are ordinary buttons of the window, placed over
  the bar with the window's clip widened to the bar for them (`PushClipRect`, which the library counts for the pointer
  too), and the cursor put back after: a press on one is the button's and starts no drag. *What is left of it*: the
  window's contents count as reaching to the buttons, so a double click on the resize grip, which fits a window to its
  contents, narrows it by a button's width at most and no further.
- **Minimised is our own state, not the library's collapse.** That one is bound to the library's double click on the
  bar, and with it switched off (`NoCollapse`, which also takes the arrow away) the library holds every window open. So
  the window is given its bar's height each frame - the library's least window height, and the rounding of its corners
  that adds to it, lowered for it: the bar alone is square - and its contents are not drawn. A window whose bar stands
  alone has no keyboard.
- **Full is given the screen's place and size every frame**, with `NoMove` and `NoResize`.
  - It is **not brought forward by a click** (`NoBringToFrontOnFocus`): any other window of the library's would
    vanish behind it for good. A window that stood behind it as it filled the screen puts itself in front once
    (`SetNextWindowFocus`) - the three on this bar, and the video export's dialogs (`CImGuiWindowFrame.KeepInFront`).
  - **One window at a time**: two over the whole screen would each hide the other for good, so as one fills the
    screen another that did goes back to its place, and in front there.
  - **The map does not scroll under it**: the pointer at the screen's edge is on the window - its scrollbar is there -
    and the map's edge scrolling and wheel are held while a window stood full in this frame or the last
    (`CImGuiWindowFrame.CoversScreen`, asked through `CMapView.WheelHeld`).
  - It covers the game's own interface, the top bar too: the game runs on under it, and its keys still reach the game.
- **The place kept is the one the player left the window at**, never the bar's or the screen's. This window's and
  the debugger's are the library's to keep, in `imgui.ini`: while one is minimised or full it is flagged
  `NoSavedSettings`, so the file's entry stays as last written. The Wiki keeps its own (`wiki.md`, section 5). **The
  state is not kept**: a game opens each window as the player left it, never minimised or full.
- **The layout put back** (`OpenHOI3.Window.ResetLayout()`, section 6.4) puts this window back as a window first,
  from its bar or the whole screen (`CWindowFrame.Reset`).

**Not decided, and so not built**: whether a full window leaves the game's top bar in sight; a key for it - F11 is
the screenshot's; whether the state is kept from one game to the next. Escape shuts a full window as it shuts the
window in any state (section 5; the user's word).

**Checked** in the client at 1760 by 990, the library's `imgui.ini` in a folder of the run's own
and made anew each run - the player's holds where he left each window. `WindowFrameTests` has each state's place and
size frame by frame, the place gone back to, a bar dragged and told once as a move, a full window minimised and back,
a layout put back, a place given while the window is full, and a state asked before the first frame. **The buttons
were pressed by `--click`** with a change to the library's code for these runs and not kept - its pointer given the
click script's point, as in the Wiki's checks (`wiki.md`, section 5):

- *This window*, BlackICE's working copy as Germany, `--screen=modwindows:flags`: the bar without its arrow and the
  three signs; its full-screen button and a double click on its bar each filled the screen; its minimise button left
  the bar.
- *With the Wiki*: the Wiki put over the whole screen and then clicked, this window stayed in front of it; then this
  window's full-screen button - this window over the screen, and the Wiki back at its place and in front.
- *The Wiki's* is in `wiki.md`, section 5, and *the debugger's*, the first tried, in `docs/aidebug.md`, section 7.

**Not tried**: the real pointer on the buttons; the map's edge scrolling held under a full window, a scripted run
having the edges off; the resize grip's double click; the layout put back from a full window; a video dialog open as
the Wiki fills the screen; and the place in the player's own `imgui.ini` after a game shut with a window full.

## 8. Checked

`LuaPagesTests`, with a canvas that writes down what it is asked: the pages of a folder in the menu's order, a page
in a subfolder named by its path (`--screen=modwindows:` takes that name or the file's alone), a file
that fails, a page gathering with the game and drawing without it, a widget's `changed, value`, what a page left open
ended for it, a failed drawing said in the window until the page gathers again, and a page that asks the game while
it draws. And with BlackICE's working copy played from a linked stand-in install: a window of the library
drawn in the client and in an export; and with `--screen=modwindows:flags` the window on BlackICE's first page, Active
Flags - Germany's tag, a filter box and a table of its three flags after thirty days.

**The mouse and the keyboard were tried by the user by hand**, in an export, in the first shape - a menu of tick boxes, a window to a page: a page ticked on the menu and
shut by its close box, the filter typed into, a window dragged and resized, a click on a window kept from the map
beneath, and no shortcut of the game's set off by typing - all as they should be. **One thing was not, and is
mended**: an edit box of the game's that has the keyboard - a unit being renamed - took the keys typed into a box of
a page as well, the original's rule being that an edit box keeps the keyboard until another is given it
(`interface.md`, section 8), and a page's box being no such other. So while a box of a page's is typed into
(`CModWindows.IsTyping`, the library's own word for it) the game's edit box takes no key (`CGuiContext.TypingElsewhere`),
and the arrow keys, which the map asks of the keyboard each frame, do not scroll it. Not tried again since.

**The conversion page**: `LuaPagesTests` has a page read a country's conversions and give an order as it
draws, the order then run; and with `--screen=modwindows:conversion` BlackICE's page was drawn under Country Info,
Germany's rate -0.90 and the line that says the conversion is shut. **Its Apply buttons were pressed by nobody
yet** - a scripted click does not reliably reach a widget of the library.

**The Inspector's and Game Info's pages**: `LuaPagesTests` has a page read a country's variables and
given modifiers, ask to gather again, and draw a box of text. With `--screen=modwindows:<page>`, BlackICE's Traits,
Modifiers, Techs, Generals, Units and Unit Models were drawn with the mod's own data, each also with a row chosen
by a line put into the page for the run and taken out again - a trait's effects and triggers, a technology at its
level, a leader's definition, a unit's figures and model string, a model's required levels. Active Variables and
Active Event Modifiers were drawn on a new game's first hour, where Germany has neither; their rows are the test's
alone. **No list was clicked in a run**: choosing a row, the level buttons and the filters are to be tried by hand.

**The mouse held on the window reached the game's windows beneath it** - the user's: dragging the
utility window dragged the event or message window under it too. A moveable window of the game's is dragged from
its `_Input`, and so are a list's wheel and others; the library's own layer takes its input after all of them, being
an autoload, so its "handled" came too late. Mended the same day: `CModWindows` keeps itself the last child of the
session - the first asked for input - and while the library wants the mouse it hands a mouse event to the library
itself and lets nobody else have it. **Not tried by hand since.** And with it, the same day, what the first pages
lacked beside the overlay's: the divider dragged between two panes, the arrow keys, Home and End in a list - the map
not scrolling while the window was the last thing clicked (`CModWindows.HasKeyboard`) - a picture, the clipboard and
where a leader is. Drawn in a run: the panes, the Unit Models page's sprite - 192 by 104, "Country specific (exact
level)" - and von Rundstedt in Berlin with Heeresgruppe Süd. The keys, the divider's drag and the Copy button are
the test's and to be tried by hand.

**The arrow keys chose no row** - the user's, the same day: the map stood still and the list did nothing. The
program's root stops every arrow key before Godot's own interface answers it (`Main._Input`; `tick.md` has why), and
that is before the library's layer too, so no page ever heard one - nor could a box of a page move its caret by
one. `CModWindows._Input` now hands an arrow key to the library itself while the window has the keyboard, as it
hands the mouse. **Not tried by hand since, and no scripted run can try it**: the library takes the pointer's place
from the system and not from a scripted event, so a scripted click never lands on the window - which is also why a
scripted click over it reaches the map, where a real one does not. The user tried the keys, the drag over an event
window and the divider by hand the same day: "looks good". **Now** "the window has the keyboard"
is its own window, or a part or a popup of it, focused as last drawn - not any window of the library's, which the
Wiki's is too, so a click on the Wiki had made every arrow this window's; a press is taken only while neither the
console nor the chat is open, whose history and caret it was taking - unless a box of its is typed into, whose
letters are the window's then; and an arrow's release always reaches the
library, shown or not, and is not taken - one let go elsewhere had stayed held in it (`wiki.md`, section 5).

**Three of the Inspector's larger pages**, 2026-11-22: `LuaPagesTests` has a page read a province's figures and a
country's order of battle. With `--screen=modwindows:<page>`, BlackICE's working copy on a new game: OOB Report -
Germany's 83 units, 63 land, 13 air and 7 naval, in 375 regiments, by kind from theatre to fleet, its three top
formations and 94 types of regiment - OOB Browser, with a division chosen by a line put in for the run - the tree
open to it, Schroth, skill 3 of 7, at Königsberg, 55% combined arms, seven regiments - and Province Buildings, with
Industry chosen the same way: 263 provinces, Berlin's 10 first, and a province's base production and local
modifiers. **Nothing was clicked**: the tree's arrows and keys, the lists and the Copy buttons are to be tried by
hand. **A regiment's strength is the game's own figure** - a brigade's 72.0, a staff's 3.2 - and was not set beside
what the original's overlay shows.

**Country Info's pages**: `LuaPagesTests` has a page post the original's `CSetVariableCommand` as it
gathers - the command among the page's orders, the game's outbox empty, the variable untouched. With
`--screen=modwindows:<page>` all eleven were drawn on a new game's first hour with the mod's own data: Country
Modifiers' four sections - Germany's base IC 258, IC modifier 19.50% - IC Days, Puppets, Strategic Res., Strategic
Trades, Global Market, National Focus, Minister Buildings, and the three forms on their defaults, "Never
configured". Two figures of Country Modifiers the mod asks of BiceLib and has none of here: Offmap IC reads 0 and
Trickleback "unavailable". **Nothing was set in a run**: the slider, the focus buttons, the checkboxes and the
forms' Apply and Enable are to be tried by hand.

**The Stats tab's pages**: `LuaPagesTests` has a page draw a line through three values and through
nine thousand. With `--screen=modwindows:<page>` Setup was drawn on a new game - no run number yet, the list of
every country - and Statistics, which said "Nothing collected yet."; and once with two series put into the page
for the run and taken out again, each a line with its lowest and highest and its first and last day. A page reads
the run's files itself, by `io.open` and `OpenHOI3.Files` under the working folder as the mod's Lua does.
**The mod's collection itself does not work on this engine** - the user's, the same day, having tried it; it
makes its folders with the shell's `mkdir` through `os.execute`, from the ministers' ticks, and why it fails was
not looked into: "lets ignore that for now". So no real series has been read here, and none will be this way: the
collection is a record of the engine's own, which the Statistics page reads and which leaves the
Setup page out (`statisticsrecord.md`, section 9).

A page reads an enhanced game's playthrough record through `OpenHOI3.Playthrough` - a table's rows by a value of a
column or by hours, and a unit's, a battle's, a leader's, a war's, a country's and a province's rows together
(`playthrough.md`, section 6), as `OpenHOI3.Statistics` reads the statistics record.

## Not built

- A command a mod defines itself. Orders beyond the conversion's are built: the original's own commands, posted from
  `Collect` (section 6.1), and a fix switched by `OpenHOI3.SetFix` (section 6.6).
- A button for the window on a screen of the game.
- Looks a mod declares itself, the overlay's Grey, and a text size that is kept.
- The rest of the library's widgets. Sorting a table by a column's header is built
  (`BeginSortedTable`, section 4).
- A scrollbar across a picture wider than its pane, which the overlay's sprite has: a child takes no flags here.
- The pages in the front end: they are a game's.

# Native pages

An enhanced game's own: a mod's Lua fills a window of the game's own interface. Nothing here is the original's, where
what a window does is in the executable and no mod can add a screen.

Asked how BlackICE's two slider pages - the mod's own Lua over country variables - should become
"native game GUI", the user chose **Lua-driven native windows** over moving the logic into the engine and over an
engine screen hardwired to the mod's variables: a general way for a script to fill and read a window declared in
`interface/openhoi`, the logic staying the mod's. It is the mod's own windows (`modwindows.md`) with the game's
interface in the place of the drawing library, and the two share everything but how a page shows itself.

`INativeWindowCanvas`, `CModPage` in `lib/OpenHOI3.Content/Windows`; `CLuaWindows` in `lib/OpenHOI3.Lua`, `CLuaGui` in its `Global`;
`CNativePages`, `CNativeWindowCanvas` in `src/Screens`.

## 1. In a line

A page's file under `script/openhoi/windows` that names a `window` is a native page: the engine makes that window
from the interface files, and the page's `Fill` sets its texts and asks what was pressed and typed.

## 2. A page

    local Gui = OpenHOI3.Gui
    return {
        window = "my_mod_window",            -- a windowType of interface/openhoi
        host = "production",                 -- the country screen it belongs to; optional
        opener = "my_mod_window_opener",     -- a window with a button "open", shown on the host; optional
        Collect = function(player) return { ... } end,
        Fill = function(data, player) Gui.SetText("title", ...) end,
    }

**A page that names a window must have a `Fill`** and needs no `Draw`; one without is reported and is no page. It is
left out of the mod's own windows' menu. Its name, its file's reading and its `Collect` are a page's as
`modwindows.md` has them: **`Collect` alone may ask the game** - as the window opens, every two seconds while it is
up, a quarter of a second after an order of the page's own, and at once after `OpenHOI3.Refresh()`, never while the
game's hours run - and what the mod's Lua posts there is sent as the player's order.

**`Fill(data, player)` runs every frame the window is up**, from what `Collect` last answered, and asks no game. The
window is not shown until it has been gathered and filled once. A `Fill` that fails is reported once and the window
left as it stands until the page gathers again.

## 3. Where it is opened from

- **`host`** names a country screen: `production`, `technology`, `diplomacy`, `politics`, `intelligence` or
  `theatres`. The page's window goes when that screen shuts.
- **`opener`** names a second window of the interface files, put up at its own position for as long as the host
  screen is open, under every page's window. Its button **`open`** opens the page's window and shuts it again.
- The page's window's button **`close`**, where it has one, shuts it; so does `Gui.Close()`.
- `--screen=native:<page>` opens one by its page's name, host or none.

A page with no host has no opener of the engine's and is opened by that switch alone for now. *Not built:* opening
one from a page of the mod's own windows, or from a key.

Both windows are the mod's to lay out and place: their positions are on the 1920 by 1080 canvas, as every window's
(`interface.md`). A window whose file says `moveable` is dragged.

## 4. `OpenHOI3.Gui`

Every function takes an element by its name in the page's window - an icon, a text box, an edit box or a button. An
element in a list's row is `list#3/name`, the rows counted from one. **A name the window does not have does nothing,
answers false or an empty text, and is reported once.** Outside a `Fill` every function does nothing.

| function | |
| --- | --- |
| `SetText(name, text)` | a text box's or a button's words. An edit box takes them as what it holds - **but not while the player is typing in it** |
| `Text(name)` | what a text box says or an edit box holds |
| `Edited(name)` | whether an edit box was typed into since this was last asked |
| `Pressed(name)` | whether a button was pressed since this was last asked |
| `Checked(name)`, `SetChecked(name, ticked)` | a `checkboxType`'s tick |
| `SetVisible(name, shown)` | |
| `SetEnabled(name, enabled)` | a button greyed and unpressable, or not |
| `SetTooltip(name, text)` | empty for none |
| `SetFrame(name, frame)` | an icon's or a button's frame, from one |
| `SetColour(name, r, g, b [, a])` | the element tinted, each 0 to 255; `SetColor` is the same |
| `SetRows(list, entry, count)` | a list given so many rows of an entry window, at most 2000; the rows are kept where the count and the entry are the same, and made afresh where not |
| `Close()` | the window shut |

**A page's edit box gives the keyboard up to a press of the mouse anywhere else**, and its caret goes with it - the
original's boxes keep the keyboard until another takes it, and those are left so. A box's caret is drawn only while
it has the keyboard, and taken away as another box takes it (at first the old box kept its last drawing).
For some hours, after every edit box began to take typing as it is made and before this was mended,
a page's box kept the keyboard: the giving up was asked only of a box that had no typing yet, and none was left.
While it kept the keyboard the page could not set its text.

**An edit box takes typing from the moment it is made**, as every edit box does (`interface.md`, section 8), and is
told to give the keyboard up from the first time the page names it; a button's press
and a box's typing are remembered from the first time they are asked for - so a page asks every frame, as it would of
the drawing library.

A press or a typing is the page's to act on: it changes what the page holds and, where the game is to change, notes
it for the next `Collect` and calls `OpenHOI3.Refresh()` - the page of `modwindows.md`, section 6.1.

## 5. What a window is made of

Anything a `.gui` file may hold. With **built-in elements** (`builtin.md`) it needs no texture: a `panel` for its
ground, a `header`, `row`s, `button`s, and a `field` under each `editBoxType`. A tick with no sprite sheet of its
own is a `field` button whose words the page sets to `X` - BlackICE's `script/openhoi/nativeform.lua` does it so.

## 6. BlackICE's three

`script/openhoi/windows/country_info/prodsliders.lua` and `lssliders.lua`, over `interface/openhoi/sliders.gui`:
**Prod. Sliders AI** behind a button on the production screen and **LS Sliders AI** behind one on the technology
screen, each the form the mod's own window had - Enable, Apply, Reload, the country, what became of the last Apply -
with the mod's own data functions behind it unchanged. **A production category's priority is moved by two arrows**,
the production queue's own, a step at a time between one and the number of categories - up a higher priority, which is a lower number - the category that had the
number taking the one left - so no two share one - where the mod's own window had a box to type it into; asked for.
Tried with `--click`: opened from their
buttons, a box typed into, a tick and a mode turned, Apply answered "Applied". Not reviewed in play.

**Trade AI** is the third: `tradeai.lua` over `interface/openhoi/tradeai.gui`, behind a button
under the sliders' one on the production screen, the two together in the middle of the gap between that screen's pairs of buttons - the largest daily deficit, and for each resource its daily surplus and, but
for money, the stockpile it sells above and the one it stops buying above. Tried with `--click`: opened from its
button, Apply answered "Applied". With it none of the mod's three AI settings pages is in its own windows' menu.

**All three are declared in the interface language** (`interface/openhoi/ui/automatons.ui`, `uilanguagenotes.md`, *Found while
building the panels at the screen's side*): each a plate beside the key that opens it, coming and going by itself, at every density. A tick is
a `checkboxType` set with `SetChecked`; what became of the last Apply is told by a mark on Apply and by the words, in the colour of the
words' own escape; a priority two categories share is written in red.

**A window a unit is ordered from counts as the production screen shut**: while one of the builder windows is up, a page hosted on the production screen has its opener and its window taken down, as when the screen is closed (`CProductionView.BuilderOpen`, `CSession.HostScreenOpen`). The opener comes back with the screen; the window stays shut until it is opened again.

**An opener is put up hidden and then shown**, so that a `window_motion` a mod gives it plays as the host
screen opens - BlackICE's two openers wait for its production page to have dropped and fade in on it (`delay`,
`frontendlook.md`, section 8); covered and uncovered it is shown and hidden at once.

**A window of the screen's own that stands over part of it puts the openers away**: the production screen's convoy windows - the convoys' settings, a convoy's details, the making of one - and the dialog an order is confirmed in. An opener is drawn in the pages' layer, over the country screens, so it showed through those windows where it stood: BlackICE's Sliders AI and Trade AI buttons lay on the convoy settings' three boxes. While one is up the openers are hidden and come back as it shuts; a page's window that is open stays as it is (`CProductionView.DialogOpen`, `CSession.HostScreenCovered`). Seen under BlackICE with `--click`: both buttons gone with the settings and with a convoy's details up, and back after Close.

**IC Spending** has taken the place of Prod. Sliders AI where the mod's windows are declared (`uilanguage.md`): a page docked in the
production screen, `country_info/icspending.lua`, is its switch - Manual or Auto, where the original has the two arrows - and
`country_info/prodsliders.lua` the window of Auto's settings: one of the game's own ways, or Custom, the rules the form set, a row a
category in the order it is served. Both are `script/openhoi/icspending.lua`'s. There is no Enable and no Apply: Custom is the level
Prioritize Upgrades with the mod's own rules switched on, posted together. A game that stands on that level with them off shows the
game's own third way as what is in force, until another is chosen. **What it says each category gets today is asked of the function the
day's setting of the sliders posts from**, `ProductionSliderShares` of `script/ai_production_minister.lua`, and never summed a second time.
The form is kept, as `script/openhoi/prodslidersform.lua`, for an engine with no declared windows, which has no
`OpenHOI3.SliderAutomation` either: that is what the page asks.

## 7. A page whose window the mod declares, docked in a screen

Asked by the user, for BlackICE's utility to be "integrated into our new UI ... native": the Insert key's
Country Info pages shown in the country screens and the top bar. BlackICE's ten are such.

- **What the window shows.** A page's window declared in the interface language (`uilanguage.md`, section 17.1) has what the page's
  `Collect` last answered as its `data`: `[data.rows.1.name]`, repeated over by `each`. It is handed over after each gathering where it
  changed: a table whose keys run 1 to n is an array, any other an object; numbers, texts and truths as they are; what else a table may
  hold is null. **The window never reads the game**: it shows what it is handed.
- **`dock = "<name>"`** with a `host`: the page's window is made as its host comes up and put **inside the host's window**,
  where the host's declaration places the page's window by its name, so that it moves, leans and goes with the screen; it is kept after,
  hidden with the host, and gathered only while the host is up. `host = "hud"` is the in-game interface's top bar, up
  the whole game. Where the host places no such window it stands over the screen at its own position.
  A docked page has no opener and no close. It reads the facts its host publishes: the diplomacy and the intelligence screens their
  `chosen_country`, the page having gathered for every country it may be.
- **`top_bar = over`** on a page's window keeps the top bar clear of its veil and in use while it is up, as on an event's (`uilanguage.md`, section 11.3).
- **`Act(action, value, player)`**: a key's `press = { act = <action> value = ... }` asks it. It is done where the game may be read, as a
  `Collect` is - what the mod's Lua posts there is the player's order - and the page gathers again a quarter of a second later, or at the
  next frame where its `Act` calls `OpenHOI3.Refresh()`. One called in a `Collect` is that page's own too: so a page shows what it ordered
  at once and gathers each frame until the game has it.

A page with a window needs a `Fill`, a `Collect` or an `Act`: one whose window only shows what it gathers needs only its `Collect`. A
declared window opens a country screen by the name a host is given (`open_screen`), as its tab would, and opens or shuts a native page's
window by its page's name (`toggle_page`); a condition says whether one is up (`page_open`), for a tab drawn for it.
**A page's own window - neither host nor dock - stands as a screen**: it shuts the country screens and the Statistics as it opens, an
opening country screen shuts it, an event's window that stood over it goes under it (`countryviews.md`, section 4), what lies behind it
is blurred as behind a screen, and its `leave` plays as it is shut.

*Ours*: where the host screen is made ready behind the loading screen (`uilanguage.md`, `prepare = at_load`),
its docked pages are gathered and filled there with it: a page's first `Collect` reads the mod's files once, and held the
frame the politics screen was first opened in some 90 ms.

## 8. A mod's own screen

Asked by the user, of BlackICE's BICE page: "the bice tab does not behave like the other tabs ... I was
under the impression that the code would have been reused". **`screen = "<name>"`** on a page that names a window
makes that window a country screen of its own, after the six (`CModScreenView`, a `CCountryView`): made, opened and
closed by the same code - under the top bar with them, the picture or blur behind it, the minimap and the outliner
standing aside, shut by Escape, by its close button and by another screen's opening, opening it shutting the others and
the Statistics, an event's window going under it, and its `leave` played as it shuts. The native pages serve the
page into the screen's window while it is open, as a docked page's (section 7). A page may name it as its `host` and
dock in it; a key opens it with **`toggle_screen = <name>`**, as a tab does, and the condition **`screen_open`**
lights its tab - both for the six too, by the names a host gives them.

**`shortcut = "<key>"`** on such a page is the key that opens and shuts the screen, as F1 to F6 do the six's (asked by
the user: "a key for the tab, F9"). It is the engine's name for a key and only one no screen or game key
holds - F9, F10, F13 to F24; any other is reported and ignored. It acts as the six's keys do: only while the top bar is
up, not while the game's hours run beside the frame, not with Ctrl, Alt, Shift or Meta held, and not when the key went
to an edit box first. The original's own `shortcut` of a `.gui` button is untouched: its names stop at F8.


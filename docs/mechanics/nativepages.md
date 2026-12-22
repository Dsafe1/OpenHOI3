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

**All three are declared in the interface language** (2026-12-22; `interface/openhoi/ui/automatons.ui`, `uilanguage.md`, 24, *Found while
building the panels at the screen's side*): each a plate beside the key that opens it, coming and going by itself, at every density. A tick is
a `checkboxType` set with `SetChecked`; what became of the last Apply is told by a mark on Apply and by the words, in the colour of the
words' own escape; a priority two categories share is written in red.

**A window a unit is ordered from counts as the production screen shut**: while one of the builder windows is up, a page hosted on the production screen has its opener and its window taken down, as when the screen is closed (`CProductionView.BuilderOpen`, `CSession.HostScreenOpen`). The opener comes back with the screen; the window stays shut until it is opened again.

**An opener is put up hidden and then shown** (2026-12-17), so that a `window_motion` a mod gives it plays as the host
screen opens - BlackICE's two openers wait for its production page to have dropped and fade in on it (`delay`,
`frontendlook.md`, section 8); covered and uncovered it is shown and hidden at once.

**A window of the screen's own that stands over part of it puts the openers away**: the production screen's convoy windows - the convoys' settings, a convoy's details, the making of one - and the dialog an order is confirmed in. An opener is drawn in the pages' layer, over the country screens, so it showed through those windows where it stood: BlackICE's Sliders AI and Trade AI buttons lay on the convoy settings' three boxes. While one is up the openers are hidden and come back as it shuts; a page's window that is open stays as it is (`CProductionView.DialogOpen`, `CSession.HostScreenCovered`). Seen under BlackICE with `--click`: both buttons gone with the settings and with a convoy's details up, and back after Close.

## 7. A page drawn by a scene, docked in a screen

**A page whose window a mod declares in the interface language** (`uilanguage.md`, section 17.1) is handed nothing: what `Collect` answers is
the window's `data`, `[data.rows.1.name]`, repeated over by `each`, and a key's `press = { act = <action> value = ... }` is the page's
`Act`. A docked one stands where its host's declaration places its window, and reads the facts its host publishes - the diplomacy and
the intelligence screens their `chosen_country`. BlackICE's ten are such. The rest of this section is a scene's.

Asked by the user, 2026-12-20, for BlackICE's utility to be "integrated into our new UI ... native": the Insert key's
Country Info pages shown in the country screens and the top bar, each drawn by the mod's own scene. Three additions,
each a page's choice:

- **`dock = "<node>"`** with a `host`: the page's window is made as its host comes up and put **inside the host's
  scene**, at the node of that name, filling it, so that it moves, leans and goes with the screen; it is kept after,
  hidden with the host, and gathered only while the host is up. `host = "hud"` is the in-game interface's top bar, up
  the whole game. Where the host has no scene or no such node the window stands over the screen at its own position.
  A docked page has no opener and no close.
- **`Scene(data, player)`**: a page's window drawn by a mod's scene (`window_scene`) is handed, after each gathering
  where it changed, what `Scene` answers from what `Collect` last answered - or that answer itself where the page has
  no `Scene` - as JSON, which the engine reads into a dictionary and gives the scene's root's
  **`openhoi_page(data)`**. A table whose keys run 1 to n is an array, any other an object; numbers, texts and
  truths as they are; what JSON cannot hold is null. **The scene never reads the game**: it shows what it is handed.
- **`Act(action, value, player)`**: the scene asks with **`window.PageAct(action, value)`**, the value made a text
  (a truth `1` or `0`). It is done where the game may be read, as a `Collect` is - what the mod's Lua posts there is
  the player's order - and the page gathers again a quarter of a second later.

A page with a window needs a `Fill`, a `Collect`, a `Scene` or an `Act`: one drawn by a scene that only shows
what it gathers needs only its `Collect`. And for any scene: **`window.OpenScreen(name)`** opens a
country screen by the name a host is given, as its tab would; **`window.TogglePage(name)`** opens or shuts a native
page's window by its page's name - a window that is no part of a screen raised as a screen is as it comes up, an
event's window that stood over it put under it (`countryviews.md`, section 4) - (`CNativePages`, `CGuiWindow.FindSceneControl`). **`window.PageOpen(name)`** says whether a page's window is up, for a tab drawn for it.
**A page's own window - neither host nor dock - stands as a screen**: it shuts the country screens and the Statistics as
it opens, an opening country screen shuts it, what lies behind it is blurred as behind a screen, and a scene that goes
(`openhoi_going`) plays its going as it is shut. **`window.GamePicture(path)`** reads a picture of the
game's or the mod's by its path - a `.dds`, a `.tga` - as the game's textures are read, for a scene to draw. **`window.SetTip(text)`** is what the window says in the game's tooltip while the
mouse is over it, set by the scene for what of its drawing is under the mouse; empty for none.
**`window.ChosenCountry()`** is the tag of the country the open country screen is about - the diplomacy's or the
intelligence's chosen country (`CCountryView.ChosenCountry`) - else empty: what a page docked in that screen shows of it,
the page having gathered for every country it may be (BlackICE's puppet focus in the diplomacy's dossier, 2026-12-20).

*Ours, 2026-12-22*: where the host screen is made ready behind the loading screen (`uilanguage.md`, `prepare = at_load`, or a
scene's), its docked pages are gathered and filled there with it: a page's first `Collect` reads the mod's files once, and held the
frame the politics screen was first opened in some 90 ms.

## 8. A mod's own screen

Asked by the user, 2026-12-20, of BlackICE's BICE page: "the bice tab does not behave like the other tabs ... I was
under the impression that the code would have been reused". **`screen = "<name>"`** on a page that names a window
makes that window a country screen of its own, after the six (`CModScreenView`, a `CCountryView`): made, opened and
closed by the same code - under the top bar with them, the picture or blur behind it, the minimap and the outliner
standing aside, shut by Escape, by its close button and by another screen's opening, opening it shutting the others and
the Statistics, an event's window going under it, and its scene's going played as it shuts. The native pages serve the
page into the screen's window while it is open, as a docked page's (section 7). A page may name it as its `host` and
dock in it; a scene opens it with **`window.ToggleScreen(name)`**, as a tab does, and asks **`window.ScreenOpen(name)`**
to light its tab - both for the six too, by the names a host gives them.

**`shortcut = "<key>"`** on such a page is the key that opens and shuts the screen, as F1 to F6 do the six's (asked by
the user, 2026-12-20: "a key for the tab, F9"). It is the engine's name for a key and only one no screen or game key
holds - F9, F10, F13 to F24; any other is reported and ignored. It acts as the six's keys do: only while the top bar is
up, not while the game's hours run beside the frame, not with Ctrl, Alt, Shift or Meta held, and not when the key went
to an edit box first. The original's own `shortcut` of a `.gui` button is untouched: its names stop at F8.


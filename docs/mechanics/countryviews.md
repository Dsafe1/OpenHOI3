# The country screens: what the ones the top bar opens have in common

The production and technology screens, and the four the original has beside them -
diplomacy, politics, intelligence, theatres - are one kind of thing in the original, with
a base they share. This is that base, written as rules this project can implement. No
addresses and no offsets. Each rule says how sure it is - `confirmed`, `likely`,
`inferred` in the fact base's vocabulary. Where this project chooses its own behaviour
the paragraph is marked **Ours**.

Source: `reversing/findings/FINDINGS-countryviews.md`, section 1, read for this. **Nothing
in it was checked against a running game**, where the top bar's reading had the strings
out of one to agree with.

What each screen shows is `productionscreen.md` and `technologyscreen.md`; the sliders both
have are `sliders.md`; how an interface file becomes something on screen is
`interface.md`.

## 1. Two windows

`confirmed` A country screen is two top-level windows of the interface files, shown
together and in this order:

| | production | technology |
| --- | --- | --- |
| behind | `topcolor_production` | `topcolor_technology` |
| in front | `country_production` | `country_technology` |

The one in front is the screen: 1120 by 768, placed from the centre of the display, with
every element the code looks for. The one behind holds a single icon, `topcolor_icon`,
whose picture is a strip 64 wide and 512 high that fades downwards in the screen's own
colour.

**Ours:** that strip is drawn across the whole width of the display, as a haze under the
top bar. Drawn once where the file puts it, it is a stripe in the corner. How the original
spreads it was not read.

**Ours:** both windows are made, and the screen's elements found, as it is **first opened**,
not as the game is entered - the eight screens the top bar opens took a quarter of a second
of a game's start (`loadingscreen.md`, section 4). When the original makes its screens was
not read.

## 2. The picture follows the country

`confirmed` The icon `bg_countryskin` is given the picture
`gfx/interface/skins/country_bg_TAG.dds`, with the played country's tag, **if the install
has that file**. If it has not, the icon keeps what its sprite names - the generic one.
The install has such a file for many countries. **The picture is drawn in the sprite's box**,
`GFX_country_bg`'s own file size, with that sprite's texture coordinates laid on it (the picture
sprite; `interface.md`, section 5): in the base game every skin is the generic's
1024 by 680 and fills it exactly, while under BlackICE, whose generic is 1280 by 736 and which ships
no country's own, the base game's German skin is stretched across the whole 1280 from its first 640
columns - which is what covers the right-hand column of BlackICE's diplomacy and politics screens.

The top bar does the same with `topbar_TAG.dds` from the same folder, in the same step
(`topbar.md`, section 1): as the original enters a game it asks each country screen
for its picture and then sets the bar's. **Nothing asks again**: the console's `tag` gives
none, and no other caller of a screen's picture was found (`console.md`,
section 3), so after a `tag` the six screens keep the first country's - here too, by the
country the game was entered with (`CCountryView.SkinCountry`). The ledger is not one of the
six: its picture is made each time it opens, for the country played. *Ours:* a screen takes its
picture when it is first opened, where the original's are given as the game is entered.

## 3. The line that says who runs it

`confirmed` The text box `automation_setting` shows which of the player and the AI runs the
screen: the text of `OPT_NORMAL` or of `OPT_AICONTROL`, and on the technology screen also
`TECH_AUTOMATED` and `LEADERSHIP_AUTOMATED` for the two halves of it. The buttons
`mode_arrow_left` and `mode_arrow_right` change it. A screen the AI runs is greyed.

Built: the line reads the player's record, the arrows hand the screen's area to the AI or take it
back (`CSetAutomationCommand`), and what the AI then takes from the player is greyed (`frontend.md`, section 4.4).

## 4. Up and down

`confirmed` `close_button` takes the screen down; the files give it the shortcut `ESCAPE`.
The screen fills its elements on every pass while it is up, and a box set to what it
already shows does nothing.

**One toggle opens and shuts every country screen** - the top bar's six buttons, a screen's own
`close_button`, the alerts, a message's Goto and the rest all call it. `confirmed` (read in
`reversing/findings/FINDINGS-countryviews.md`, section 7): every screen that is up
comes down; the side menus close - the deploy menu among them; then, where the screen asked for
was the one up, nothing more opens, and otherwise it comes up. **Either way the selection is
cleared last** - every selected unit and province let go, so the unit panels and the province
view close, as Escape lets them go. So only one screen is up at a time, and a screen never stands
over a selection. The Statistics screen, opened over a country screen, shuts it through the same
toggle, and so clears the selection then; opened over the map it leaves the selection alone
(`statistics.md`; `reversing/findings/FINDINGS-topscreens.md`, section B.1). Built so
on a report from testing that the selection stayed; until then a screen opened over
it and the deploy menu stayed open.

**A screen is raised over every window as it opens, and nothing keeps it there.** `confirmed` (read in
`reversing/findings/FINDINGS-guistatic.md`, section 6.5): the toggle raises the screen's two
windows - the strip, then the screen - just before it shows them, and then, whether it opened a screen
or shut one, the offers' icons and the top bar. The original draws its windows in the order each was
last raised, so:

- **an event's window that was up is under the screen**, as the original was watched
  doing;
- **an event's window made while the screen is up is over it**, and over the top bar, until a screen
  is next opened - what the user reported of an event a decision fires: in front of the
  diplomacy screen, and behind it once the screen was shut and opened again (`events.md`, section 10);
- **a message's popup is under the screen either way**: it is sent behind every window as it is made
  (`messages.md`, section 4).

The Statistics is made anew each time it opens, and so stands over every window too. At first
an event's window always came up under the screens here.

**A mod's motion for a screen's window** (ours; `frontendlook.md`, section 8): where an enhanced game's mod
gives the screen's window a `window_motion`, the screen shows and hides that window itself, so the motion plays, and on
shutting keeps its node up until the way out has played. The screen counts as shut at once - the toggle, the top bar's
marked tab, the picture behind the screens and the outliner go by that - and the production screen put away behind a
builder is shown and hidden quietly. BlackICE drops its production page out of the top bar's tab plate so.

## 5. Ours

- **A screen is a class of its own in `src/Screens`, over a base, `CCountryView`**, as in
  the original. What each element says is worked out in `OpenHOI3.Interface`, with no
  engine in it, and tested.
- **An element the window does not have is skipped and named in the log**, except those
  looked up by a name made from the game's data - a folder's button, a building's - where
  having none is no fault.
- **`--screen=production` and `--screen=technology`** after `--` on the command line open
  a screen at once, for looking at it without a mouse.
- **In an enhanced game a screen opens with its tab's sound however it is opened** (the user): an alert, a
  province right-clicked, the outliner, a key - every way through the toggle - plays the click sound of the top bar's
  button for that screen, as a press of the tab does; the tab's own press sounding already, it is not heard twice
  (`CSession.Toggle`, `CTopBar.ButtonSound`). The original sounds only the button pressed.

## 6. The picture behind them

`menubar.gui`'s `bg_main_menus` (`GFX_bg_main_menus`) is up behind a country screen and the Statistics, and only them [exe]. It stands at the screen's corner, scaled by the larger of the screen's width over its width and the screen's height over its height, where that is above one, so a picture larger than the screen is cut off at the right and bottom [exe]. It covers the map and the bottom bar - the log, the map modes' buttons and the rest - and only the chat is put over it, the screen, the top bar and the alerts coming after [exe]; the map takes no click through it. This was set beside the original: the log and the map modes' buttons do not show there, and what stays over the picture is as it is here.

A country screen also takes down the minimap, `minimap_bg` and `minimap_overlay` while it is up [exe], as well; the Statistics do not.

*Ours*, where a mod's map look asks for it (`screens_blur`, mipmap levels, and `screens_dark`, 0 to 1, in
`interface/openhoi/maplook.txt`; nought by default; the user: "Maybe it could render + add a blur effect to
what's behind the tab"): a country screen puts up no picture and takes down neither the minimap nor the outliner.
What lies under the screens - the map, the log, the minimap, the outliner - is read back blurred and darkened by
`CScreensBackdrop`, a layer over them and under the screens and the top bar, easing in over 0.28 seconds as a screen
opens and out over 0.22 as the last closes; it takes the clicks the picture took. The outliner, which stands over the
screens, is moved under the backdrop as a screen opens and back under the top bar once the backdrop has gone. The
Statistics keep the picture. Nothing of the game is read for it.

`reversing/findings/FINDINGS-minimap.md`, *The picture behind the country screens*.

**The haze over it** is the screen's `topcolor_*` window, at its declared size and place, and its one picture
`topcolor_icon`, a `tileSpriteType`: a quad of its sprite's declared `size`, the strip repeated across it
(`interface.md`, section 5). The base game's strips, opaque at the top, stand under the top bar; BlackICE's are opaque
at the foot and declared 1000 high at `LOWER_LEFT` y -195, so they rise from the screen's foot over its lower half, as
a screenshot of the original shows. At first the window was stretched over the screen
and the strip spread across it, which put BlackICE's band below the screen and drew the Statistics' as a stripe at its
left edge.

A page whose window has a `leave` goes with its haze, which plays its own, and brings it back each time it is opened: until
2026-12-30 such a page showed it the first time only.

## What is not established, in one place

1. ~~**What the top bar's buttons do**, and whether opening one screen closes another.~~ Read: one
   toggle, which shuts every other screen (section 4).
2. ~~**How `topcolor_icon` is spread.**~~ Settled: above, and `interface.md` section 5.
3. ~~**What the mode arrows do**, there being no AI to hand a screen to.~~ Read and built
   (`frontend.md`, section 4.4).
4. ~~**The theatres screen.** Theatres shares the base and was not read.~~ Read and built since
   (`theatresscreen.md`). Diplomacy was read, and is `diplomacyscreen.md`, politics too
   (`politics.md`, section 11), and intelligence (`espionagescreen.md`).
5. **Whether a screen stops the game or the map.** Here the clock runs on and the map
   under the screen takes no clicks.

# Tooltips

How the original shows a tooltip: the box, what is asked each frame, the delay before a
tooltip's second half, the lines between the halves, the wrapping, where the box goes and what
keeps it on screen. **What each screen's tooltips say is not here**: each is a reading of that
screen's own routine, and they come screen by screen after this.

Source: `reversing/findings/FINDINGS-tooltips.md`. A province's
tooltip was set beside a screenshot of the original's - "the style looks good" - and on it
the box is its text with the border all round, as built: the text starts 16 in from the art's
edge across and down, lines 15 apart, and ours is 2 pixels taller at the bottom, which was left.

## 1. The box

One text box shows every tooltip: the `ToolTip` `textBoxType` of `interface/core.gui` - Arial14,
`gfx/interface/tiles_dialog.tga` behind it, a border of 16, `maxWidth` 400. It is made once as a
game is entered and is hidden while there is nothing to show. `confirmed`.

*Ours:* how the original draws a text box's `textureFile` was not read. The box draws it as a
cornered tile whose corners are the box's border, its edges and middle repeated. The art is an even
panel inside a frame 6 pixels wide, so any corner from 6 to 48 draws the same.

## 2. A tooltip

A tooltip has three texts and a point:

- **`text`**, shown at once;
- **`delayed`**, shown once the mouse has been still (section 4), under a line;
- **`delayed_extra`**, shown with it, under a line of its own when anything comes before it - where
  a button's shortcut goes (section 6);
- **a point**, and whether the box **hangs below** it or **stands above** it.

*An enhanced game's*: a text may hold **tables**, which the box draws as cells in columns on bands of the built-in
table styles, a row a line (`builtin.md`, section 8). The original's tooltips are text alone.

## 3. Each frame

`confirmed`, in this order:

1. the tooltip under the mouse is asked for (sections 5 and 7);
2. when the mouse has been still (section 4) and `delayed` is not empty:

       text += "\n--------------\n" + delayed

3. when it has been still and `delayed_extra` is not empty:

       if text is not empty:  text += "\n--------------"
       text += "\n" + delayed_extra

   The line is fourteen dashes;
4. when that is the text shown already, the box is only placed again (step 8);
5. it is trimmed of newlines, tabs, carriage returns and spaces at both ends;
6. **empty hides the box**;
7. otherwise the text is broken into lines at most

       maxWidth - 3 * border

   wide - 352 with `core.gui`'s figures - and the box **grows to fit it**, with no limit on its
   height: the file's `maxHeight` of 256 is not applied. That the second figure is the border is
   `inferred`. *Ours*: what is cut from a line starts with the spaces the line began with, so an
   indented condition, effect or unit type's figures stay indented over their whole length; the
   original starts it at the left edge. An indent that would leave less than half the width is not
   kept, and a word too wide for what the indent leaves goes on without it
   (`docs/compatibility.md`, entry 58);
8. the box is placed (section 8).

*Ours*, shown the same: **the words of step 1 are kept while the mouse rests on the same thing**, nothing is pressed or turned and no
command has run, a tenth of a second at the most (`CTooltips.SaidOf`; over the map `CSession.MapTooltip`), and put together again only
of other words. A technology's under BlackICE took 0.2 MB each time (`docs/performance.md`, section 49).

*Ours*: **nothing is said of what something has opened over** (`CTooltipCover`). What is hovered is asked as the mouse moves, so a
window a key or the game opened over a pointer at rest - the game menu over an offer's icon, an event over the map - left the old words
standing over it. While there are words to show and the mouse has not moved since the frame before, what is drawn after the hovered thing is
looked through for something that takes the pointer there, by the engine's own rules; with any the box is hidden, and it comes back as the
window goes. The rows of one list, scrolled under the pointer, count as one thing.

*An enhanced game's, where a mod has the box in a look of its own* - the style `tooltip` of its interface language
(`uilanguage.md`, section 16) - and nowhere else, the original's dashes standing without it:

- **A line of nothing but six dashes or more is a divider** (`CTooltipDivider`): a line drawn across the box, in the style
  `tooltip_divider` where the mod has one and else in the words' colour at three tenths. The line of step 2 and 3, the one a
  screen writes itself and a localisation's own dashes are all one. It is a line high, as any line of the box, so that the
  text scrolls by it; the colour set on it runs on; several under one another are one, and none stands before the first
  words or after the last.
- **The words are written as the style's `text` says**, where it says anything: the token's typeface at its own widths, its size and its
  leading. Without it they are in the font `core.gui` names, which is narrowed to its descriptor's widths (`interface.md`, section 6) and
  set its letters unevenly at a small size. A game whose texts are read in another charset keeps the file's font.
- **A colour escape is the theme's** `code_` for its letter where the theme has one, as in a window's words with
  `codes = theme` (`uilanguage.md`, section 9.4).

## 4. The delay

The moment the mouse last moved is kept **truncated to a whole second** of a clock that counts
seconds from when the game was entered. The mouse counts as still once the clock is **more than one
second past that whole second**. So the second half of a tooltip comes **anywhere from just after
the mouse stops to one second after**, by where in its second the stop fell. `confirmed`; it reads
as an oversight, and is built so.

## 5. An element's tooltip

The element under the mouse is asked for its tooltip. In the original that is one routine for the
whole game, which asks the open windows in turn whether the element is theirs, then goes by the
element's name; each screen's answer is that screen's reading. **An element nothing answers for has
an empty tooltip** - there is no fallback to anything the interface files say (section 9).

**Which element is under the mouse** is the topmost one in the original, a text box as much as a
button. Here a text box lets the mouse through, so that a button under it keeps its clicks; a
screen that wants a text box to answer names it (`CGuiObject.PassiveTooltip`), and that text box
is asked first wherever the mouse is over it while the button keeps the clicks - the unit panel's
do (`unitpanel.md`, section 10). **A progress bar lets the mouse through too**, so a screen names
its bars the same way - a unit's `org_bar` and `str_bar` in the panel and in a battle's window -
and the test of whether the mouse is on one is made in the element's own turned box, the panel's
two bars being drawn turned on their side. *Ours*: how the original hands a click and a tooltip to two
elements that overlap was not read.

**Its point** is the element's corner on the screen, moved by the tooltip's own offset (nearly
always none). Then:

    if the box hangs below and the point is lower than 0.8 of the screen's height:
        it stands above the point instead
    otherwise:
        the point moves 64 down

So **a tooltip hangs 64 below the top of the element it belongs to, from its left edge** - or, for
an element in the lowest fifth of the screen, stands on its top. `confirmed` for the arithmetic;
that the corner is in screen coordinates is `inferred`.

*An enhanced game's, in a window a mod declares in the interface language* (`uilanguage.md`, section 16), in
this order over what the element's screen says:

1. the mod's own words on the element, where its screen says nothing, and under whatever is said **why it is off** while it is
   (`CTooltipText.WithDeclared`);
2. the words of a part of the mod's own under the mouse, where that is drawn over what is hovered or what is hovered says
   nothing (`CTooltipUnder.Part`);
3. **the whole of words that are drawn cut under the mouse** (`CTooltipCut`): by themselves where nothing is said; over what is
   said, as a yellow heading where they are one line and as they are written with a divider under them where they are more;
   and not at all where what is said has them already, whatever their case, their colours and where their lines are broken.
   They hang from the words' own corner where nothing else is said.

Parts and cut words take no mouse: what they lie on keeps its presses.

## 6. A button's shortcut

When a button gives a shortcut in its file (`shortcut = "F2"`) and its tooltip's `delayed_extra` is
empty, `delayed_extra` becomes the localised `SHORTCUT` - "§WShortcut: §Y" - followed by the
shortcut as the file writes it. So every button with a shortcut has at least a delayed line saying
so, whether or not anything else answers for it. `confirmed` for the rule; that the string is the
file's own spelling is `inferred`.

## 7. The map's tooltip

With no element under the mouse and the mouse over the map, the tooltip is the province under
the mouse's own - one routine with a part for each map mode - and its point is **50 left of the minimap's upper left corner and 20 above it**, the box standing above it - wherever
on the map the mouse is. Nothing under the mouse gives an empty tooltip. `confirmed`: corrected
(`reversing/findings/FINDINGS-minimap.md`, section 8; `minimap.md`, section 6), where this said 50 left of the mouse
and 20 above it - the original's routine takes the minimap's corner, which the fact base had read as the camera's.
*An enhanced game's*, for a mod's look: `map_tooltip_offset = { x y }` in `interface/openhoi/hud.txt` moves that point by
so many canvas units, the box still standing above it - BlackICE lays its map modes and keys about the minimap, which
the box would stand on. Nothing where the file does not say it; tested by `TopBarTextTests`.

**What it says** was read whole (`reversing/findings/FINDINGS-provincetooltip.md`)
and is built (`CProvinceTooltip`), all of it in `text`, in this order:

1. **A selected army's line**, between newlines - the first of these that holds, where
   `enemy` is the province's controller being the army's owner's enemy:
   - on land it may not stand in: `UTM_NO_INFRA` where its country may enter the province,
     else `UTM_NO_ACCESS`;
   - in a battle and may not retreat there: `UTM_NOT_LEGAL_RETREAT`;
   - enemy, and its strength against the most its brigades have had under its shatter
     threshold: `UTM_MAY_SHATTER`;
   - enemy, carried by no ship, no supplies received and some used: `UTM_LACK_OF_SUPPLIES`;
   - enemy and unable to fight: `UTM_TOO_WEAK_TO_FIGHT` - **except a headquarters, which is told
     nothing and is asked nothing more**;
   - enemy, using fuel and none received: `UTM_LACK_OF_FUEL`.
2. **The name**, and ` (` the owner's name `)` where it has an owner.
3. **The map mode's part**:
   - *terrain*: on land the flags, `" - ( @" + owner + ")"` where owner and controller are one,
     else `" - ( @" + controller + "/@" + owner + ")"` - **the controller first**; then the
     terrain's name, and its figures, each `key §Y figure §W` and a newline: movement cost
     always, attack, defence and attrition where not nothing;
   - *political*: on land the flags and the terrain's name; nothing more at sea;
   - *supply*: `supplymap.md`, section 3;
   - *air*: `airmap.md`, section 7;
   - *simplified terrain*: the terrain mode's;
   - *infrastructure, victory points, resources, region, diplomatic, intel, theatre, naval*: `mapmodes.md`, the mode's
     section; *strength* and *revolt risk* add nothing;
   - the game's own modes (`minimap.md`, section 4): *placing from the deploy menu* and *the air orders window* add
     nothing, *the theatre editor* the theatre mode's part. `confirmed` (`reversing/findings/FINDINGS-mapmode.md`).
4. **What is selected**: an air unit's or a fleet's distance from its base and its range,
   `"\n" + distance + "km (" + range + "km)"`, by sea for a fleet; or a selected province's,
   `PROV_DISTANCE_FROM` - after the objectives below.
5. **The allied objectives on the province**, between the two - in **every mode but the air and
   the naval**, which skip them. First, where the player was asked to take it, `"\n"` + who asked
   + `OL_AO_THEY_REQUEST`; then, where the player asked others, `"\n"` + `OL_AO_WE_REQUEST` + whom.
   Each names the countries `§Y` name `§W`, joined by `", "` and the last by `" " AND " "`, and
   goes on `OL_AO_DEFEND` where the province's controller is in the player's faction - two in
   none counting as one - else `OL_AO_ATTACK`, then `§Y` + the province's name + `§W.`: the
   outliner's own two texts (`outliner.md`). `confirmed`
   (`reversing/findings/FINDINGS-provincetooltip.md`, section 7). This said at first that
   the original writes them only *in* the air and naval modes; the test goes the other way.

`@` and a country's three letters in a text **draw its flag**, 23 by 11, from 3 below the top of
the line, and the pen moves on 24. `confirmed`. *Ours:* the original draws the flag out of an atlas
of all of them, which was not read; here it is the country's file in `gfx/flags` shrunk to that
size, and a tag nobody has draws nothing where the original draws the flag of the country numbered
1. **A text box draws them too**, and a unit's counter below: the original's diplomacy screen writes
`"@" + tag + name` into its relation list's text boxes (`diplomacyscreen.md`, section 5.3). Its text
renderer is one for both, inferred from that use.

`£` and the letters and underscores after it **draw a unit's counter**: the sprite `GFX_counter_` +
that name, of which only the middle - 0.26 to 0.75 across, 0.23 to 0.55 down, the unit's symbol
without its frame - is drawn, 30 by 16 from the top of the line, and the pen moves on 30. A name
with no sprite draws nothing and still moves the pen. `confirmed`
(`reversing/findings/FINDINGS-productiontooltip.md`, section 7). A build queue line's tooltip uses
it (`productionscreen.md`, section 8).

*Ours:* a tooltip for every province is built,
where the original empties it for one the session does not simulate - none, in a campaign.

### 7.2 Over a port or an airfield

*From `reversing/findings/FINDINGS-seaair.md`, section 6.* **The picture of a port or an airfield answers as the base** (`CBaseTooltip`), asked in the order a click
asks: in the air map mode the large air base, then any counter, then the pictures - in the naval map mode the large naval base, the small pictures being off the map in those two (`airmap.md`, section 5). A port's words are `PORT` [mod] where nothing lies there; **where anything does, the
first fleet's counter tooltip stands instead** (section 7.1: all the fleets in the port), so `PORT` is shown only by an empty one. Then a line break and
`UNITBASEPROVINCE_INFO` [mod]: `$AMOUNT$` the ships there, `$DAILY$` the port's capacity to two places. An airfield's: the first unit based there's counter tooltip and a line
break, where there is one, and the same line - the wings based there, wherever they are, and the air base's working level. [exe: the shape.] Every country's, as a counter's;
the first unit is the first of `CMapBuildings.UnitsOf`, by its number where the original's turns with each click (*Ours*, `mapunits.md`, section 9).

### 7.1 Over a counter

**Over a counter the map's tooltip is the unit's own** (`reversing/findings/FINDINGS-countertooltip.md`;
`CUnitCounterTooltip`), the one on top of the stack under the mouse, and stands where a province's does, above the
minimap's corner. Built, read out of the original and tried with `--click`; it has not been reviewed in play.

**Which units** [exe]: a fleet in port the fleets in that port, an air unit at its base the units based there, anything
else the units in its province - less land units at sea, and fleets in port under a hovered land unit. **Every country's,
with no test of who sees them and no cap** - so an enemy known little of makes the player's own units beside it `?` too.

**The head line**, where any unit is listed: `@` and each owner's tag and a space, in order of first appearance; then
under 5 of what the player knows of the hovered unit (`mapunits.md`, section 3) `?`, else the best leader's name, or
`NO_LEADER` [mod] with none - going down the list, a unit's leader replaces the one so far where his rank is at least as
high and his skill higher, so it is not simply the highest ranked.

**The body** [exe: the forms and the thresholds; mod: each type's `priority`]:

    under 3:   "? £unknown", and nothing more
    otherwise a line for each brigade type among the units, in the unit database's order:
      8 and 9:  N £type and a strength bar for each brigade, a space after each five
      6 and 7:  N £type, a space before a count of two figures and not before one
      3 to 5:   ? £type where the type's priority is 6 or more, else ? £unknown - a line each

`£` and a name draw the type's counter (section 7). **`{` and two digits draw a strength bar**, that frame of
`GFX_tooltip_strength` [mod: interface/tooltipicons.gfx] - eleven frames of 16 by 20 - the pen moving 8; a brigade's frame
is the tenths of its most strength, cut, and full from 99% [exe], its most with the reserves' penalty.

*Ours:* the units in the order of the countries and then of each one's units, where the original's is the order they
entered the province, so of two leaders of equal standing which one is named may differ; and a bar stands 3 above its
line's top, where the original's place against the line was not read.

## 8. Placing the box

`confirmed`:

    if it stands above the point:   y = point.y - its height
    if x + its width  > the screen's width:   x = the screen's width  - its width
    if y + its height > the screen's height:  y = the screen's height - its height

Nothing keeps it off the left or the top edge.

**And nothing shortens a tooltip taller than the screen**: it runs off the bottom, and what is below cannot be read.
*An enhanced game's* (the fix `tooltip_scroll`, after BiceLib's `activateTriggerScroll`; `CTooltipScroll`): a box
with more lines than the screen has room for shows as many as fit and is moved through -

- **Alt and the wheel**, three lines a notch, and **Alt and the Up or Down key**, a line a press and another every
  130 ms the key is held; Down wins over Up. Alt is asked because the wheel alone is the list's or the map's under
  the tooltip; with Alt held over a scrollable tooltip the wheel is kept from them.
- **A line stands for what is left out**, above and below, each taking one of the lines there is room for:
  `OPENHOI_TOOLTIP_MORE_ABOVE` and `OPENHOI_TOOLTIP_MORE_BELOW` with `$COUNT$`, the mod's words; a yellow `...`
  where the localisation has none. BiceLib's has none below.
- **The place is kept while the text stays the same** and starts again at the top when it changes or the tooltip has gone; it stops where
  the text's last line shows.
- **Any tooltip**, where BiceLib's is a requirement's alone. A box with room for fewer than three lines is left be.

*Where a mod has the box in a look of its own* (section 3) **no tooltip is higher than half the screen**, or than the share of
it the theme's `number` token `tooltip_share` gives - its density another, nought or one the whole screen - and one with more
lines is scrolled in the same way, with or without that fix: the two lines that stand for what is left out are the mod's words,
and where they say how to scroll the player is told so in every tooltip that scrolls.

*Ours*, **a choice's tooltip beside its window** (`CTooltipBeside`), where the window says `tooltips = beside`
(`uilanguage.md`, section 11.3) - an event's, whose options' tooltips lay over the options. For the tooltip of a button alone:

- **On the side of the window with more room**, the right where they are even, 12 from it and level with the choice, moved up as
  far as it needs to stand on the screen. Its text is broken to the room there, and it may be as high as the screen, so that a
  long one is whole; only one with more lines than that is scrolled.
- **Where neither side has 280 units** - a narrow screen with a large interface scale -, or a table is wider than the side: over
  the window's text, its foot above the first choice; where the choices begin within 160 of the top, above the one pointed at or
  below it, whichever has more room.

## 9. The interface files' own keys

Every element of a `.gui` file accepts `pdx_tooltip` and `pdx_tooltip_delayed`, and a button
`tooltip`, `tooltipText` and `delayedTooltipText`. **Not one of these keys has a value in any file
of Their Finest Hour's or of BlackICE's**, so every tooltip a player sees is made by code. What
the original does with them (`reversing/findings/FINDINGS-tooltips.md`,
section 8):

- **`pdx_tooltip` and `pdx_tooltip_delayed` do nothing.** The original looks each up in the
  localisation as it reads the file - a key it lacks passed over **silently**, the complaint built
  and thrown away - and keeps the entry on the declaration, and nothing reads it back: every use of
  the two fields in the interface's code is a store. `confirmed` for that code; the game's own
  code outside it was not searched. Read past here, as there.
- **A button's `tooltip` names a text box of its own.** Where it is neither empty nor `NOTOOLTIP`
  (compared with case), the button is made with a text box built from the **top-level
  `textBoxType`** of that name (looked up without case), hidden. `tooltipText` and
  `delayedTooltipText` are localised once, as the button is made; `tooltip` is kept as written.
- **Over the button**, counted from the moment it went over: **past half a second and short of
  two**, the box is given `tooltipText`, placed at the button's corner **30 across and 10 down**,
  and shown; **past two seconds** it is given `delayedTooltipText` in its place, staying shown. Up,
  held down or switched off, the box is hidden and the count begins again. It is the interface's
  element and not the window's: drawn above it, apart from the screen's own tooltip, which a
  screen's code may give the same button besides. `confirmed`; that the corner is the button's
  place on the screen is `inferred`, as for the ordinary tooltip (section 5).
- **A button's `parent` passes both texts down** as it passes the sprite (`interface.md`,
  section 2): field by field, from the sibling of that name and then its parent's; where the chain
  ends with one still empty, `tooltipText` is `Please add Text` and `delayedTooltipText`
  `Please add Text To the delayTooltip`. Every `parent` of the two games' is a scrollbar's end
  button naming its slider, so those buttons carry the placeholders - shown nowhere, their
  `tooltip` being empty. `tooltip` itself is not passed down.

*Ours:* all of it, by the `textBoxType`'s own drawing. A `tooltip` naming no top-level
`textBoxType` is reported and shows nothing; the original makes the box from a `defaultTextBox`
none of its files declare, saying `ERROR: The textbox didn't exist` and the name - what then
happens without one was not read.

## Kept as read, though they look odd

1. **The delay is anywhere from nothing to a second** (section 4).
2. **Nothing keeps the box off the left or the top of the screen** (section 8).
3. **A headquarters too weak to fight is told nothing** on enemy ground, and its fuel is not
   asked about either (section 7).
4. **An occupied province's flags are the holder's and then the owner's**, though the owner's
   name is the one beside the province's (section 7).

## Not built

- ~~**The console's `tooltips`**, which turns every tooltip off and on, and its tooltip debug,
  which adds a province's tag and number: there is no console.~~ Built with the
  console: `debug tooltips` and `tooltipdebug` (`console.md`).
- **What each screen's tooltips say.** The map's is built (section 7), the top bar's
  (`topbar.md`, section 14), the production screen's (`productionscreen.md`, section 8), the
  technology screen's (`technologyscreen.md`, section 9), the sliders' (`sliders.md`, section 6),
  the four builder windows' with the practical icon's (`builders.md`, section 11), the unit
  panel's (`unitpanel.md`, section 10), the deploy menu's (`mapunits.md`, section 10), the orders
  windows' (`fleetsandair.md`, section 8), a battle's (`combatview.md`, section 12) and the leader
  window's (`leaders.md`, section 13). Every screen built has its tooltips; a new one comes with
  its own.

## Not established

- ~~**What the minimap does to the map's tooltip.**~~ Answered: the tooltip stands over the minimap's
  corner wherever the mouse is, which is why the screenshot of the original has it there (section 7; `minimap.md`).
- How the original breaks a tooltip's lines - at spaces, as a text box's own are broken here.
- How it draws a text box's texture (section 1).
- Where the original puts the box's text inside it; the box here is its text with the border
  all round.

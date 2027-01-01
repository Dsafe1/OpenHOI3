# The interface: what the original's files say, and how they are put on screen

How the original reads its interface files and turns them into what is on screen, written
as rules this project can implement. No addresses and no offsets. Each rule says how sure
it is - `confirmed`, `likely`, `inferred` in the fact base's vocabulary - or **measured**,
meaning counted on 2026-10-08 over the 58 interface files an install of Their Finest Hour
ends up with, or seen in a screenshot of this project drawing them. Where this project
chooses its own behaviour the paragraph is marked **Ours**.

Sources: `reversing/findings/FINDINGS-gui.md` (the registries and the lookup),
`reversing/findings/FINDINGS-guicontainers.md` (the keys a window takes),
`reversing/findings/FINDINGS-guistatic.md` and `reversing/findings/FINDINGS-guilive.md`
(how a live window keeps its children), `reversing/findings/FINDINGS-text.md` (fonts), and
`reversing/findings/FINDINGS-topbar.md` (the orientation keywords, frames, and how a text
box is set).

What a particular screen puts in its elements is that screen's own spec: `topbar.md`.

## 1. The files

- **`interface/*.gui` holds layout and nothing else.** `confirmed` Each file is one or more
  `guiTypes = { ... }` blocks holding elements. What a window *does* is in the game's code,
  which finds elements by name (section 4).
- **`guiTypes` is the only key the original reads at the top of a file.** `confirmed` Any
  other is dropped without a word, so a file that opens with a `windowType` loads nothing.
- **`interface/*.gfx` names the pictures.** `confirmed` A `spriteTypes` block declares
  sprites - a name beginning `GFX_` by convention, a texture, and for a sheet its number of
  frames - and a `bitmapfonts` block declares fonts. An element names a sprite or a font;
  it never names a file.
- **A file in a higher layer replaces the file of the same name below it, whole.** `measured`
  The base game has 53 and Their Finest Hour 36, of which 31 replace one of the base
  game's and 5 are new; 58 are left.
- **Names are compared without regard to case, and a second element of a name takes the
  place of the first.** `confirmed` The first is leaked and nothing is said. The 58 files
  have no such pair at the top level; BlackICE has three.
- **In a quoted string a doubled backslash is one, and a single one is one too.**
  `measured` The files write paths as `"gfx\\interface\\x.dds"`, and here and there
  forget to double: `"gfx\mapitems\strategic_resources\\x.tga"`,
  `"gfx\\pictures\tech\\noimage.tga"`. Both name files the install has, and the game
  shows them, so a backslash before an ordinary letter is not an escape. This was read
  as one until the production screen's strategic resources came out blank.

## 2. The kinds of element

`measured` for the counts, over the 58 files.

| keyword | how many | what it is | drawn here |
| --- | --- | --- | --- |
| `guiButtonType` | 972 | a sprite that can be clicked, with a caption | yes |
| `iconType` | 843 | a sprite | yes |
| `instantTextBoxType` | 777 | a box of text | yes |
| `positionType` | 400 | a name for a pair of numbers; nothing to draw | - |
| `windowType` | 358 | a box of elements, windows among them | yes |
| `textBoxType` | 341 | a box of text | yes |
| `listboxType` | 128 | a scrolling list the code fills | yes |
| `checkboxType` | 99 | a button that stays down | yes |
| `scrollbarType` | 34 | four buttons and a range | yes |
| `shieldtype` | 22 | a country's flag in a frame, in a dialog - an icon on a masked shield sprite | yes |
| `OverlappingElementsBoxType` | 21 | a row of things that may overlap | yes |
| `editBoxType` | 21 | text the player types | shown; typed in where a screen makes it editable (section 8) |
| `eu3dialogtype` | 15 | a window that may also hold shields | yes |

Three more child keywords are read by the original and used by no file of its own or of
BlackICE's: `3dButtonType`, `multiSpriteButtonType`, `threeDguiType`. `confirmed`

**A button's words show only on a text sprite.** *Measured*: a `guiButtonType` whose sprite is declared as a plain
`spriteType` draws no words of its own - not its file's `buttonText`, nor any the code gives it - where one on a
`textSpriteType` does. Screenshots of the original: the research queue's stop button
(`cancel`, `buttonText = "--"`, a plain sprite) shows no "--", and the intelligence screen's `target_priority` (a plain
sprite, `SEND_SPY_PRIORITY`) shows its words once - the label beside it, `target_priority_label`, saying them; Their
Finest Hour's file has the button's text sprite commented out. Of Their Finest Hour's buttons with words, 205 are on text
sprites and 26 on plain ones; of the screens built, the plain ones are those two and diplomacy's `select_button`. The
routine was not read; the rule is the screenshots'.

**A button on a text sprite with no font draws nothing at all, and is never under the mouse.** `confirmed` for the
drawing, `inferred` for the mouse (read in `reversing/findings/FINDINGS-guistatic.md`, section 6). A text
sprite's picture is the texture its text is rendered into. A button whose text or font is empty makes its picture from
the sprite alone, and passes its `buttonFont` as the font to render it with; an empty one renders nothing, so the object
has no texture, draws nothing, and its shown size stays nought, which is what the mouse is tested against. Setting the
button's text afterwards renders only with a font, and the button's is none. In the base game and Their Finest Hour no
button is so (309 on text sprites, every one with a font); **BlackICE's `faction_symbol_big_button` is the one**, its
`GFX_sort_axis` a `textSpriteType` and its `buttonFont = ""` - "effectively disables it without a trace", its file says -
so its three faction sort buttons on the diplomacy screen, which it moves over the country list's columns, are not
there in the original, and a click there reaches the row. *Ours:* `CButtonCaption.DrawsPicture`, by the type's font;
what the original does where code gives such a button a sprite of another kind or a font later was not read.

**What a window takes.** `confirmed` Fifteen keys of its own - `size`, `position`,
`fullScreen`, `parent`, `priority`, `background`, `moveable`, `verticalScrollbar`,
`horizontalScrollbar`, `horizontalBorder`, `verticalBorder`, `click_to_front`,
`orientation`, `upsound`, `downsound` - and thirteen kinds of child. Every element of any
kind also takes `name`, `dontRender`, `pdx_tooltip`, `pdx_tooltip_delayed` and `scope`.

**What the other kinds take is not read out of the original.** *Ours:* the keys each kind
is given somewhere in the 58 files are the keys it takes here, and any other is reported.
A mod that uses a key the base game never does will be told so and may be right.

**Keys and keywords are matched without regard to case.** `inferred` The files write
`Orientation` and `orientation`, `listboxType` and `listBoxType`, and both work in the
original.

**A key an element gives twice leaves what the second said.** `inferred`: the original
reads an element a key at a time, each into its own place, so a later one writes over an
earlier (`reversing/findings/FINDINGS-guicontainers.md`). It matters once in the base
game: `brigade_entry_3`'s `select` button has `position = { x=0 y=4 }` and then
`position = { x= 3 y = 0 }`, and the line it is the ground of sits at the second - drawn
at the first it was "a little too low and left" beside the original (found in testing;
`reversing/findings/FINDINGS-builders.md`, section 6). Elements declared
inside an element are each their own, however many share a keyword.

**A `format` in quotes is not taken, and the one before it stands.** *Measured*, not read: the
reorganise row's `subunit_strength` gives `format = left` and then `format = "right"` - the only
two quoted formats in the base game - and on a screenshot of the original's window
its men stand to the left, just after the box's corner, where the second would have put them past
the row's end (`reorganise.md`, section 2). The original's reading of the key was not opened; a
format word is taken to be matched as a word, which a quoted string is not.

**Nor is `format = center` on a `textBoxType` or a `guiButtonType`**, and there too the one before it stands -
the default where there is none, left for a text box. `confirmed`, read off the loaders
(`reversing/findings/FINDINGS-textdraw.md`, section 1.1): the words are tokens, `centre` one and `center` another, and
those two kinds' readers take `left`, `right` and `centre` alone, setting nothing for any other word, while an
`instantTextBoxType`'s and an `OverlappingElementsBoxType`'s take `center` as `centre`. Their Finest Hour writes
`center` 51 times, every one on an instant text box. BlackICE's espionage screen gives it on `label_free_spies`, a
text box 256 wide over a counter 80 wide: the original sets "Free Spies" left, over the counter, where centred in the
box it ran into the country list. [exe]

*Ours, and stricter than the original:* a top-level key that is not `guiTypes`, a keyword
that is no kind of element, a key a kind does not take, a key given twice, and an
orientation or a format that is not a known word are each reported, once for each kind
of complaint with a count. The 58 files give six of the fourth - the position above, a
`format` on a text box in two files and four of a window's keys in `metaserver.gui` -
and none of the others.

**Three kinds hold what the code puts in them**, and the files say only how. The list box
has been read out of the original. The other two have not; each of those is drawn here
by the plain reading of its declaration, and is *ours* until it is - **which is what the
list box was, and it was wrong**: its lines were spaced and cut off where the original
does neither.

- **A scrollbar** has a `size`, a range - `minValue`, `maxValue`, `startValue`,
  `stepSize` - a direction (`horizontal`) and four buttons declared inside it, which its
  `slider`, `track`, `leftbutton` and `rightbutton` keys name. A button at each end, the
  track stretched between them - a cornered tile keeps its edges - and the slider on the
  track where the value puts it: **the track runs from the end of one button's box to the
  start of the other's, and the slider's room starts at the foot of the upper button's box**,
  each button measured whole. `confirmed`, read
  (`reversing/findings/FINDINGS-scrollbar.md`, section 5). *Ours:* **the track is drawn on under
  any lines of an end button's picture that are wholly transparent on its side**, the room
  left as it is. The base game's two arrows each have an empty last row, which at a bar's top
  lies between the arrow and the track, and drawn as read it left a line of whatever is
  behind the bar there - the map, beside the multi-unit panel (reported). How the
  original's drawing fills it is not read. The slider is dragged and a click on the
  track brings it to the mouse. `likely` the original holds the four numbers in
  thousandths, so a step is never less than one.
  **An end button** was read after an account of the original - "You can hold
  the mouse button for them to continue changing the value. Holding CTRL speed that up
  considerably" (`reversing/findings/FINDINGS-scrollbar.md`). `confirmed` unless said:
  - **a press** moves the value by the declared step, except that **a step of exactly a
    thousandth counts as ten** - the sliders' `0.001` moves 0.01 a press - **with Shift down
    ten times that**, 0.10, **with Ctrl a hundred times**, 1.00, and with both a thousand
    times, 10.00. The original asks the two keys by number: that the one is Ctrl is `likely`,
    the builder windows' tooltip naming the same number Ctrl, and that the other is Shift is
    settled: "Its shift.";
  - **holding it** repeats the press. The first frame starts a clock; on each frame after,
    **the whole time held is counted out in 0.15 s, a press for each** - nothing for 0.15 s,
    then a press a frame, then two, and so on. So it goes faster the longer it is held,
    **and faster at a higher frame rate**: both the original's, kept. Letting go stops it;
  - *Ours:* a list box's bar moves a line a press, as the original's does, whose bar counts in
    lines where this one's runs from nought to one; the original's own step rule then applies
    to the line. **Which end of a bar that runs up and down adds is not settled**: a flag the
    original's scrollbar is given reverses its two buttons, and what sets it was not read -
    the sliders, across, take away on the left as here.
  **A bar that runs up and down has its `leftbutton`, and its least value, at the
  bottom.** `measured`: the list boxes' scrollbar gives its `leftbutton` the picture
  of an arrow pointing down and its `rightbutton` one pointing up, and in the original
  the arrow at the top points up (reported on seeing them the other
  way round here). So the file's sprites are not swapped, as this project's readme said
  for a long time; the bar is read from the bottom. A list is at its top when its bar
  is at its most.
- **A list box** has a `size`, a `spacing` and the name of a top-level scrollbar, **and
  lays what is put in it out in rows.** `confirmed`, read
  (`reversing/findings/FINDINGS-listbox.md`); before the reading this was drawn by the plain
  reading of the declaration, which was wrong in three ways.

      rows  = the box's height / the height of the line last put in, cut to a whole number
      shown = `rows` lines, from the one the scrollbar is at
      each goes one FIRST line's height under the one before, the first at the top

  - **A box shows a whole number of lines.** One with no row is not drawn at all.
    Nothing is cut off at the box's edge, top, bottom or side, and there is never half
    a line at the bottom.
  - **A list emptied and filled anew starts at its top; a few screens put theirs back where it was.** `confirmed`,
    read (`reversing/findings/FINDINGS-listbox.md`, section 6): emptying a list sets its scrollbar's range
    to nought, which pulls the value to its first row, and filling it again leaves it there (`CGuiListBox.Clear`). A
    screen that keeps the value before emptying and sets it again after brings its list back where it was
    (`ClearKeepingPlace`), as near as it has entries for: **the production screen's four lists, the research queue,
    the intelligence screen's production list, the diplomacy screen's `diplostatus_list` and action list, the message
    log, the order of battle browser, the expeditionary force dialog's unit list, the reorganise window, the deploy menu
    and the outliner** - every other list starts at its top when it is made again, the politics screen's choice of a
    minister among them, and the diplomacy country list when a tab makes it again. A list that is not emptied keeps its
    place, the screen shown again or not. An explicit scroll (`ScrollTo`, `ShowLast`) still wins. *Ours:* a list that
    can run to hundreds of lines is put in its new order with `Arrange`, which keeps the rows still in it and keeps its
    place as `ClearKeepingPlace` and a fill would - the build queue's (`productionscreen.md`, section 6) and the research
    queue's. A declared list of `uneven` rows (`uilanguage.md`) keeps its place by its offset, held for two frames while the
    new rows come out as high as they are; until 2027-01-01 it was not kept at all, and such a list jumped to its top. **At first
    every list kept its place** (*ours*, asked for on seeing the research queue jump to its top at
    every change - which the original does not do, the queue being one it puts back); a player saw the minister
    choice remember where the base game's starts at its top.
  - **A list's scrollbar is never stopped by what holds the list.** A list told whether to take
    the mouse hands it to its rows and keeps it in a byte of its own, which none of its own methods
    reads; its scrollbar is not told. So where a screen's automation stops a window taking the
    mouse, a list's bar and the wheel still move it. `confirmed` (the record's
    `GuiListbox_SetTakesMouse`; `reversing/findings/FINDINGS-frontend.md`, C.4). Here the bar is
    never greyed through the list (compatibility.md, entry 19).
  - **The scrollbar stands at the box's top right, moved by `offset`**: at x = the box's width + the
    declaration's `offset` x, y = its `offset` y; with no `offset`, at the right edge and the top. `confirmed`, read
    (`reversing/findings/FINDINGS-listbox.md`, section 5). The base game's five `offset`s are all nought;
    BlackICE moves seven bars with it, among them the diplomacy screen's (y -14 and -6) and the outliner's (x -16).
    *Mod-able*: the `.gui` file.
  - **A list box's `priority` and `step` (or `spacing`, the same field) do nothing**, and **`allwaystransparent`**
    keeps the box's background off the original's list of pictures the mouse is found on - inferred, that list's reader
    not found. Here a list box's background never takes the mouse, whatever the file says, which is the original's with
    the key - *Ours* for a box without it. Read in `reversing/findings/FINDINGS-guikeys.md`, section 5.
  - **A button's sprite** is `quadTextureSprite` or `spriteType` - one field, the later standing - and **`parent`**
    fills one left empty from the sibling of that name in the same window or scrollbar, found without case, and that
    one's parent after it, until it lacks nothing or the chain comes straight back; a parent the container does not
    hold is reported, where the original reads through nothing. `tooltipText` and `delayedTooltipText` come down the
    same chain, field by field, and a chain ending with one still empty gives the original's "Please add Text" - the
    scrollbars' end buttons, every one of the 22 `parent`s in the base game, come by it, and show it nowhere: what
    the two texts are for is a button's own tooltip box (`tooltips.md`, section 9). A button's **`scale`** is
    applied only to a picture code hands it later, so its own sprite is drawn at full size; it is read and not used
    here. An icon's **`buttonMesh`** is its `spriteType` under another name, and a scrollbar's **`priority`** is read by
    nothing. `confirmed` (`reversing/findings/FINDINGS-guikeys.md`, sections 1 to 4).
  - **A line wider than the box is drawn whole, past its edge** - and past its window's: nothing in the original's
    interface clips one object to another (read in `reversing/findings/FINDINGS-listbox.md`, section 4).
    Its draw list can scissor an object, but the rectangle it would cut to is only ever zeroed and no object is
    ever flagged for it; a list box hides and shows whole lines and makes no picture of its own; and an
    `instantTextBoxType` draws every glyph it has laid out with no test against any rectangle (section 6). The one
    cut there is is a `textBoxType`'s own picture (section 6), which is the box's and not its list's. So the
    technology panel's effect lines, laid out to 330 less an `O`, stand up to about 11 units past their 310-wide
    list (`technologyscreen.md`, section 7). `inferred` as a whole: every direct store to the flag is accounted
    for, and one through a computed pointer cannot be ruled out by a scan.
  - **`spacing` plays no part.** Lines touch. The files are written to it: the build
    queue's box is 280 high and its lines 40, the needs' 176 and 44, the convoys' 132
    and 22 - seven, four and six lines exactly, each with `spacing = 2` beside it.
    `measured`
  - **Nothing but the box's height limits it.** A box higher than the frame drawn for it
    shows lines past the frame: `builders.md`, section 10, has the one that matters.
  - **Scrolling is by the line.** The scrollbar appears when there are more lines than
    rows and has a step for each line that has none.
  - The first line starts, both ways, at the first of `borderSize`'s two numbers.
    `likely`; every list drawn here gives nought.

  Two lists in the whole game go by their lines' own heights instead, with `spacing`
  between them: one made as the game is entered, which is not drawn here, and **the list
  a selected unit's panel is made of** (`unitpanel.md`), which is. In that mode each line
  goes straight under the one before it, **touching it**, and all are shown. *Measured*
  on a screenshot of the original's unit panel, whose every
  entry begins on the row after the one before ends - though its list declares a
  `spacing` of 2, and the routine was read, as `likely`, as putting the spacing between
  them. **Where they do not all fit** - the total of their heights above the box's height less its border - the
  original shows the list's scrollbar, if the file names one, and lays the entries out from a share of what does not
  fit: from = (total + 2 x border - the box's height) x the bar's value, in single precision. An entry beginning above
  `from` is hidden whole, even where it runs on below it; one beginning at or past `from` + the box's height less both
  borders is hidden; the rest go from the border down, touching, and one whose foot runs past that height is hidden too.
  Switching a list to its entries' heights gives its bar a range of nought to one in hundredths, at nought, its top -
  so an end button moves a hundredth of what does not fit. **With no bar the share is nought**: the entries from the top
  that begin in the box, the rest hidden, and nothing scrolls - **which is the unit panel's case in the base game and in
  BlackICE**, whose list, 1200 high, has its `scrollbartype` line commented out. Built (`CGuiLayout.ByHeights`),
  read on the listing (`reversing/findings/FINDINGS-listbox.md`, section 3), by the decision to keep the
  original's rule over scrolling the panel to the screen. The routine puts its gap before every entry - and in the
  total, a gap less one for each entry - where the panel was measured touching, so the gap is taken as nought here, as
  before. *Ours*: a notch of the wheel is one hundredth, as a press of the bar's end button.

  *Ours:* the scrollbar stands along the box's right edge, as long as the box is high,
  and a notch of the wheel is a line.
  **The box takes no click itself; only what is in it does.** `inferred`, from what has
  to work in the original: the builders' `stats_pos` is one line in a box 533 by 620 that
  lies over the buttons that order and close, and those are pressed through it. Here
  the box had taken every click in its rectangle, and at first none of those
  buttons could be pressed. *Ours:* the wheel scrolls the list the mouse is over,
  whatever of it the mouse is on, a line's own button included.
- **A box of overlapping elements** has a `size`, a `spacing` and a `format`, and **lays its row out as the
  original's** - read (`COverlappingLayout`; `reversing/findings/FINDINGS-guicontainers.md`, section 5)
  [exe]: the step is the smaller of the first element's width with the spacing and the box's width less that width,
  **shared by the count, not one fewer**, so a row closes up before it would overrun; centred, it starts half the box
  less half of count steps; left, at nought; right, it runs back from the last element, from the box's width less the
  element's and plus the spacing; each place is the step times its number, rounded. BlackICE's seven practicals in
  the division designer's 255-wide box step 31.9 where they stepped 35 and ran out of their frame, which a player
  found. Until then this was *ours*: the spacing between them, closed up only once wider than the box.

## 3. Where an element goes

- **A position is in whole units, measured from the point of the parent the element's
  `orientation` names; the element's upper left corner is that point plus the position.**
  `inferred` from the files, which fit it everywhere looked: a button `x = -25` from
  `UPPER_RIGHT` sits 25 in from the right edge, and a window of 1120 by 768 at
  `x = -555, y = -330` from `CENTER` sits about the middle of the screen. Not read out of
  the original.
- **There are seven orientations and the word is compared exactly.** `confirmed`
  `UPPER_LEFT`, `UPPER_RIGHT`, `LOWER_LEFT`, `LOWER_RIGHT`, `CENTER`, `CENTER_UP`,
  `CENTER_DOWN`. **Anything else - a misspelling, lower case - is the upper left.** The 58
  files use six of them 1922 times and never get one wrong. *Ours:* the same, and reported.
- **Nothing in the files is tied to a screen size.** `measured` 249 of those 1922
  orientations are something other than `UPPER_LEFT`, and the largest fixed window is 1120
  by 768.
- **`fullScreen = yes` makes a window the size of the screen, whatever `size` says.**
  `likely` The top bar declares 2048 by 100 and the original holds the screen's size for
  it.
- **An icon, a button and a checkbox have no size in the file: they are the size of their
  texture**, or of one frame of it. `measured` About 1,900 elements.
- **A text box is `maxWidth` by `maxHeight`.** `inferred`
- **A window draws its background, then the children its file declares in the order it declares them, all kinds
  together - child windows among them - and then whatever code attaches to it, in the order attached, each over
  everything before it.** `confirmed` (read in `reversing/findings/FINDINGS-guistatic.md`, section 6). What
  draws is a tree of drawn objects, each window's under its own node, walked a parent before its children and children
  first to last; attaching an object puts it last among its parent's children, and attaching it again moves it to the
  end. The window's constructor attaches its background and then each declared child, in declared order; a window or
  element code attaches later (`AttachChild`, `AttachSubWindow` - the diplomacy screen's faction sort windows and faction
  boxes) goes after all of them. The original's two lists of children - declared elements and attached ones - are what
  it finds and shows children by, not the draw order. A list box's rows and then its scrollbar are drawn under the
  box's own node, so where the box was declared, the scrollbar over the rows; bringing a child to the front, as the
  diplomacy triangle does with the chosen country's marker, attaches it again. **So does giving an icon a sprite**
  (`CIcon::SetSpriteType`: the old picture destroyed, a new one made by the graphics' make-display-object and attached
  last), the same sprite again too, so an icon whose sprite code sets draws over its siblings from then on
  (`CGuiIcon.SetSprite`). BlackICE's division designer shows it: each brigade type's counter is given
  its sprite after its size mark is made and covers the mark's "III", which a player found drawn here. **A picture
  handed to an icon is not raised**: the province view and the combat window make a picture object - a province's own
  picture in the shape of `GFX_terrainimg_plains`, or the terrain's sprite - and give it through the icon's
  display-object slot, which destroys the old picture and puts the new one where the old one stood
  (`reversing/findings/FINDINGS-guistatic.md`, section 6.4). So BlackICE's `owner_flag`, declared after `terrain` and
  laid over its left edge, stays on top (`CGuiIcon.SetPictureSprite`; at first the picture was
  raised over it and the flag was gone). The new picture takes the old one's place **even where its sprite is the one
  the icon has already**: a plains province with no picture of its own, chosen after one that has, shows the plains.
  A window code makes by name with no
  parent is a window of its own over every window made before it. **A press on the background of a window declared with
  `eu3dialogtype` raises it over all of them** [exe], whatever the file says; a `windowType` would be raised so by
  `click_to_front`, which no file of the base game, Their Finest Hour or BlackICE sets
  (`reversing/findings/FINDINGS-guistatic.md`, section 6.5). Built so for every such dialog (`CGuiWindow`,
  `CRaisedDialogs`): as it opens it leaves the panel, screen or menu that asks it for a place in front of everything, but is
  still that one's - hidden and gone with it - and a press brings it in front again. A message's popup alone comes up behind
  (`messages.md`, section 4). A country screen or the menu opened later, and a new event's window, go over the dialogs, but
  never over a dialog of their own. *Ours*: a panel opened later, and a dialog that names no background, come up under them,
  where the original has the newest in front. **Nothing is cut at a window's edge**
  (`reversing/findings/FINDINGS-listbox.md`, section 4), so BlackICE's diplomacy picture, 1280 wide at -85 in a window
  of 1120, is drawn whole. *Ours:* Godot draws a control's children in order, so a window built from its file and then
  given children by a screen is already the original's. At first this said the original kept one list of
  children; that gave the same order for what a file declares and was wrong as a reason.
- **The child a window names as its `background` stands at the window's corner, whatever
  position it declares.** It is always a button, usually one named `Background`. **A
  cornered-tile sprite fills the window, repeating; a plain picture keeps its own size and
  is not stretched.** A cornered tile that declares a `borderSize` keeps its corners and repeats
  its edges and its middle between them - the dialogs' 282-pixel art is three cells of 94, and
  repeated whole it leaves a seam of its transparent edge. Thirteen windows have one, the
  dialogs among them, and none was built before the leader window's confirmation;
  `measured` on that screenshot alone. `measured` on the files and on the orders
  windows, 2026-10-09:
  - of the 41 windows of the base game that name a background, 26 have a cornered tile and
    15 a plain picture, and **not one of the 15 pictures is the size of its window** - the
    brigade view's is 400 by 632 in a window declared 1024 by 768;
  - `naval_unit_order` is declared 400 by 400 with a picture 302 by 502 placed at -8, -12.
    Drawn at the window's corner in its own size, every element of the window lands on the
    art: the rows of the list on its ruled lines, the two figures in their dark slots, and
    the two buttons with the same margin either side. Stretched to the window, or put at
    -8, -12, they do not.
  Before that was measured this said the background fills the window and anything but a tile is
  stretched, which was `inferred` from running the original's main menu in an earlier
  iteration of this project, where every background is a tile.

*Ours - the scalable canvas.* A unit in a `.gui` file is one unit on a canvas 1920 by 1080,
which is scaled to the screen; an orientation becomes an anchor, so an element stays with
the corner or centre it named when the screen is a different shape. Nothing is rewritten
on disk. **Measured:** the top bar drawn at 1920 by 1080 and at 2560 by 1440 from the same
files, with nothing in it placed by hand.

## 4. Names are the contract

- **The game's code finds a window's elements by name.** `confirmed` Buttons, text boxes
  and icons are each asked for separately, by the name the file gave them, case ignored.
- **So a mod may move, restyle or re-skin anything, and may not rename it.** A screen that
  asks for a name its window does not have gets nothing. *Ours:* the log says which name,
  and the screen carries on without it.
- **Where two text boxes of one window share a name, the later is the one found.**
  `confirmed` For buttons and icons it is not established; *ours* finds the first.
- **A top-level element is found in one registry of every file's**, a window inside a
  window only through its parent. `confirmed`
- **A `positionType` is read by the code for its two numbers**, to place what the code
  builds itself: where a list of units starts and how far apart its rows are, for one.
  `confirmed`

## 5. Sprites, frames and flags

- **A `tileSpriteType` is a quad of its declared `size`, the texture repeated across and down a whole number of
  times** - the declared size over the file's, in integer division - each copy stretched to fill. `confirmed`
  (`reversing/findings/FINDINGS-buttonstatefx.md`, section 7). The quad is built up from its foot (y up), and the foot
  is placed by the file's own height, as a plain sprite's would be, so a quad declared taller than its file rises
  above where the file would start: `measured` on a screenshot of BlackICE's backdrop in the original, the
  size the original places a tile sprite by not read. Only the `topcolor_*` backdrops use it (`countryviews.md`,
  section 6): the base game's, 64 by 512 declared 2048 by 512, repeat 32 times across at their own scale;
  BlackICE's, declared 2048 by 1000, 32 across and once down, 1000 over 512 being 1, stretched to 1000 high
  (`CTileSprite`, `CGuiIcon`).
- **A texture named `.tga` is its `.dds` wherever one exists, and the `.tga` only where
  none does.** `confirmed` (`reversing/findings/FINDINGS-textureload.md`). The original
  swaps the first `.tga` in the name for `.dds`, asks whether that file exists, and opens
  it if so and the name as written if not. Four things follow:
  - *It goes one way.* A name written `.dds` is opened as written and never looked for
    as a `.tga`.
  - *It is over every layer at once.* `likely` A `.dds` in the base game is found before
    a `.tga` in an expansion or a mod is looked at, **so a mod's `.tga` does not replace
    a picture the base game holds as `.dds`.**
  - *It is lower case and the first found.* A name written `.TGA` is opened as written.
  - *Nothing else is known*, `.png` included.

  Their Finest Hour names 652 textures `.tga`; most exist only as `.dds`. Three exist as
  both and differ: `select_ship_button`, where the `.tga` is an older picture 60 wider
  that runs over the ship builder's frame - which is how this was found, the lines
  seen in testing to overflow here and not in the game - `divdesigner_listbutton2`, a row
  higher, and `gfx/test/factions`. `measured`

  *Ours:* a name no layer has under either extension is then tried with the others,
  `.png` among them, where the original reports the file missing and draws nothing.
- **A file found is read by what it holds, not by its name.** `likely`: the original
  loads its textures through D3DX, which goes by a file's content, and draws every picture
  of BlackICE's below - kinds Their Finest Hour has none of but two small odd-sized DXT3s,
  so they were not met before BlackICE was played. BlackICE names 11 TGAs `.dds` - the SS small counters
  and one leader counter - and three JPEGs `.tga`. So `CTextureSniffer`
  (`lib/OpenHOI3.Content/Textures`) tells a DDS, a PNG, a JPEG and a BMP by the mark each
  begins with, and a TGA, which has none, by a header whose every field a TGA can have;
  anything else is reported and drawn as nothing. **Which decoder reads it is then decided
  from its header, before any is asked**, so that Godot's own is never handed a file it
  would refuse or misread and has nothing to warn of (`CTextureManager`):
  - *Godot's own*, as it always was, for a DDS in DXT1, DXT3 or DXT5 of whole 4 by 4
    blocks or of 24 or 32 bits a pixel, a TGA, a PNG, a JPEG and a BMP - with the three
    things done to a DDS before or after it that the map needed: a DXT1 with see-through
    texels decoded here (`mapdraw.md`, section 6), a DDS whose chain of smaller copies is
    short read for its full size alone, and a compressed picture whose size is not a power
    of two set to its nearest colours of five, six and five bits (`CRecompression`; ibid.).
    Every texture of Their Finest Hour's but two goes this way, and comes out as before.
  - *Ours*, `OpenHOI3.Content.Textures`, the image handed to Godot whole and its smaller
    copies made again where the file had a chain:
    - **an uncompressed DDS of 8 or 16 bits a pixel** (`CMaskedPixels`), by the masks its
      pixel format gives and never a guess at the layout - BlackICE's 995 counters and
      icons are A1R5G5B5 and its 16 cut-unit counters A4R4G4B4, and 565, X1R5G5B5 and
      X4R4G4B4 are read the same way. A channel of fewer than eight bits is widened by
      repeating its bits from the top, as Direct3D widens one; grey comes from the red
      mask, a format of alpha alone is black, and alpha comes from its mask only where the
      format says it has alpha, so an X format is solid. Godot read the 1555 files short,
      "Reading less data than requested", and the 4444 ones itself;
    - **an 8-bit palette** - BlackICE's `intel_tab_ministers` and `intel_tab_production`:
      256 entries after the header, red, green, blue and a fourth byte taken for alpha, as
      Direct3D 9 takes a palette entry's flags; the one entry of each of the two with a
      nought there is white and clear;
    - **a DXT1 to DXT5 picture whose width or height is not a whole number of blocks**
      (`CDxtBlocks`) - 32 of BlackICE's: 23 DXT1s, every one with see-through texels and
      so decoded here already, and 9 DXT3s, `selected_brigade_red1` (291 by 27) and
      `cgm_diplo_bg` (431 by 250) among them, two of them Their Finest Hour's own
      `combat_divider` (2 by 128) and `tech_level_circle` (1 by 1). The header's linear
      size is right for the real size; Godot works it out otherwise, refused five of the
      nine and warned over the other four. Decoded block by block, the texels past the edge left out, rather than the
      header widened to the next whole block and the picture cropped back: that would
      still hand Godot a file outside the format's rule and a crop of a compressed image
      unpacks it anyway, where a decoder of our own is a few lines beside the see-through
      DXT1's, takes nothing from Godot and is tested as plain .NET. A colour is widened
      and the thirds worked as for the see-through DXT1; DXT3's and DXT5's colour blocks
      always have four colours. One whose size is not a power of two is then set to its
      nearest colours as Godot's are - the same reasoning, D3DX compressing it afresh;
    - **a colour-mapped TGA whose map is not of 24 bits** (`CTgaDecoder`) - BlackICE's
      portrait `L600780`, whose map is of 32, which Godot's loader refuses.
  `--texturecheck=folder` reads every `.dds`, `.tga` and `.png` under a folder this way and
  prints each that fails, with the reason, each that Godot logs anything over, and the
  counts; `--textureout=folder` beside it writes each picture read as a PNG to look at.
  BlackICE's 45,846 were read, where 22 had failed and 999 had Godot warn, and
  the install's 22,089 and Their Finest Hour's 374 as before, the two odd DXT3s with no
  warning now. *Inferred*, not measured: that our thirds give the GPU's colours to the
  unit in the two Their Finest Hour DXT3s, which Godot left compressed for the GPU - 27 of
  `combat_divider`'s 256 texels are thirds.
- **A frame is the texture's width divided by `noOfFrames`.** `confirmed` as the
  declaration; so a sharper texture needs no change to any file. *Ours:* frames are worked
  in fractions of the texture throughout.
- **A button's frame number is counted from one.** `likely` The speed indicator has six
  frames and is set to 1 through 6; the bar behind the date has two and is set to 1 or 2;
  a technology folder's button has two and is set to 2 when chosen and 1 when not. What
  0 does is not known; *ours* draws the nearest frame that exists.
- **An icon's may be counted from nought.** `likely` The bar that shows a theory or a
  practical has 21 frames, the first empty, and is set from 0 to 20
  (`technologyscreen.md`, section 5). *Ours:* it is drawn so; other icons' frames count
  from one. The Strategic Effects window's strip was taken for a second such icon, and
  was corrected on a look at the original: it counts from one
  (`strategiceffects.md`, section 3).
- **A `progressbartype` is a bar that fills from the left**, drawn
  through the effect its sprite names - `progress.fx` - translated for the canvas
  (`reversing/findings/FINDINGS-progressfx.md`), `confirmed`: `ColorProgress` where both
  its pictures load, the first over the part filled and the second over the rest, and
  `tec0` where either does not, its `color` and `colortwo` instead; the split where u
  reaches `CurrentState`, the share in hundredths over 100. An icon whose sprite is one
  takes the bar's `size` and is set in hundredths, capped at 100. A colour is read as the
  original reads one: each of r, g and b over one divided by 255 on its own, the alpha
  one unless a fourth number is written, and then taken as written - so `org_bar`'s
  `{ 0 0 0 0 }` is clear. `horizontal = no` turns u up the bar, filling it from its foot.
  **Both pictures are drawn upside down**, and the reading says why: the original's quad
  has v nought along its foot (`likely` - the caller that makes its matrix was not read).
  *Measured* first, on screenshots of a battle in the original: the plate
  under a unit of the battle window (`GFX_combat_unit_bg`) has its light band over its
  dark one, where the picture has the dark over the light; and the unit panel's two
  standing bars are bright on the left, which a quarter turn of their pictures as they
  are would put on the right. The effect drawn on the quad gives those screenshots pixel
  for pixel as the measured flip did. *Ours:* the share is not scaled by the part of its
  texture the second picture fills - a texture here is the picture alone, where the
  original's is padded to a power of two - and a screen's party colour on an
  organisation bar is set as the effect's first colour. The original's `ScrollTech` is a
  `scrollingSprite`'s, never a bar's.
- **A sprite can be chosen by a name the code makes up** - `icon_` and a category,
  `GFX_` and a strategic resource. `confirmed` Where there is no sprite of that name
  the icon keeps the one its file gave it, and nothing is said.
- **A picture code gives an icon from a file - a country's skin, a portrait, a terrain or technology picture - is
  drawn in its sprite's box, not its own.** `confirmed` (`reversing/findings/FINDINGS-guistatic.md`, section 6; the
  picture sprite, `PictureSprite_Render`). The original makes a picture sprite over the icon's sprite with the file as
  its texture, and draws it with the sprite's quad: the sprite's own file size, a frame of it, times the scale, and the
  sprite's texture coordinates - its file's size over the next power of two - laid on the picture, which the texture
  handler pads to its own power of two with nothing in the padding. A picture the size of its sprite's file fills the
  box exactly, which every country skin and top bar of the base game is (1024 by 680 and 1024 by 80, the generic ones
  too). One of another size is stretched or cut: BlackICE's skin sprite, `country_bg_generic`, is 1280 by 736, the base
  game's German skin 1024 by 680, so the German skin is drawn 1280 across from its first 640 columns, 680 rows down, and
  the 56 rows below are the padding - the whole width of BlackICE's diplomacy and politics screens behind their right
  column, where the picture at its own size stopped at 939. *Ours:* `CPictureSprite` and `CGuiIcon.ShowPicture`, used
  for the country screens', the ledger's and the top bar's skins and, since 2026-11-21, for every other picture code
  gives an icon - the portraits, the terrain, tactic, ship and technology pictures, an event's picture and the lobby's
  portrait, the original's twenty makers of a picture sprite. At first those took the picture's own size, the same
  wherever a picture is its sprite's size. **Measured that day**: the base game's portraits, technology, tactic and
  ship pictures are their sprites' size all but a few a pixel or two out; **two of its country events name a picture of
  446 by 203 for a box of 156 by 116** (the pride of the fleet's) and one province event the other way round, which were
  drawn at their own size, out over the window, and are cut to the box now as the original cuts them; BlackICE's event
  pictures are within a few pixels of its 442 by 236 but for about 150 of 442 by 234.
- **Hover, press and disabling do not change the frame; a shader does it.** `confirmed`,
  from `gfx/FX/buttonstate.fx`, which is plain text in the install and names four
  techniques. `up` draws the picture as it is. `over` adds a tenth to red, green and
  blue. `down` takes a tenth off. **`disable` draws it in grey**: each pixel's red, green
  and blue become their sum weighted 0.212671, 0.715160 and 0.072169. Transparency is
  untouched by all four. **The install's own file is drawn**, translated
  for the canvas (`shaders.md`, section 3.10), so a mod's `buttonstate.fx` is the one
  that counts - it was written again by hand for this engine at first - and a
  scrollbar's slider and bar are drawn with it too - which is why a locked slider is grey, as
  it was said it should be. **A sprite is drawn through the effect
  file it names, and one that names none through `buttonstate.fx`** - the original's
  sprite type starts with that file before its declaration is read
  (`reversing/findings/FINDINGS-buttonstatefx.md`), `confirmed` - so a sprite with no
  effect file changes under the mouse as one naming it does. Each
  element's material is its own sprite's file's: the base game's one other is
  `interpolated_buttonstate.fx`, the same four techniques with a linear sampler, on
  `GFX_empty_position`, the box a portrait is drawn into. The technique is the element's
  state's by name - a button's normal, pressed, hovered and disabled `up`, `down`, `over`
  and `disable`, an icon's state one more than its own - and `Color`, white unless a
  screen tints the sprite, multiplies every technique. **Open since that reading**: the
  original's draw takes a sheet's frame from the state - `up` the first, `down` the
  second, `over` the third, `disable` the fourth, each modulo the frames - wherever no
  frame has been set, and whether code sets one on the 88 multi-frame buttons whose file
  gives none - the map mode buttons among them - was not read; if nothing does, the
  sentence above is wrong for them. **The technology screen's folder tabs are settled**:
  the screen sets each tab's frame outright on every pass, 2 for the chosen folder and 1
  for the rest, and a frame set so overrides the state's, so a tab keeps its picture under
  the mouse - which is how BlackICE's avionics tab switches when chosen (pointed out in
  testing; `reversing/findings/FINDINGS-buttonstatefx.md`, *Not
  established*; `technologyscreen.md`, section 3). No button is known, from play,
  that changes its picture on hover. *Ours:* an icon is drawn plainly until a screen
  gives it a look, which `up` with a white `Color` comes to; the effect's `Point`
  sampler is the element's own filter, as for every drawn texture (`shaders.md`, section
  3.10); and the original's half-pixel shift of the quad, Direct3D 9's, is left out.
  **An icon can be given a look too**: the
  Strategic Effects window draws a row's background and strip in `up` or `disable` by
  whether the country has the modifier (`strategiceffects.md`, section 3). The routine
  sets the states 1 and 4, which are `up` and `disable` - `confirmed` since the reading,
  the interface choosing a technique by the state's name.
- **A `maskedShieldType` draws a country's flag** between two textures: one over it, and a
  mask. **The flag is as see-through at each point as the mask is there** - `confirmed`,
  from `gfx/FX/maskedflag.fx`, which is plain text in the install: the flag's colour with
  the mask's alpha. **A shield is drawn as the original draws it**
  (`reversing/findings/FINDINGS-maskedflag.md`), `confirmed`: the flag through the effect
  the sprite's `effectFile` names - `maskedflag.fx`, and `maskedflag_greydown.fx` for
  `GFX_minishield_greydown` - translated for the canvas, on a quad the mask's size in the
  middle of the overlay's box, its corners as the original's (an odd width or height puts
  the fourth half a pixel off), the flag's coordinates 0 to 1 and the mask's its second
  set; then the overlay over it, plainly. **A look changes the flag alone**: `tec0` up,
  `over`, `down` and `disable` - the overlay is the same in every look. The thin shield's
  mask and the top bar flag's are solid and their overlay's size, so there it comes to the
  flag under its frame. **The small round shield's is a disc**, 40 by 26 under an overlay of
  32 by 32: this said at first that every mask shipped was blank and applied none,
  and the battle row of the unit panel showed a square flag behind a round frame. That the
  mask sits in the overlay's middle was *measured* on a screenshot of the original's
  row and is now read. *Ours:* the original's flag is a cell of an atlas of every country's
  flag, `FlagCoords` its column and row; here it is the country's own picture with
  `FlagCoords` (1, 1, 0, 0), as the original draws a shield that has a picture of its own;
  and the mask's second set runs 0 to 1, a texture here being the picture alone where the
  original's is padded to a power of two. Each shield is a `CShieldView`, the flag its own
  material's, `CShields` making what a sprite's shields share once.
- **`allwaystransparent = yes` lets clicks through.** `inferred` from the name. *Ours:* any
  other icon takes the click, so the map under the bar does not.
- **`transparencecheck = yes` lets a click through a button wherever the pixel of the frame
  it shows has no alpha** (`reversing/findings/FINDINGS-transparencecheck.md`). The sprite's
  test is read whole: see-through where the alpha is nought, everywhere for
  `allwaystransparent`, nowhere without the key, the frame held to one to `noOfFrames`, and
  the point in the texture's own pixels from the frame's corner - `confirmed`. **A DXT1 or
  DXT5 texture is refused as it loads** - "Texture ... have forbidden compression, have you
  tried DXT3?" - and the sprite tested nowhere; DXT3 and uncompressed textures are tested.
  *Ours:* a compressed texture is unpacked before its alpha is read - at first it was
  read compressed, every pixel an error of the engine's, and the leader window, whose rows'
  `select_leader_banner` is a DXT3 of 19,008 pixels, hung as it opened.
  That a click is what asks it is `inferred`: who calls the test was not found. The art bears
  it out - the top bar's `speed_indicator` is drawn only in columns 4 to 13 of each 32-wide
  frame and lies over the left ten pixels of `button_speedup`, which was pressed only on its
  right part until this was built. *Ours:* a button answers by its sprite's pixel and its
  shown frame, scaled from its size on screen to the texture's; an icon does not, and hands
  a click on to a button under it only where that button would take it. Whether a button
  whose sprite is `allwaystransparent` takes a click at all is not read, and here it does.
- **An icon lying on a button does not keep a click from it.** An account of the original:
  "The original allows clicks on the icon" - the counter on a line of a
  builder's list, whose sprite has `transparencecheck` and is solid where it was
  clicked. *Ours* for how: the icon hands the press, the release and the mouse's being
  over it to the uppermost button of its own window drawn under it. The last section,
  item 13.
- **An icon can itself be what is clicked.** An alert is an `iconType` and nothing else,
  and the original hooks its handler to the icon as it would to a button
  (`reversing/findings/FINDINGS-deploymenu.md`, section 1). `likely`. *Ours:* an icon with
  no button under it says so when the mouse goes down and comes up on it.

## 6. Text

- **A text is held as its Windows-1252 bytes and drawn as Windows-1252 shows them**: the 27 characters of 0x80 to 0x9F -
  the curly quotes and apostrophe, the dashes, the euro, the ellipsis - are drawn and measured as themselves, where a
  typeface would find only controls (`CWindows1252.ToDisplay`, in the font's drawing alone). At first they were
  drawn as nothing - the start's description in the lobby lost its quotation marks and "Foch's" its apostrophe.
- **A number is written with as many decimals as asked for, cut off and not rounded, and
  with nothing between the thousands.** `confirmed` 115.999 with none is `115`.
- **A section sign and a letter change the colour of what follows and draw nothing.**
  `confirmed` In the game's encoding the sign is the byte A7. The top bar uses `R`, `G`
  and `Y`.
- **Which colour each letter is, is in the files**, and it is read from them
  (`CFontColourTable`, `CTextColours`; `reversing/findings/FINDINGS-fontterrain.md`, section 1).
  `confirmed`: there are two tables. A `bitmapfont`'s **`color_override`** is its own; every
  font's **`colorcodes`** fills **one table all fonts share**. Each line is `X = { r g b [a] }`,
  keyed by its first character, case and all; each of the three figures is divided by 255 where
  it is above one, the alpha one unless a fourth is given; and **the first value a letter is
  given stands** - in one block, and in the shared table across fonts. A letter is the font's own
  colour for it, else the shared table's, else **nothing changes**: the letter is swallowed and
  the colour in force stays, and is what runs on over a line break. A section sign and `!` goes
  back to the font's own colour. The shared table is filled in the order the `.gfx` files are
  listed - by name, byte for byte, over every layer (`mods.md`, section 2) - and each file's fonts
  in theirs - `confirmed` live, below. So in Their Finest Hour
  `chatfonts.gfx` comes first and gives every font without a `color_override` its `G`, 0 159 3,
  and a `P`, 200 30 170, where `core.gfx`'s seven blocks say `G` 0 255 0; the rest are
  `core.gfx`'s - `W` 255 255 255, `B` 0 0 255, `R` 255 50 50, `r` 160 50 50, `b` 0 0 0, `g` 176
  176 176, `Y` 255 189 0 - and the four `_black` fonts keep `G` 0 255 0 by their own. In
  BlackICE, which has no `chatfonts.gfx`, Their Finest Hour's is listed first all the same, so
  BlackICE's own `colorcodes` - `G` 13 128 13, `R` 179 32 32, `Y` 37 37 15 - change nothing, and
  only its five fonts with a `color_override` show its colours. Seen so: both games'
  top bar tooltip in 255 189 0 and 0 159 3. **And so in the original**: the shared table read
  live in a running BlackICE game holds `Y` 255 189 0, `G` 0 159 3, `P` 200 30 170
  and `R` 255 50 50 - Their Finest Hour's, none of BlackICE's own
  (`reversing/findings/FINDINGS-fontterrain.md`, section 1).
  *Ours*: a line that is not a letter and three numbers, or a key past the 128 plain characters,
  is passed over and listed in the validation log; a `font = { }` entry's typeface takes the
  shared table, which the original's Direct3D font was not read to do. At first seven
  letters had colours of ours fixed in the code (`docs/compatibility.md`, entry 5, struck through).
- **Text before any escape is drawn in the font's own colour.** `inferred` A `bitmapfont`
  declares one.
- **A text box does not place its text; its font does**, given the box, the border, the
  format and the orientation. `confirmed`, from
  `reversing/findings/FINDINGS-textdraw.md`, read after testing twice pointed at
  a figure off-centre in the circle painted for it. For a box measured from the upper
  left, which 1077 of the 1118 are:

  | set | the line starts, from the box's left edge |
  | --- | --- |
  | left | at the border |
  | centre | at the border, plus half the box's width, less half the line's - each half cut to a whole number |
  | right | where it ends at the box's right edge. **The border plays no part** |

  The line's top is the box's top plus the border's height. A line's width is the sum
  of how far the pen moves for each letter. A box measured from the upper right has
  the border added once more whichever way it is set. **A box measured from the centre**, set centred, starts at the border, plus half the box, less half the
  **widest** line, less half the line (`reversing/findings/FINDINGS-textdraw.md`), so a single line ends at the middle of the box; set left or right it starts at the border. The other four
  orientations have rules of their own that were not all worked through; *ours* treats them as the upper left.
  **That is an `instantTextBoxType`'s rule, and the caption's of a button that names no sprite** (below). A
  `textBoxType` is placed by another routine of the font, which draws it into a picture of its own (read in
  `reversing/findings/FINDINGS-textdraw.md`, section 2.2.1; `CTextBoxPlacement`) - and so are an edit box's line
  (section 8) and the caption of a button on a text sprite (below):
  - **A box fits where it says `fixedsize = yes`, or gives both a `maxWidth` and a `maxHeight`.** Then its picture is
    the box's size - 320 across where it gives no width - and

    | set | the line starts, from the box's left edge |
    | --- | --- |
    | left | at the border |
    | centre | at half the box's width less half the line's, each half cut to a whole number. **The border plays no part** |
    | right | one short of the border on the right: the box's width, less the border, less one, less the line |

  - **A box that does not fit** - no height and not of fixed size, 18 of the 341 in the base game and Their Finest
    Hour, the game options' `MustRestartTextBox` among them - is drawn into a picture as wide as its widest line and
    the border on both sides, and **every line starts at the border whatever its format**: a centred one is set left.
  - **The orientation plays no part in the text**: it places the box. So a box measured from the upper right does not
    add its border twice as an `instantTextBoxType` does - the production screen's IC figure and its title.
  - The first line's top is the border's height down, the next a line's height under it - **except in a box that fits
    and has a picture behind its text**, its `textureFile`, where the lines start half of what the box's height leaves
    them down, cut to a whole number towards nought, with no border in it: the console's `console_text`, 16 high in
    `garamond_16`, whose line is 16, starts at its top, where its border would put it 1 down.
  - **The picture behind the text is drawn into the same picture first, in nine parts** (read in
    `reversing/findings/FINDINGS-textdraw.md`, section 2.2.2; `CTextBoxPicture`): cut by the box's `borderSize`, its
    four corners the border's size in the file and on the screen, its edges stretched along their length and its middle
    both ways - **stretched, not repeated**. It covers what the box shows from its upper left corner, **less two pixels
    across where the border across is not nought, and less two down where the border down is not**. So the tooltip's
    `tiles_dialog` ends two short of the box's right and bottom edges, and an edit box's picture two short of its own
    (section 8). Four `textBoxType`s of the base game and Their Finest Hour have a picture, the same four in BlackICE:
    `console_text` and `ChatMemberText`, whose `transparency.dds` is clear, and `ToolTip` and `FPS_Counter`, on
    `tiles_dialog.dds`.
  - **Only part of the picture is shown, and the text outside it is cut off**: in a box that fits, its width less the
    border on the right and its height less the border at the bottom - or where it gives no height, its lines and the
    border above and below; in a box that does not, all of it. So a `textBoxType`'s lines past its height are cut off,
    and a line too wide for its box loses its ends.
  - A box of fixed size that gives its width or height as nought, with a picture behind its text, takes that
    dimension from the picture, less the border once.

  *Ours:* the original's picture is drawn on screen one unit narrower and lower than the texels it shows, each way -
  a squeeze of a pixel over the box - which is not followed, nor is it known whether its pictures do the same. The
  original samples the picture behind the text nearest, a texel to a pixel; the canvas here is scaled, and it is
  sampled as the interface's other pictures are. A part that comes out of no size, the box narrower than its border
  twice, is left out.
- **A button's caption is laid out one of two ways** (read in `reversing/findings/FINDINGS-textdraw.md`,
  section 1; `CButtonCaption`, `CGuiCaption`):
  - **On a button that names a sprite**, as a `textBoxType`'s text in the sprite's picture: of fixed size, its box the
    picture less the button's `borderSize` once, so the text is first cut to the lines the picture holds and ends
    " ..." where it holds fewer than it needs; then broken as a `textBoxType` is, **each line centred in the picture
    with no border** - whatever the button's `format` says - and **the lines centred up and down**, half of what the
    picture's height leaves them, cut to a whole number; what falls outside the picture less the border is cut off. A
    caption too wide for its button therefore no longer runs past it, as it did here before the reading. A plain `spriteType` draws no caption at all. A sheet of more than one frame is laid out at a quarter
    of its width, uncut (`docs/enhanced.md`, *Interface*); none has one.
  - **On a button that names none**, as an `instantTextBoxType` at the button's place: its `size` the box, 200 where it
    gives none, **no border**, its `format` and its orientation - the line's top at the button's. Two buttons of the
    base game are such, `bg_button` and `messagelogbutton`, both with blank words.

  No button of the base game or of BlackICE gives a `borderSize`, though the original's grammar takes one; it is read
  here for the caption.
- **Every glyph is then drawn one unit right and one up of that.** The original adds
  half a pixel to both coordinates of every corner of a glyph, in a space whose second
  axis points up (`confirmed`), and beside its pictures that comes out as a whole pixel
  each way (`measured`, on a screenshot of the running game: the
  difficulty's `1` and the year beside it are each one right and one up of the
  arithmetic). *Ours:* all text is drawn so. With it the figure's stem is in the same
  two columns as the original's and its top and bottom on the same rows; what differs
  is the letter, which here has a foot the original's has not.
- **Where a line breaks** (read in `reversing/findings/FINDINGS-textdraw.md`, sections
  1 and 2.1 to 2.4). **Every text box breaks its text at its `maxWidth`, whatever its height**,
  each line a line's height under the last and placed as the first is - set centre, each centred
  by its own width. **The two kinds of box are broken by two routines of the font, near alike**:
  - **An `instantTextBoxType`** - and the caption of a button with no sprite - is drawn straight to the screen
    (`CFontLineBreak`). Its width is 200 where its file gives none (the object that draws it sets
    that; no file of the base game has one), and its height plays no part, so its lines run on
    down past it - **and nothing is cut across either**: a line wider than the box, as a last word or a line laid
    out elsewhere can be, is drawn to its last letter, past the box and whatever holds it (read in
    `reversing/findings/FINDINGS-listbox.md`, section 4; section 2 above). A word is taken with the space after it: at each space, where the line, that
    word and its space and twice the border are **wider** than the box, the line breaks before
    the word, keeping its own trailing space - measured with it, so a centred line stands half a
    space left; a word over 50 that runs past the edge, once something has been laid out, is
    broken where it reaches it; the last word is tested without a space, and not at all where it
    alone is wider than the box; a newline ends a line; past 55 lines the rest is dropped.
  - **A `textBoxType`** - and the caption of a button on a text sprite - is drawn into a picture of its own (`CTextBoxLineBreak`), 320 wide where
    its file gives no width. The text is read a character at a time, and **before each one - a
    space among them - a line that has reached the box**, twice the border in, breaks before the
    word being gathered, the word so far beginning the next line: a word goes down at the
    character the line reaches the box, with no floor of 50 and no test of anything laid out. At a
    space, a line that the word and its space bring **to** the box (not only past it) breaks
    before the word - but never while nothing has been laid out. At the end the last word goes
    down where the line has reached the box, however wide the word. A newline ends a line; past
    55 lines the rest is dropped. A colour escape takes no room; a flag, a counter and a strength
    bar are as wide as their pictures and count for the line and not the word.
  - **A box that says `fixedsize = yes` is cut first** (`CFixedSizeCut`), and then broken: lines
    are counted a character at a time to the box's width less twice the border, and where they
    are more than its height less twice the border **across** holds, the text is cut before the
    character that started the line too many, **its last four characters made a space and three
    dots** - "Magdeburg" in the province view's list of towns is "Magd ...", where it was
    "Magdeb..." before the reading. An `instantTextBoxType` is cut
    whatever its height, a `textBoxType` only where it has one.
  - **A tooltip, a row of the message log, a line of the lobby's chat, a line of the diplomacy
    screen's status list, a row of the technology panel's effects and an edit box's text are laid
    out by the original's text layout** before their text reaches a box (`CTextLayoutLineBreak`;
    `reversing/findings/FINDINGS-editbox.md`, section 6; `reversing/findings/FINDINGS-textdraw.md`,
    section 2.3): a line is cut where it and one `O` are wider than the room - the tooltip's box
    less three borders, the log's button less 10, **the chat row's `messagelogtext` less 10**, 740,
    the status list's and the effects' text box's `maxWidth`, an edit box's `size` less twice its
    border - at the last space before the first character at which it reaches the room less the
    `O`, the space dropped, or, where the first word and an `O` do not fit, after that character,
    the word split. So a line standing whole may be the room less an `O` wide, and a line broken
    off is narrower. What that gives is never broken again by the box. A row of the chat, like a
    row of the log, is drawn alone, so a colour does not run on into the next row (at first
    the chat was broken at its spaces to the row's whole width and a colour carried over).

  A first word too wide for the box, a space after it, leaves the first line empty in both
  kinds of box; in a `textBoxType` so does a first word that fills the box, and a word wider than
  the box goes on there a character to a line, the original's count of the word never set back
  after a break inside it - all kept (`docs/enhanced.md`, *Interface*). **A colour runs on over a
  line break and a newline** until the next escape, in a box and in a tooltip, the font keeping
  it; a row of the log or of a list does not take the last row's colour, each being drawn alone.
  *Ours:* the original's oddity at the end of an `instantTextBoxType`'s text - a last word wider
  than the box makes the whole line's width that word's for its placing - and the one-short width
  a `textBoxType` keeps for a line broken inside a word are not followed: a line is placed by its
  own measured width. **A `textBoxType`'s lines are cut off past its height less its border** and
  placed by a rule of their own, above (read and built). **An edit box** shows one line
  of its layout, the caret's - the last where a screen set its text, which leaves the caret at its
  end - placed where section 8 measured it; **a button's caption** is laid out as the item above
  says; **the lobby's chat** as the message log is. `¤`, which the
  original's `textBoxType` counts 16 wide, is a letter here.
- **A font is a texture of glyphs and a descriptor**, `gfx/fonts/<name>.fnt` and `.tga`.
  `confirmed` The original reads the descriptor's numbers by position and never its key
  names, and a descriptor that says it has a page and does not name it is normal.
- **Every descriptor names the typeface its glyphs were made from.** `measured` All 35
  in the install open with a line the original never reads: `info face="Arial" size=14
  bold=0 italic=0`, and after it the height of a line and of its baseline. Arial in
  ten of them, Garamond in seven, Trebuchet MS, Franklin Gothic Demi Cond, Impact,
  Tahoma and a few display faces in the rest.

*Ours, and two decisions.* First, **a small font's glyph texture is not drawn**:
its glyphs are a dozen pixels high and cannot be scaled into anything readable, which is
the one thing the scalable canvas of section 3 could not survive. Then, **a large
font is drawn from its own glyphs**, made into distance fields - decided so:
"large fonts (at least 38) get upscaled, and the other ones use a fallback" - because a
mod's display faces have no stand-in and came out in Liberation Sans, and a stand-in is
never the font's own letters. So:

- **A font is named as the files name it**, and nothing about a `.gui` or a `.gfx` file
  changes. A small one is drawn from a typeface, as outlines; a large one from its glyphs
  (below).
- **Where the letters come from**, in order: a `.ttf` or `.otf` of the font's name
  beside its descriptor, in any layer - how a mod supplies one, with a file the original
  ignores; else, **for a font whose capital H stands at least 38 pixels, its own glyph
  texture**; else the typeface shipped in `fonts/` that stands for the one the descriptor
  names. **Nothing is taken from the machine the game runs on**, and a character a
  typeface lacks is left out and not borrowed from an installed font: text is the same
  everywhere.
- **What stands for what.** The original's typefaces are commercial and cannot be passed
  on; these are free to ship with the game - each one's licence is in `fonts/readme.md` -
  and chosen by eye:

  | the descriptor names | drawn in | same widths |
  | --- | --- | --- |
  | Arial | Liberation Sans | yes: it was drawn to them |
  | Tahoma | Liberation Sans | no |
  | Courier, Another Typewriter | Liberation Mono | no |
  | Trebuchet MS | Fira Sans | no |
  | Franklin Gothic Demi Cond | Barlow Condensed SemiBold | no |
  | Garamond, Adobe Garamond Pro | EB Garamond | no |
  | Impact | Anton | no |
  | Olde English (`axis_country`) | Breitkopf Fraktur | no |
  | KyrillaSansSerif (`comintern_country`) | Code Red October | no |
  | anything else | Liberation Sans, with a line in the log | no |

  "Anything else" is three display faces in the install: Eurostile, SV Basic Manual and
  urania_czech - and urania_czech's `tahoma_60` is large, so drawn from its glyphs - and
  in BlackICE Verdana. Olde English and Another Typewriter are large wherever they are
  used - `old_english` and `kart_font` - so their two stand-ins draw nothing in the base
  game or BlackICE today, and stay for a mod with a small font of either face.
- **A large font is drawn from its own glyphs, as distance fields**
  (`CDistanceFieldAtlas`, `CDistanceField`, `CGlyphPage` in `Content/Gui`, `CDistanceFieldFont` in `src/Gfx`).
  - *Large* is the height of its capital H's ink: the rows of the H's box in the texture
    with a pixel at least half solid, 38 or more. A font with no H is not large. The
    texture's alpha is the shape - every glyph texture of the base game and BlackICE keeps
    its glyphs there.
  - *The field:* each glyph's box, with six texels of nothing round it - its neighbours on
    the page are not read - is enlarged four times by bilinear sampling, which puts the
    edge where an antialiased pixel is half solid; each sample's exact Euclidean distance
    to the other side is taken (Felzenszwalb and Huttenlocher's transform), half a sample
    short, averaged back to the texture's pixels and stored as a half plus the distance
    over a range of 8 texels. The fields are packed in rows, tallest first, into one
    picture 1024 wide, and drawn through Godot's multichannel distance-field font with the
    one field in all three channels, so that the median its shader takes is the field.
  - *The layout is the descriptor's own pixels*: each character's advance, its box and
    offsets, the baseline and the line's height are the original's, so text stands where
    the original's stood and is exactly as wide, with no narrowing. A character the
    descriptor does not give moves the pen nothing and draws nothing. Its kerning pairs are
    not applied, as the widths of the interface leave them out (`CFontDescriptor.Width`).
  - *Cost:* a font is made the first time it is asked for, in 14 to 280 ms on the
    development machine (2026-11-18), the glyphs side by side. The four of the map's country
    names have their fields worked out beside the loading by one thread
    (`CGuiFonts.BeginAhead`, `CDistanceFieldWork`; `docs/performance.md`, section 62); a font
    asked for before that is done has the rest made on every core.
  - *Which fonts* - by the height of their H, and what they are declared as:

    | layer | drawn from its glyphs |
    | --- | --- |
    | base game | `old_english` 40 (`axis_country`), `tahoma_60` 44 (none), `kart_font` 46 (`neutral_country`; `tahoma_60`, the province names) |
    | BlackICE | `acie` 38 (`allies_country`), `bullshorn` 42, `kart_font` 46, `cassino` 52, `godofwar` 53 (`axis_country`), `kyrilla` 53, `tungsten` 53 (`tahoma_60`, the province names), `Typingrad` 60 (`comintern_country`), `wallington` 61, `eldon` 66 (`neutral_country`) |

    Every other font of either is 26 or less - `Kyril` 26, `Garamond_40` and
    `trebuchet_45` 25, `impact` 24 - so nothing falls near the line. Below it a field shows
    the pixels it was made from: on the test sheets, `standard` at 18 pixels
    was lumpy at four times its size, and the hard-pixelled `Arial12` came out as rounded
    steps. `old_english`, whose lower case is 17, is a little soft at four times.
  - *Measured:* the far map of the base game and of BlackICE, every faction's
    name in its own font's letters.
  - *The log says which way each font went* (`CGuiFonts.Report`): as the interface is first read, the
    run's log has a line for every font file - each `bitmapfont` entry's `fontname` and every descriptor in `gfx/fonts` -
    marked `own glyphs`, `supplied` or `stand-in`, with its H's height, the shipped typeface and the size and narrowing
    a stand-in is drawn at and why it is one, its descriptor's place and the entries that name it; then each
    `font = { }` entry's stand-in. Once a process for an install and its mods. Every font but the large ones is made for
    it, so a `bitmapfont` entry with no descriptor is reported in the validation log even when nothing draws it; a large
    one's fields are still built only when it is first drawn. On the base game, 2026-11-21: 34 font files, 3 from their
    own glyphs and 31 stand-ins, and 5 `font = { }` entries, in 114 ms.
- **A typeface's size is whatever makes the text as wide as the original's glyphs made it.** The
  descriptor gives how far the pen moves for each character; the letters and digits it
  has are measured in both, and the typeface is drawn at the size where the two agree.
  For a typeface of the same widths that is the original's size, and text fits the boxes
  the files give it. The descriptor's own `size` is not used: two copies of one font in the wild give
  12 and 15 for identical glyphs.
- **A typeface of other widths is sized by the height of a line instead, and narrowed to
  the original's width** where it comes out wider, to no less than 0.7 of itself. Its
  letters are a different shape, so matching their width alone would make it the wrong
  height. That is every shipped typeface but Liberation Sans, and any a mod supplies.
- **The baseline and the line's height are the descriptor's**, so text stands where it
  stood.
- **A font whose descriptor gives every character the same advance is drawn a character
  to a cell of that advance**, each letter in the middle of its own and **narrowed to the
  width of the original's glyph of it** where the typeface draws it wider - an M of
  Liberation Sans ran over its neighbours on a screenshot,
  where `timefont`'s M is 10 wide like its cell. Two in the base game
  are: `Courier` and `timefont`, the date widget's, whose 143 characters all advance 10.
  *Measured* on screenshots of the land orders window: each character of
  the date starts exactly 10 pixels after the last, so its figures stand in the boxes of
  `time_overlay` behind them - drawn in a typeface of its own widths they ran across the
  boxes (`landorders.md`, section 2).
- **The colour is the declaration's times the colour the glyphs were painted in.** Some
  glyph textures are white and take their colour from the `bitmapfont` entry; some
  carry it - the top bar's button font is dark grey in its texture and has no entry.
  A small font's texture is read for its average colour and for nothing else; a large
  font takes its colour the same way, its field holding only the shape - so a texture
  painted in more than one colour comes out in their average.
- **Measured:** the top bar at 1920 by 1080 and at 2560 by 1440, every figure where the
  glyph textures put it and sharp at both, in Liberation Sans, Fira Sans and Barlow
  Condensed, with no font of the machine's used.
- **A line is drawn from a corner of the screen's pixels** (`CGuiFont.Draw`): the point its letters stand
  on is taken through the canvas to the screen - the item's own transform with its canvas layer's, then the viewport's
  final one, each once (the maintainer's review: the viewport's own and the canvas' together held the canvas layer
  twice, right only while every layer is the identity) - rounded there to the nearest whole pixel each way, and taken
  back; an item scaled to nothing, which has no way back, is drawn where it stands. Godot
  makes a glyph into pixels at the canvas's scale and places it on its own pixel grid from the point it is drawn at; a
  point between two pixels of the screen - wherever the canvas is not shown a unit to a pixel, as in a window 1056 high,
  at 0.978 - left every glyph straddling two, and its strokes grey; it is most of why the top bar's country name read
  "Ger many" in such a window. *Measured* on screenshots, before and after, in a window 2556 by 1056 and at the
  interface's scales of 75% and 125%: the level strokes of the top bar's figures, its country name and a tooltip's lines
  a pixel high where they had been two of half the strength. A line moves by less than half a pixel of the screen; at a
  unit to a pixel, where every point already falls on one, nothing moves - the production screen's text and the top
  bar's figures, date and country name the same to the pixel before and after, at 2560 by 1080. There `arial_18`'s
  Liberation Sans Bold at 15 still leaves a little more room between the name's r and m than the original's glyphs do.
- **A narrowed typeface is narrowed as outlines** (`CNarrowedFace`): its outlines are narrowed before they
  are made into pixels - a `FontVariation` whose transform scales them across - and each glyph is set at its place in
  the typeface's own shaping, advances and kerning as `CGuiFont.Width` measures them, times the narrowing; so a line is
  exactly as wide as before. A font of fixed width's letters are narrowed the same way. At first the line was squeezed
  by a transform of the canvas, which Godot's oversampling of fonts does not take into account: the glyphs were made into
  pixels at their full width and squeezed after, soft across, and each stood where its unnarrowed place had been rounded
  to. *Measured* at 2560 by 1080 on the top bar's buttons, `trebuchet` in Fira Sans Bold narrowed to 84%: their
  upright strokes a pixel wide where they had been grey across two, and "Production" 61 pixels across before and after.
- **Godot's own settings for small text were measured and left as they were**, on screenshots of the top
  bar, a tooltip and the production screen at 2560 by 1080, each against the imported default - light hinting, the glyph
  placed to a quarter of a pixel at these sizes, grey antialiasing; none of the others moves a line's width by more
  than a pixel. Full hinting changes nothing to see: FreeType's interpreter hints a TrueType font only up and down. Placing
  each glyph on a whole pixel sets letters unevenly - "Upgrade s" - and makes them no sharper. FreeType's own hinter
  forced, at full hinting, puts upright strokes on whole pixels and is a little sharper, but moves letters off their
  places - "t raded away" in a tooltip. Subpixel antialiasing for an LCD is sharper across on a screen of that layout,
  with coloured fringes, and wrong on any other. No setting brings an outline of 11 pixels near the original's glyphs,
  which were drawn for the pixel grid. Drawing a small font from its own glyph texture while the canvas is shown a unit
  to a pixel - nothing enlarged, the stand-in at any other scale - was built behind a developer's switch and shown the
  same day, and the maintainer declined it: the stand-ins stay, as the settled decision has them.
- The adjustments between particular pairs of letters that a descriptor lists are not
  read; a typeface has its own, and a large font drawn from its glyphs has none.
- **A text box set to the text it already shows does nothing.** `confirmed` So a screen
  may set every box every frame.
- **`format` is `left`, `centre` or `right`**, and `center` is written 51 times and works - on an
  `instantTextBoxType`, where every one of the 51 is; a `textBoxType` and a button do not take it (section 1).
  `measured` *Ours:* the text is set against that side of the box, inside `borderSize`.
  How the original uses `borderSize` and where it breaks a line are read since: the placing
  above, and the breaking a few items up.

### Text of another character set

*Ours throughout*, built (`docs/compatibility.md`, entry 47) for a Chinese translation of BlackICE 12. The
original draws a byte a character and has no glyph for two, so such a translation plays only on a patched
executable, which was not read.

**The game holds bytes; the drawing reads characters.** Every text of the game - a table's, a unit's name, a save's,
what a script is handed - is a character a byte in a Chinese game as in any other, as the original holds it
(`localisation.md`, section 4), and nothing of the simulation, the save, the Lua or what goes between machines knows
of Chinese. Where a text is drawn, two bytes that are a GBK pair are read as the one Chinese character. `CCharset`,
`CGbkText`, `CGuiFonts.Shown`, `CGuiFont.Reads` and `Shown`, `CWideText`. A game that declares nothing is drawn as
it was, to the pixel: nothing below is asked of it.

**A mod says its text is Chinese in its own interface files, in the original's own key**: a `font = { }` entry of an
`interface/*.gfx` file with **`charset = "GB2312"`**, where the base game's entries say `"ANSI"` - what a Chinese
translation writes on its font entries. Any such entry in the files as they are layered makes the game Chinese
(`CCharset.Of`, `CGuiFonts.Chinese`); with none it is Western. The player sets nothing. (Windows' own number for the
set, 134, is taken too; whether the original reads the key at all is not established.) The client asks it of the
files it parses for its fonts, before any font is made, so they are parsed once.

**How a text is read to be drawn** (`CGbkText.Decode`). It is walked from its start:

- a byte below 0x80 is itself;
- **the game's own escapes come first**: the colour's section sign (0xA7) and the counter's pound sign (0xA3) before a
  byte below 0x80 are those signs - a translation writes `§Y` as the two bytes it always was, in the middle of
  Chinese, 2,478 times in the one read - while the same byte inside a pair is the character's own (学 is D1 A7, 海 is
  BA A3, the full-width comma A3 AC);
- **a lead byte and a trail byte that GBK gives a character are that character**, and so are the four bytes GB18030
  writes a Western letter in (`81 30 8B 32` is ö), which a translator's editor leaves here and there;
- any other byte stays a character of Windows-1252;
- a character above 0xFF already there - a text read once already - is passed over.

**GBK's own section sign is no escape.** The pair A1 EC is `§`, and the original looks for its escapes among bytes,
where that pair holds no 0xA7; read as `§` here, where escapes are looked for among characters, it would colour what
follows it. So the walk reads it as a character of its own that nothing takes for an escape and the drawing shows as
`§` (`CGbkText.DrawnSection`, shown by `CWindows1252.ToDisplay`), and a font numbers it by its two bytes; the pound
sign GB18030 writes in four bytes is read likewise (`DrawnPound`), never a counter. Neither character can come from
bytes otherwise: the private use they sit in is refused.

**A text with no pair of two high bytes is left whole**: a Western name nobody translated - `Küstenflieger Gruppe
106`, `Armée de Paris HQ` - whose accented letter and the letter after it are a pair of GBK's too. A text that is
Chinese for certain is walked whole, so a rare character whose second byte is a letter (镕 is E9 46) is read. **A
Western name with two accented letters side by side is drawn with a Chinese character in their place** - `Aviação
Militar`, `päämaja`, one or two of a game's names - as anything that pairs those bytes must draw it; the name the game
holds is untouched.

**Where it is read: at the font, and before it wherever a text is taken apart.**

1. **A font reads what it is handed** (`CGuiFont.Reads`, set on every font of a Chinese game as it is found):
   `Width` and `Draw` read their text by the walk first, unless it holds a character above 0xFF, which only a text
   already read does. So whatever reaches a font, whichever screen wrote it, is measured and drawn as the characters
   it stands for, and no screen has to be taught that.
2. **What takes a text apart before a font sees it reads it first, whole and once** (`CGuiFont.Shown`,
   `CGuiFonts.Shown`), because the rules that do so go a character at a time: the colour escape's sign is the second
   byte of 学 and the counter's of 海, a line broken by bytes could fall inside a character, and a text cut to fit
   could be cut inside one. These are:
   - a text box (`CGuiTextBox`): its layout, its counts of lines and pieces, its measure, and the line an edit box
     draws;
   - a button's or a row's caption (`CGuiCaption`);
   - the tooltip box (`CTooltipBox`), and the measure it lends to texts that set columns by spaces;
   - the message log (`CMessageLog`, which is handed how a text is shown), the chat's rows and the lobby's log, and
     the technology details' rows, each of which breaks a text into rows before any box has it;
   - on the map, a message's text (`CMapTexts`), a counter's name (`CUnitCounters`), a battle plan's signs and
     arrows' labels, a plan marker's province, and the country and province names laid out letter by letter
     (`CCountryMapNames`, `CProvinceNames`).

   **A widget keeps the text it was given**: what is read back from it - a box's `Text`, an edit box's name - is the
   bytes still.
3. **Read twice, a text is the same**, which is what lets a font read whatever it is handed: a text with Chinese in
   it is left by the font, and one with none comes out of the walk as it went in.

**What a place not taught looks like**: its text still comes out Chinese, the font reading it; its lines break only
at spaces and, where one must, by bytes; and a character ending in an escape's byte before a letter is taken for the
escape. It is seen on the screen and is nowhere in the game.

**What holding bytes asks of the text's own code**:

- **A text's first letter is not raised or lowered where the text begins with two bytes of 0x80 or above**
  (`CWideText.BeginsWithPair`): the two places that do it - a condition's line in a tooltip, a continent's name -
  would make another character of 年, whose first byte is the letter Ä's.
- The interface's text code cuts or joins texts in about 160 places, by position; nearly all on keys, figures and
  texts of its own making. One that cut a Chinese text by a count of characters would cut by bytes and could leave
  half a character, drawn as an accented letter. None was met on the screens looked at.
- **An edit box edits bytes** (section 8): a Chinese name shows in its box as itself, a Western letter typed goes
  in, and the caret, counted in bytes, may be drawn inside a character and Backspace take half of one. Chinese typed
  is refused, as any character with no byte is.

**How the characters are drawn**, once read:

- **One typeface draws all Chinese**: Noto Sans SC (`fonts/readme.md`; 17 MB, shipped), standing
  for every Chinese typeface a translation names - SimSun as `宋体`, NSimSun, KaiTi, LiSu, YouYuan, SimHei, FangSong,
  YaHei. It has every character of GBK but one sign. **In a Chinese game every other typeface falls back on it** for
  a character it lacks - at its bold weight behind a bold or a heavy one - so a font the translation left as it was,
  a mod's own typeface and a large font's own glyphs draw Chinese too. In any other game no typeface falls back on
  anything, as before.
- **A typeface is sized by its own cell, never by its fallback's** (`CGuiFonts.OwnHeight`, `OwnAscent`): the engine
  answers a typeface's height with the tallest of it and all it falls back on, and sized by that a font came out about
  a fifth smaller in a Chinese game than in any other - `Loading_Font` at 22 for 28, `Micro` at 9 for 12. Every font
  that is not itself Chinese now has the size, and the narrowing, it has in the base game. **A Chinese character in a
  narrowed font is narrowed with the letters** (`CNarrowedFace`): the line sets it as close to the next.
- **It is drawn at its ordinary weight, 400, and its bold at 700, each asked by number** (`CShippedTypeface.RegularByNumber`):
  the file holds every weight, and its own is its thinnest, 100 - which every Chinese character that was not bold was
  drawn in at first, at two fifths of the ink of 400 (a character of 32 pixels measured 96 against 236, and
  359 at 700).
- **A Chinese font's descriptor sizes it by its Chinese**: one that says `charset="GB2312"` and numbers characters
  above 255 - by their two bytes, not by the character: 7,500 of GB2312's or 24,000 of GBK's - is drawn in the
  Chinese typeface at **the size that makes a character as wide as the descriptor's**, the commonest advance of
  those above 255 (13 in a font of 14, 15 in 16, 21, 31, 35: one less than the font's size). The line's height and
  the line the letters stand on are the descriptor's. **Its own glyphs are never drawn from** and its texture - up to
  8 MB - is not opened, whatever the height of its capital H.
- **Every character of such a font stands where the descriptor puts it** (`CGuiFont.WrittenAdvance`,
  `CFontDescriptor.WrittenAdvance`): a text is measured and drawn a character at a time by the descriptor's own
  advance - a character below 0x80 by its number, any other by its two bytes of GBK, which is how the file numbers
  it - and by the typeface's own width only where the descriptor has none. **A translation's lines are broken by
  hand to these widths**: the lobby's description of the 1936 start is four lines each ended by a written break, the
  first 51 Chinese characters and 10 figures, 723 units of a box of 731 - and the font's figures are 6 wide where
  the typeface's are 7, so drawn by the typeface's own widths the line's last character fell to a line of its own.
  A letter or figure of the typeface wider than its place is narrowed to it, a narrower one stands in its middle;
  Chinese characters that follow one another, each a whole em in font and typeface, are drawn in one go. The
  typeface as a whole is not narrowed, which would narrow the Chinese with the Latin.
- **A `font = { }` entry in a Chinese typeface** is sized by SimSun's cell and not the stand-in's, which is a third
  taller: the size is the entry's `height` over 1.14, and its letters stand 0.86 of the size under the cell's top.
- **A line may be broken between two characters where either is a wide one** - an ideograph, a kana, a full-width
  form - in each of the three ways a text is broken (`CFontLineBreak`, `CTextBoxLineBreak`, `CTextLayoutLineBreak`): a
  wide character ends a word as a space does, and a tooltip's line is cut between two of them where that keeps more
  on the line than its last space - held, as a cut at a space is, to the room with the spare letter: the character
  that first reaches the limit is wider than the spare `O`, and kept it would stand out of the room by the
  difference, four units at characters of 13. **Not before a mark that closes nor after one that opens**, so that no line begins
  with a comma or a full stop; a colour escape is not left at a line's end. A translation's paragraphs run a hundred
  and two hundred characters with no space, which the original's rules lay out as one line or a character to a line.
  How a patched original breaks them was not read.
- *Not built*: any other character set - Big5, Shift-JIS, a Cyrillic or Central European code page; typing Chinese
  into the interface; a different typeface for each Chinese one named - a Song, a Kai and a clerical hand are all the
  one sans.

**The Dear ImGui windows - the Wiki, a mod's pages, the AI debugger** (built after GitHub issue #10: a
Chinese translation's labels and articles came out in the Wiki as `Ê×Ò³` for 首页). The library draws their text in
an atlas of its own, so no font of the interface's ever reads it; each is taught where its text comes in.

- **A text is read once, before anything lays it out** (`CImGuiText.Shown`; whether the game is Chinese is said as the
  interface is read, `CGuiContext.Load`), so that a window's own wrapping, its find in page and its cutting to fit
  count among characters, as a text box does.
  - **The Wiki is handed the reading** (`CWiki`'s `read`): its words (`CWikiWords`), the names its search lists, and
    **every page as it is finished** (`CWiki.Finish`, `CWikiReading`) - each text the page's model keeps, followed down
    every field of the Wiki's own types by reflection, so that a field added later is read with no list to keep up.
    What a text names is left as held, since it is looked up by it: an address, a flag's tag, a picture's key, a web
    address, a table's sort keys, anything in a dictionary. A page read is searched, compared and saved as a web page
    or a CSV as characters. **The search folds a name read**, so a name held as bytes is found by its characters typed.
    A line of Chinese breaks between characters by `CWideText`'s rule (`CWideText.Pieces`) in a page's runs, its
    preview and its dates.
  - **A mod's page** (`CImGuiCanvas`): every text and label it hands the library. What it reads back - an input's
    value - is left as the page holds it.
  - **The AI debugger**: the names of provinces, units and the country.
  - **A map video's titles**, which the engine's own text draws: read by the walk in place of Windows-1252
    (`CWikiVideoTitles`), the Latin typeface's Chinese fallback drawing them.
- **The characters are drawn into the windows' atlas** (`CImGuiWideGlyphs`). The library's rasteriser reads only a
  typeface file's own weight - Noto Sans SC's thinnest - so each character is drawn by the engine's own text server, at
  400 or, for a bold font, 700, and set into the atlas as a glyph of that font's own, in a rectangle the library leaves
  for it (`ImGuiGD.FontsAdded` and `ImGuiGD.AtlasBuilt`, two hooks added to the plugin in `addons/imgui-godot`). A
  character is an em of the Latin font beside it - Liberation Sans, its own face measured and not its fallback's - and
  stands on its baseline. **Only the characters the windows have been handed** are drawn: each noted as it is read or
  typed, a new one making the atlas again after the frame, which draws it as a question mark for that one frame. The
  whole typeface at the Wiki's eight sizes would be a texture no card holds; past 6,000 characters any more is a
  question mark, said once in the log.
- **What a mod's Lua writes is a text of the game's**: held a character a byte, as a table's text is, and read as GBK
  in a Chinese game. **A mod's own Lua under `script/openhoi/` - its window pages, its Wiki articles - is written in
  UTF-8** (decided by the user, after the reporter of issue 10 saved an article as UTF-8 as every editor
  does; first as a key a mod had to give, the same day made the rule: the folder is this engine's alone and holds no
  files of the original's in another set). Each of its files is made the game's character set as it is read, before
  Lua compiles it (`CModLuaSource`): GBK in a Chinese game, Windows-1252 in any other. A literal is then the bytes a
  table's text would be, so joined with a name of the game's, or set beside one, it is one text. **A mod whose own
  `common/openhoi_enhanced.txt` says `lua_encoding = "game"`** writes its Lua in the game's character set, and its files
  are run as their bytes; a file of nothing but ASCII is run as it is either way, and never asks what the game's set is.
  A UTF-8 byte-order mark is dropped; the colour escape's `§` and the counter's `£` are the single bytes the game's
  escapes are, as a translation writes them in its tables - GBK's own section sign is never taken for an escape; a
  character the set has no bytes for - an emoji, Chinese in a Western game - is a question mark, said with its file and
  line; and a file that is not UTF-8 - written in the game's set by a mod that did not say so - is run as its bytes,
  and said. **Each mod's for its own files**: a mod's saying `game` makes nothing of its submod's, and BlackICE's
  `without` stays standing under a submod's file that names none (`enhanced.md`, *The shape*). The game's own Lua - the
  AI's scripts, which the original runs too - is never touched (`wiki.md`, section 6.7; `modwindows.md`, section 1).
- *Not built*: what a player types into a mod page's input box in a Chinese game is handed to the page as the library
  has it, which was not looked at.

**Checked** (2026-12-07), against a test mod made for it - a font entry declaring `GB2312`, a GBK table overriding
`WIKI_BAR_HOME`, `GER` and `FE_EXIT`, and an article whose Lua writes GBK: the article's title, its lead, a heading, two
paragraphs of 148 characters with no space, a table and an infobox drawn in Chinese, each paragraph broken between
characters and no line begun with a comma; Germany's page with 德意志国 for its name in its title, its tab, its lead,
its infobox and its map's caption; `wiki://search/测试` finding the article; the menu's Exit and the top bar's name in
Chinese at 400 and 700. **The control**: in a Western game the Wiki's main page, its countries and Germany's page,
taken from this build and from `main`'s, are the same to the pixel inside the window but for 22 single pixels of the
infobox's small map, which differs from one run to the next. **The reporter's own test mod** over BlackICE 16.0 RC5,
from an export: its GBK table's title drawn in Chinese; its article's Lua, written in UTF-8, drawn as other characters
while the game's set was what a mod's Lua was taken to be, and in Chinese - its lead, heading and paragraph - once read
as UTF-8, BlackICE's own file under it. Its first run found a fault since mended: a character with no ink has no texture in the
text server, and asking for one threw through the library's rebuild and left the Wiki undrawable - such a glyph now
keeps its room and advance and nothing is drawn into it, and a fault in either hook costs the Chinese alone.

**Checked** (2026-12-05).

- **The walk, on every text of the translation by itself**, set beside a decode worked out apart from it on another
  language's GB18030:

  | | |
  | --- | --- |
  | texts | 71,153, all the same as the reference; 60,622 hold Chinese; no replacement or private-use character |
  | colour escapes | 2,478 in the texts as read; 2,475 followed by a letter or `!`, the other three the translation's own slips (`§-`, a `§\` at a text's end) |
  | signs that can be no half of a character | every count of space, `!`, `"`, `#`, `$`, `%`, `&`, `'`, brackets, `*`, `+`, comma, `-`, `.`, `/`, `:`, `<`, `=`, `>`, `?` and line break the same in file and text - 1,565,300 counts |
  | `$NAME$` | 1,981 Chinese texts hold one; none has an odd `$` |
  | left Western | 340 texts with a high byte; none of them one GB18030 would make Chinese |
  | the counter's `£` | none in the translation; the walk's rule for it is tested alone |

  A dot between names (`安妮·弗兰克`, 1,230 of them), an accented letter in GBK's own bytes and a euro sign (the byte
  0x80, which begins no pair) come out as themselves. `ChineseTextTests`, `WideTextLineBreakTests`.
- **On the screen**, BlackICE 12.0.3 with the translation over it: the main menu; the lobby, its options, its
  hand-broken description and the countries' names along the map; a game as Germany - the top bar and a tooltip of
  it, the production and politics screens, an event with its two options, the message log's line; a save loaded and
  a corps selected, its name and its army's in its panel, and a letter typed after the name. And the small test mod
  over the base game: the lobby with `Küstenflieger Sturm` left as it is beside `通往战争之路`.
- **In the game**: nothing to check that the base game's checks do not - the simulation's, the save's and the Lua's
  code are what they were (`savegame.md`, section 28, has the runs).

## 7. Ours

- **Read every start, not cached.** Reading and checking the 58 files and the 1,502
  sprites they name takes about 70 ms, so there is nothing to cache. Textures are decoded
  when a window that shows them is made.
- **The declarations and the figures are in the libraries, with no engine in them.**
  `OpenHOI3.Content` reads the files; `OpenHOI3.Interface` works out where an element goes
  and what a screen's text says; the client only draws. That is what puts a wrong format
  or a wrong colour in reach of a test.
- **An icon or a button is as many units as its texture has pixels.** That is what the
  original's art needs, and it is the one thing that must change before a sharper texture
  can be dropped in: a file with twice the pixels would draw twice the size. Frames are
  already fractions of the texture; what is missing is something that says the size a
  texture was drawn for, and that is not decided (`readme.md`, *The interface*).
- **Kinds that are not drawn are still read** - a 3D button's - so a window's
  children are all there in their order and their names are known. A window counts how
  many it could not draw.
- **An edit box is shown as the box of text it holds**, found by its name like any text
  box, with the `size` it declares for room; typing into one is section 8. **Where its line
  stands is section 8** (`CEditLinePlacement`): the border in twice across,
  and down the border twice, or with a picture behind it the border and half of what the
  box's height leaves the line - read, and set beside two screenshots of the original
  glyph row for glyph row. ~~Its text starts further in than a text box's: one less than a
  second border across, and one more than a second border down, *measured* on the same
  screenshot from the unit's name, 15 across and 9 down from its corner~~ - the 9 holds
  (section 8); the 15 was one short, the original's `5` of "5th Air wing" standing 17 in
  where 15 put a letter of no side bearing 16 in.
- **An icon's `rotation` turns it about the middle of its lower left pixel, and a positive
  quarter stands it on its end, running upwards.** So an icon `w` long and `h` high at
  `(x, y)`, turned a quarter, covers `x - h + 1` to `x + 1` across and `y + h - w` to
  `y + h` down. *Measured* on a screenshot of the
  original's unit panel beside this one's: the bars of 24 by 8 fall on the original's to
  the pixel in the header and in a brigade's row. Two guesses came first and both were seen
  wrong - about the upper left corner, which stood the bars 8 too high, and about the
  middle of the near end, which stood them 7 too far right; the second was "confirmed" by
  the bars then standing in the exact middle of a place in the row's picture, which the
  original shares between them and the mark of a reserve. Not read, and known for a
  quarter turn only. No screen built before the unit panel gives a rotation other than
  nought.
- **A flag turns about its own middle instead**, a pixel and a half to the right of it. The
  battle window's two shields are 66 by 51 and turned a negative quarter, and stand 51 wide
  and 66 high: one at `(x, y)` covers `x + 9` to `x + 60` across and `y - 8` to `y + 58`
  down, with what was its left edge at the top. *Measured* on a
  screenshot of the original's window; the bar's rule would have stood them 55 further
  left, over the picture between them. Not read, and known for those two only. **A button that draws a country's shield
  turns the same way** - the lobby's shortcut shields, `lobby.gui`'s `shield` a negative quarter, set
  beside a screenshot of the original's lobby (`frontend.md`, section 3) - and with them the lobby's
  `player_shield`, the province view's `owner_flag` and the politics screen's two selection buttons, whose files turn
  them too. A button of any other picture is not turned.
- **A line too wide for a text box that says `fixedsize = yes` is cut, and ends in three
  dots.** *Measured* on the same screenshot, where a division's name ends "CCN ..." in the
  middle of a word. ~~*Ours:* as many letters are kept as leave the dots room in the box's
  `maxWidth`; the original's name ends ten pixels short of that, so it measures the room
  some other way, which was not read. A line with a colour in it is left alone.~~ **Read**
  (section 6, `CFixedSizeCut`): the text is cut before the character that brings
  a line to the box, and its last four characters before the cut become a space and three dots
  - the space before the dots on the screenshot is that, and the character it gives up for the
  space likely the ten pixels short (not measured again). A colour in the text is counted as nothing and kept.
- **A window whose file says `moveable = 1` is dragged with the left button held anywhere
  on it but on a button, a scrollbar or a list** (a list's own scrollbar with it, which stands beside the list - it
  was left out at first, and a card's scroll knob dragged the card) - a picture or a text lying over a button
  counts as the button - and a window that is the screen is never dragged. An
  account of the original's event window.
  **Where a dragged window goes is the original's own handler's** (`CWindowDrag`;
  `reversing/findings/FINDINGS-windowdrag.md`, the window's `Drag`):
  - **It goes by the mouse's step**: its corner is where it was, plus what the mouse moved since it last moved, and
    is then held. So a mouse carried past an edge and brought back moves the window off the edge at once - **the
    point held slips along the window** by what the edge held it back. Before that the point held kept its place.
  - **No part of it may leave the screen, to the pixel** - the left and the top held first, the right and the bottom
    after, so a window larger than the screen ends with its right and bottom edges on the screen's and its corner
    off it (before that it kept its corner on).
  - **Its size, for that, is its background's where it has one, and its file's `size` only where it has none.**
    `brigade_view` declares 1024 by 768 around a picture not half as wide, and held by the file's size its card
    stopped 1024 from the screen's right - reported as "it gets blocked at one point". Here the
    background's size is the picture's for a plain picture and the window's for a cornered tile (section 3), which
    is what the reading and that measurement agree on; what the original's background answers for its size was not
    read. Seen in the client: the card dragged to the lower right corner of the screen, where the build before
    stopped it at 896 across and 312 down.
  - *Ours*: the key is what decides, so the orders windows and the dialogs drag too, and by any part of them that
    is no button, scrollbar or list. **The original's handler is its background button's**: a window with no
    background is not dragged there at all, and one with a background by that alone - not built, and nothing
    was reported of it.
- **A window can be made many times over.** A line of a list, an entry of the technology
  tree and a slider are each a top-level window type the code makes one of for each
  thing it has to show, and puts where it wants it.
- **A caption is laid out as section 6 says**, in the button's font - ~~one line in the middle of its button~~ at first,
  which a scrollbar's end buttons still are, how the original draws theirs not read. Captions and text
  boxes both draw their own glyphs: a text box because its colour changes in the middle of a line, and both because a
  typeface of other widths is narrowed as it is drawn.
- **The typefaces are in `fonts/`, with their licences**, and `fonts/readme.md` says where
  each came from. Which stands for which is one table in the client.
- **A button's shortcut is read as the original reads it** (`Interface/Input/CShortcut`;
  `reversing/findings/FINDINGS-editbox.md`, section 7.1) [exe]: **a single character is the typed character, so its
  case counts** - the province view's `N` takes Shift or Caps Lock, its `n` takes neither, the menu bar's `F` and the
  combat window's `R` their capitals, and `<`, `+`, `-`, `,` and `.` are keys - and a letter with Ctrl held types no
  letter and presses nothing. Nineteen names, matched with case, are the rest: `RIGHT`, `LEFT`, `UP`, `DOWN`,
  `ESCAPE`, `PAGE_UP`, `PAGE_DOWN`, `F1` to `F8` and `DEL` as the key going down, `SPACE` and `ENTER` as the characters
  they type. Any other text is no key - `TAB`, `F9`, `escape` - which the original passes over and is reported here.
  At first a letter was its key whatever the case, punctuation was no key, and `TAB`, `RETURN` and `F9` to
  `F12` were keys beyond the original's. *Ours*, by decision: **a
  held key presses its button again and again**, at the keyboard's own repeat, all but Escape - which would close a
  window and then open the in-game menu and close it again - and a checkbox, which a held key ticks or clears once - and
  **the number pad's Enter is Enter**. The clock's speed
  keys repeat too; Space, Escape, H, the console's key and the debug menu's do not. **The arrow keys go no further
  than the game's own nodes** (`Main._Input`): Godot answers an arrow, as its `ui_` actions, by searching the whole tree
  for a control to focus when none has it - 26 ms an event with the tree at some 21,000 nodes - and a held arrow's
  repeats took the map from 90 frames a second to 26 (2026-11-12). Nothing here uses Godot's focus; the map scrolls by
  asking whether a key is down.
- **A checkbox is a button that a click or its shortcut ticks or clears**, showing the second frame of
  its sprite while ticked and the first while not - **and its fourth, ticked or not, while
  it is switched off**, where its sheet has four (`reversing/findings/FINDINGS-landorders.md`,
  section C; `confirmed`, read for the land orders window's greyed rows, whose
  `GFX_checkbox_default` is an empty box, a ticked one and two grey filled ones). A third
  state shows the third frame; what it is was not read, and nothing here shows it.
- **A button says whether the mouse is held down on it**, which is what lets a screen
  repeat a step while it is (`builders.md`, section 6), and can be given another sprite
  by name.
- **A button may answer the right mouse button too**, going down and coming up on it - and
  takes it only where a screen asks, so a right click elsewhere still goes on to what lies
  under it. The original's observer of a button has nine events and of a checkbox six; which
  is which was not read, and the leader window's two that are taken for the right button
  were inferred from where they sit - both were confirmed in play
  (`leaders.md`, section 12).
- **An element greys everything it holds** (`CGuiObject.Greying`): greyed, enabled, or left to what holds
  it, the nearest element up the tree that says either deciding. A greyed button draws as a disabled one and cannot be
  pressed, a checkbox showing its grey frame; a greyed scrollbar - a slider among them - is drawn grey, bar, end buttons
  and knob, and cannot be moved or locked. **The original's counterpart greys nothing**: it is whether an element takes
  the mouse, set on an element and handed down to every element under it as it is set - a button told no answers no
  click and looks as before (`reversing/findings/FINDINGS-frontend.md`, C.4; `FINDINGS-guistatic.md`). A screen run by the
  AI stops taking the mouse whole and its arrows then take it again (`frontend.md`, section 4.4); here it is greyed as
  well, by a choice made here (`docs/compatibility.md`, entry 19). Here the flag is asked up the tree instead, so a
  row added later to a greyed list is greyed with it, and a button its screen enables each frame stays greyed under a
  greyed window - which the original's would not, at the next frame. A button's own `Disabled` and its greying are
  apart: either keeps it from being pressed.

## 8. Typing into an edit box

Read out of the original for the save dialog (`reversing/findings/FINDINGS-editbox.md`), and built
(`CEditText` in `Interface/Text`, `CGuiTextBox.MakeEditable`). [exe] unless marked.

**The clipboard - ours**, asked for so that a unit's name or a host's address can be copied: in a box
that has the keyboard, **Ctrl and C copies what is selected, or the whole of its text where nothing is**, **Ctrl and X
copies the same and erases it, and Ctrl and V pastes at the caret**, over what is selected, by the rules of typing: a
character the box refuses is left out, a line break with it, nothing goes in past the cap, and the two characters that
move the caret when typed do not (`CEditText.Paste`). The original's box lets no character through with Ctrl held and
has no clipboard. Text that is not in an edit box cannot be copied. Tested as far as `Paste`; the keys were not tried
on screen.

**Selection and words - ours**, asked for (`docs/compatibility.md`, entry 51), in every game:

- **A selection** runs from where it was begun to the caret. **Shift with Left, Right, Home or End** selects as the
  caret moves; **a click puts the caret where it lands** - with Shift held selecting to there - **a drag selects**, and
  **a double click selects the run it lands in**; **Ctrl and A** selects the whole text. A read-only box's caret is not
  moved. Left or Right without Shift leaves a selection at its start or its end; a text a screen sets selects nothing.
- **What is selected is replaced** by a character typed or a paste, and erased by Backspace, Delete or Ctrl and X.
- **By word**: Ctrl with Left goes back over the spaces before the caret and then over the run before them; Ctrl with
  Right over the run after it and then the spaces, to the next word's start, as a Windows box steps. A run is of
  letters and digits (and `_`), or of the other characters, so `Panzer-Division` is three. **Ctrl and Backspace**
  erases to where Ctrl and Left would go, **Ctrl and Delete** to where Ctrl and Right would.
- **Shown**: the part of the selection on the caret's line, the one line the box shows, behind its letters in a
  translucent blue while the box has the keyboard (`CGuiTextBox.SelectionColour`).
- **Kept**: Shift and Delete still goes on; the `'` and `%` steps, Backspace at the very start and End by the stored
  length are the original's, below, with nothing selected.

- **The keyboard** goes to an edit box when it is clicked with the left button, or when a screen gives it - the
  save dialog gives `game_name` it as it opens. **It stays there until another edit box takes it**: hiding the box,
  Enter, Escape and a click on a button take nothing away. A hidden box takes no keys. A click does not move the
  caret in the original (here it does, above). **The box is offered every key before anything else** - a button's shortcut, the map - and what it takes goes
  no further, so a letter typed into it pauses nothing and selects no group.
- **What it takes**: every character as its one byte - Windows-1252 - inserted at the caret, the caret after it; and
  **Backspace, Delete, Left, Right, Home and End**, no other key. Left and Right are taken only with neither Ctrl nor
  Shift held, Delete without Shift. **Enter is taken and does nothing** - a box has no line break and no listener -
  and Escape goes past it, to `cancel`'s shortcut in the save dialog. With Ctrl held no character reaches it; there is
  no selection, no clipboard, no Up or Down. (Here the arrows and Backspace are taken with Ctrl and Shift too, above.)
- **What it refuses**, which goes on to whatever else takes keys: Tab; and where its font's `effect` is on - **the
  default; a font says `effect = no` to turn it off** [mod: `interface/core.gfx`] - the seven characters `"` `§` `¤`
  `£` `@` `{` `}`. `game_name`'s `Arial12_bold` sets nothing, so the seven are refused there.
- **At most 250 characters** typed, whatever the box's size: a character is taken and not inserted once the text
  holds 250. Text a screen sets is never cut. No `.gui` key moves the cap; there is no `maxCharacters`.
- **Backspace** erases the character before the caret - **and with the caret at the very start, the one after
  it**. **Delete** the one after it. **Home** goes to the start of the caret's line, **End** to the line's length **as
  the last edit left it**, which after the caret has moved to another line is that other line's.
- **A typed `'` also moves the caret right**, and a `%` typed without Shift left: the original's key test takes
  their codes for the arrows' (on a US layout `'` always, `%` never).
- **The box shows only the line the caret is on**: its text is laid out by the original's text layout
  (`CTextLayoutLineBreak`, section 6) to its `size` across less twice its `borderSize` - a line cut where it and one
  `O` more are wider, at the last space before the first character at which it reaches the room less the `O`, the
  space belonging to neither line, else after that character (read in `reversing/findings/FINDINGS-textdraw.md`,
  section 2.3; before the reading the last space that fits, else the most characters, *likely*) - so typing past the box's width
  jumps it to a new line. There is no scrolling sideways. **A text a screen sets leaves the caret at its end**, so a
  box shows that text's last line (`CTextLayout::SetText`, the insert putting the caret after what it inserted).
- **The line is drawn by the same object as a `textBoxType`'s text** (`reversing/findings/FINDINGS-textdraw.md`,
  section 2.2.2): handed the box's whole `size`, its border, format left and not of fixed size, so it fits, and put
  the border in from the box's corner. A line of the layout is narrower than that object's room, so it is never broken
  again.
- **So the line stands as a `textBoxType`'s that fits** (section 6; `CEditLinePlacement`): its pen **the border in
  twice** across, set left whatever the box's `format`; and its top **the border down twice** - or, where the box's
  `textureFile` gives a picture behind it, **the border and half of what the box's height leaves the line**, cut
  towards nought, the line's height being the font descriptor's `lineHeight` (the font's loader takes it positionally
  from the `common` line, `reversing/findings/FINDINGS-textdraw.md`, section 2.2.1 as amended). [exe] for the
  rule, [mod] for the sizes, border, font and picture. Each glyph is then drawn as section 6 draws every glyph, a unit
  right - and up and down as *measured* below. **Being the font's, the line obeys its colour escapes**, which take no
  room - and so does the caret's place along it: BlackICE's brigade named `§RBenito Mussolini§W` is red on the brigade
  card. At first a box being typed into drew its line plain, the section sign and the letter with it.
  *Measured* on two screenshots of the original, glyph row for glyph row: **the save dialog's `game_name`**
  (260 by 32, border 8 by 6, `small_tiles_dialog`, `Arial12_bold` of line 14 and capitals 3 to 10 down it), a name typed
  - its capitals stand 17 to 24 below the box's top, its `_` 26, its first letter's ink 17 in and every later one where
  its pen puts it, 6 + (32 - 14) / 2 = 15 and a unit up; and **the unit panel's `unitname`** (235 by 24, border 8 by 4,
  no picture, the same font) - its figures 11 to 18 below the box's top and its first letter 17 in, 4 + 4 = 8 and **not**
  a unit up. So with a picture the line's glyphs are a unit higher than without one, which the reading's arithmetic does
  not give; why was not found (`reversing/findings/FINDINGS-textdraw.md`, *What is not established*). Here a line with no
  picture is put a unit lower to cancel the unit up every glyph is drawn with. Set so, both lie on the original's row
  for row; across, each letter is within a unit of the original's, the typeface here being another (section 6).
- **All of that is the bitmap font's. A box whose font is a `font = { }` entry** [mod: `interface/*.gfx`] - the
  console's `console_edit`, in `FPS_Font` - is handed to that font's own routine, which draws with Direct3D's text
  drawing (read in `reversing/findings/FINDINGS-textdraw.md`, section 2.5): into a rectangle from the border,
  **set left and never centred up and down** - a box asks for centring only where it is `fixedsize`, and an edit box
  never is - so **the line's cell stands the border in twice each way**, whatever the box's height and whether a picture
  is behind it (`CEditLinePlacement.TrueTypeTop`). Its glyphs have no unit right and up: that is the bitmap font's half
  pixel. [exe], `likely`: whether Direct3D's own drawing would centre without a single-line flag is Direct3D's, and no
  screenshot of the original's console has been set beside ours. *Ours:* such a font is drawn as the shipped typeface
  that stands for its `fontname`, at the size whose cell - top of the tallest letter to foot of the lowest - is the
  entry's `height`, as Windows takes a positive height; a line is that cell, and the colour the entry's
  (`CGuiFonts.MakeTrueType`). The original asks the `font = { }` entries before the bitmap fonts for the loading
  screen; which it asks first for an interface element was not read - no name of the base game's is both. Before this
  reading the console's line was centred by the bitmap font's rule and drawn in a stand-in of line 16 for
  want of a descriptor: its cell stood 22 down, and its letters three units lower and a size larger than now (measured on
  screenshots of ours, the window at 1920 by 1080).
- **The caret** is the `cursor` sprite [mod: `interface/core.gfx`, `gfx/interface/textcursor`], past the box's border
  by the width of its line before it and 3, and a line's height down for each line above its own - **and a unit higher
  where a picture is behind the line**, as the line is: `game_name`'s bar, rows 5 to 20 of its picture, stands 10 to
  25 below the box's top on the screenshot, where the border's 6 puts it 11 to 26 (*measured*; no caret was seen in a
  box without a picture). **It is on for half a second and off for half a second**, and a key taken
  hides it until it next comes on - up to a second.
- **A box's `textureFile` is drawn behind its text** [mod: the `.gui`], in the nine parts of section 6 - its corners
  kept to the box's `borderSize` and the rest **stretched** between them - **from the border to 2 short of the box's
  right and bottom edges**, where the border that way is not nought. *Measured* first on a screenshot of the original's
  save dialog: `game_name`, 260 by 32 with a border of 8 by 6, shows `small_tiles_dialog`'s rim 246
  by 20 at 10 and 8 in - the picture has 2 clear all round - and set beside it ours lies on it to the pixel (the text
  and the caret were said to as well, and were two and one pixels off - the bullets above). **Read** (`reversing/findings/FINDINGS-textdraw.md`, section 2.2.2), and the
  reading gives exactly that: the object that draws the line stands the border in and shows the box less the border,
  and the picture is that less two each way. Until then it was repeated between the corners, which on these even panels
  looks the same, and an edit box with no border down - the lobby's in a game, the metaserver's - was 2 short at the
  bottom too. Every edit box of the base game's with a picture is drawn so; the unit panel's name has none.

*Ours*:

- ~~**Only a box a screen makes editable takes typing**~~ - now **every edit box does**, as the original's,
  made so as it is made (`CGuiTextBox.Initialise`), whether or not a screen asks anything of it: a click gives it the
  keyboard and it takes typing, what it holds going nowhere unless a screen reads it. **A box marked read-only**
  (`CGuiTextBox.ReadOnly`, the original's `read_only`, [exe]) still takes the keyboard on a click, but types nothing,
  shows no caret and lets every key go on; the one box the original marks is a row's name in the list of several
  selected units (`unitpanel.md`, section 3), and that row's name is now set as the single panel's is - filled once
  with the caret at its start, one line - and not filled again while it is up, where before that it was filled
  every frame. Every edit box of the windows built here was already made editable by its screen; what changes is a
  box no screen knows, such as one a mod adds to a window. Looked at with `--click`: typed into the
  single panel's name, "Qq" went in before "3. Panzer-Division"; typed into a row's, nothing. The original's layout also backspaces after every insert while the text wraps past what the box holds -
  its height, or its most lines where they are set (`reversing/findings/FINDINGS-unitrename.md`, section 5); here only a
  box given a most (`CEditText.MaxLines`) is held so, the unit panel's name to one line.
- **A character Windows-1252 has no byte for is not taken** and goes on; the original's window would be handed the
  code page's own stand-in. Text set by code puts the caret at its end, where the original's was not read.
- **A box edits bytes, in a Chinese game too** (section 6, *Text of another character set*): a name such a game gave
  a unit is held as its bytes and drawn in its box as the characters they stand for, a Western letter typed goes in
  at the caret, and the caret and Backspace go a byte at a time - so the caret may be drawn inside a Chinese
  character, and Backspace there leaves half of one, drawn as an accented letter. A Chinese character typed or
  pasted is refused as any character with no byte is. Taking them, with the system's input method switched on for
  the box, was built and taken out the same day at the user's word, never having been tried with an
  input method. *Checked*: an X typed at the end of `第 1 军` stands after it with the caret.
- ~~**The text stands where section 7 measured it**, 15 across and 9 down in the unit panel's box~~ - until
  a screenshot of the original's save dialog with a name typed showed `game_name`'s line two
  pixels lower than that and its caret one higher, and the reading's placing (above) was taken with the one unit
  measured. The caret's bar on that screenshot stands a unit right of ours, the line before it being a unit wider in
  the original's font than in the typeface here.

Not established: whether the original lets an Escape typed into the box insert its character before `cancel` takes
it; where the caret goes across a space a line was cut at. How a button matches its shortcut is read
(section 7): `ENTER` is the character, which the box with the keyboard takes first, so there Enter presses no button.

## 9. Elements that keep their size

**Ours, built**, with the interface's scale (`gameoptions.md`, section 3) - the user's word: "it
would be good to have a way to make some elements dont scale. The background image in the main menu and the
background image in the production window (and the other windows)". A backdrop is made to fill a screen; with the
interface drawn smaller the canvas is larger than it was made for, and it stops short of the edges.

- **A mod lists them by name** under a top-level key of an interface file, beside `guiTypes`:
  `openhoi_unscaled = { frontend_backdrop bg_main_menus topcolor_production }` (`CGuiTypes.UnscaledKey`). A window a mod declares in its interface language (`uilanguage.md`) stands by that alone, listed here or not. The
  original reads `guiTypes` alone of a file's top level (section 1), so the list is nothing to it wherever it
  stands; a mod for an enhanced game keeps it in `interface/openhoi/`. BlackICE's is
  `interface/openhoi/unscaled.gui`: the front end's backdrop, the picture behind the country screens and their
  seven hazes. **With no list nothing keeps its size**, the base game's elements among them.
- **A name is an element's**, matched without regard to case, at the top level or inside a window at any depth, in
  any file, whether read before the list or after; every element of that name is marked
  (`CGuiType.KeepsSize`). A name no element has is reported. A window listed takes what is in it along; what is in
  it is not itself marked.
- **What it does** (`CGuiObject.ShowUiScale`): the element stands where, and as large as, it stands with the scale
  at 1. The canvas is one over the scale as large, so its place from the point its orientation names and its size
  are multiplied by the same: its offsets from its anchor are moved, and the node is scaled about its corner. It
  follows the scale as it changes, a slider let go in the game options among it. A window that is the screen
  (`fullScreen`) is made the screen as it is at a scale of 1.
- **A screen's own scale goes on top** (`CGuiObject.OwnScale`): `bg_main_menus` is made to cover the screen by the
  original's rule (`countryviews.md`, section 6), which is then asked of the screen as it is at a scale of 1.
- Not for an element a screen moves by its own offsets - a window dragged or put where one was dragged
  (`CGuiWindow.DragTo`, the restructuring window's - `restructure.md`, section 6), an entry of a list: `CGuiWindow.MoveTo`
  writes offsets this would overwrite at the next change of scale. None such is a backdrop.

Tried with `--click` in BlackICE's working copy, played from a linked stand-in install: the main
menu at 70% with its backdrop over the whole screen as at 100%; the diplomacy screen at 70% beside one at 100%, the
haze the same band on both; and the scale taken to 70% by the slider with the backdrop on screen, which stayed.
The other six country screens were not looked at.

**Text kept to one line** - ours, built at the user's word, the lobby's chosen nation's name broken over its
flag ("UNITED KINGDOM", "REPUBLIC OF CHINA"): a mod lists text boxes under a second top-level key beside `guiTypes`,
`openhoi_one_line = { selected_nation_label }` (`CGuiTypes.OneLineKey`, `CGuiType.OneLine`), read and matched as
`openhoi_unscaled` is, a name no element has reported. Such a box's text is not broken into lines - a line break in it
is a space - and where it is wider than the box's `maxWidth` less its border twice, it is drawn smaller, by the share
that fits, about the box's corner and kept in the middle of its line's height (`CGuiTextBox._squeeze`). The original
breaks it, as before; BlackICE's is `interface/openhoi/oneline.gui`. A name may be given with its window,
`"tech_details/name"`, for the element of that name directly in a window of that name alone - one of the many called
`name` - in either list.

## What is not established, in one place

1. ~~**The table of colours a font with no `colorcodes` falls back to**: who fills it, and
   with what.~~ Read (section 6): every font's `colorcodes`, the first value for
   a letter standing, the files in the one listing that puts `chatfonts.gfx` first - read live
   in BlackICE the same day.
2. **How a text box lays its text out**, beyond section 6 (where a line breaks, the cut of a
   `fixedsize` box, how the two kinds of text box differ in breaking, and where a `textBoxType`
   places its lines and cuts them off are read, and so are the line an edit box
   shows, the box a button's caption is given and the nine parts of a `textBoxType`'s picture): the
   five orientations other than the upper left and right, why the pictures sit half a pixel the other
   way from the text, which container crops a `textBoxType`'s picture, and why an edit box's line with
   a picture behind it stands a unit higher than the reading's arithmetic and one without does not
   (section 8) - which may mean a `textBoxType` with no picture is drawn a unit too high here, since
   both lines go through the one routine; no screenshot has shown one.
3. **Where the position is measured to** - that it is the upper left corner is a fit on
   the files - and how `rotation` and `scale` turn and size an icon. A quarter turn is applied
   as section 7 says - one way for a bar and another for a flag - all measured on screenshots of
   the original, none read. Why a bar's picture is drawn upside down is read in part (section 5, `likely`).
4. **The keys each kind takes, other than a window's.**
5. **Which of two buttons or icons of one name is found.**
6. **What frame 0 draws**, and whether an icon's frames are counted from nought.
7. **Whether code sets the frame of a multi-frame button that names none** - 88 in the
   base game, the map mode buttons among them - where the original otherwise takes the
   frame from the button's state (section 5; `reversing/findings/FINDINGS-buttonstatefx.md`,
   *Not established*). Which sprites `buttonstate.fx` is for is read: every plain one.
8. **Which look each element kind gives a shield**, and so when `over`, `down` and
   `disable` show (`reversing/findings/FINDINGS-maskedflag.md`, *Not established*): here a
   button's own, as any button's, and an icon's where its screen sets one.
9. **What `transparencecheck` tests**, and against which texture.
10. **Tooltips** are read and built: `tooltips.md` is the spec, and says what of
    them is open. `pdx_tooltip`, which the original reads back nowhere, is read past; a button's
    three tooltip keys make its own tooltip box - no file of the original's or of
    BlackICE's gives any of them a value.
11. **How a scrollbar lays itself out** - and a box of overlapping elements, until it was read
    (section 2). The scrollbar is drawn by the plain reading of its declaration. The list box was too,
    until it was read. Of the list box there is left (where its scrollbar stands is read, section 2): how far
    a notch of the wheel moves it, and how a list that goes by its lines' heights scrolls.
12. ~~**Which frame a ticked checkbox shows.** The second here (section 7), unread.~~ Read
    (section 7): the second, and the fourth while switched off.
13. **Which element takes a click.** How the original hands the mouse to an element was
    not read, beyond a sprite's own test of a pixel (section 5), whose caller was not
    found; two things are known from watching the original. A list box does
    not keep a click from what it lies over (section 2), and **an icon does not keep
    one from a button under it** - a click on the counter of a line of a list picks the
    line. Here a button, a scrollbar and any icon not `allwaystransparent`
    take a click, the uppermost first, and a window, a text box and a list box do not;
    an icon hands what the mouse does to it on to the uppermost button of its own
    window drawn under it, and keeps it from the map either way. That it is only a
    button of the same window, and that an icon still keeps a click from an icon, a
    scrollbar or a button of another window beneath it, is *ours*.

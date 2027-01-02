# The interface language's check: `OpenHOI3.UiCheck`

`tools/OpenHOI3.UiCheck`, the tool of `docs/mechanics/uilanguage.md`, section 20.2: it loads an install and a mod as the
client does, opens every window the mod's `.ui` files declare under every theme, every density, a list of screens and
every language the mod has words in, lays each out with `CUiLayout` and runs every rule of `CUiCheck` on it - the very
code the client runs - with no window and no engine. It references `OpenHOI3.Content` and `OpenHOI3.Interface` alone:
words are measured from the typefaces' own files and pictures from their headers (section 4). It reads the install and
writes nothing but the `json=`, the `faces=` and the `accept=` file.

## 1. Running it

    dotnet run --project tools/OpenHOI3.UiCheck -- [<install>] mod=<name> [options]

| argument | |
| --- | --- |
| `<install>` | the install's folder. Where none is given it is found as the client finds one: a `Hearts of Iron 3` folder up from the repository, then, off Windows, Steam's libraries |
| `mod=<name>` | the mod of `tfh/mod/<name>.mod` laid over the install, as the client's `--mod=`; `mod=A\|B` several, the dependency last (`docs/savecheck.md`) |
| `userdir=<folder>` | the player's folder, where a descriptor outside the install is listed from: how a mod's working copy is checked (`CLAUDE.md`, *Building and running*) |
| `window=<a,b>` | these windows alone, by their declared name (`parent/window` or the bare one) |
| `theme=<a,b>`, `density=<a,b>` | these themes, these densities alone |
| `shapes=<WxH[@scale],...>` | the screens, in pixels, each at the interface scale after `@` or at each of `scales=` (section 3) |
| `scales=<1,0.5>` | the interface scales each screen of `shapes=` (or of the default list) is tried at; 1 where not given |
| `languages=<english,german>` or `languages=all` | the languages measured; where not given, every language a field of the mod's own tables (`localisation/openhoi/*.csv`) has words in, English where none has |
| `fonts=<folder>` | the shipped typefaces; the repository's `fonts/`, found up from the tool, where not given |
| `accepted=<file>` | the findings the mod accepts (section 6): they are counted and gate nothing |
| `accept=<file>` | everything found written into that file as accepted, each reason in it kept |
| `json=<file>` | the findings written as JSON too: the exit code, the reports at load, the windows, the looks, and each finding with its looks |
| `faces=<file>` | every window's face written into a file, node by node: what it draws, its style in every state, its materials' parameters, its motions and sounds, **every token followed to its figure**. Two such files are the same where the looks are, so that a token given a new name, a figure made one, or a style parted in two is shown to have changed nothing: `theme=black_ice faces=before.txt`, the change, `faces=after.txt`, `cmp` |
| `contrast=<3.5>` | words that stand out from what lies under them by less than so much (WCAG 2's ratio: 21 black on white, 1 nothing) told as *hard to read*, at rest and with every node pointed at and chosen: how a theme's inks are tried on its plates over every window at once. A material counts as its layer's colour, a picture not at all, and a row lies on the theme's `page` |
| `every` | every look of each finding listed, not the first three, and the accepted ones with them |

The run's own lines - the install, the layers, what was read, the typeface chosen for each font and the time - go to the
error stream; the findings to the output.

**Exit**: 2 where reading the `.ui` files reported anything (`uilanguage.md`, section 20.1), or a look reported a token
no layer gives, or the run could not start; else 1 where any finding was made that is neither a note nor accepted; else 0. The notes are
*close*, *not themeable* and *no sample* (20.2) and *hard to read* (`contrast=`), which gate nothing.

## 2. What it reads

As the client reads it, and nothing else: the `.gui` declarations (`CGuiTypes.Load`, the mod's `interface/openhoi/`
among them); the `.ui` set checked against them (`CUiLoader.Load`) - so every report of section 20.1 is a report of the
tool's, a name left out without `omit` among them; the `.gfx` files' sprites, `bitmapfont` files and `font = { }`
entries, as `CSpriteTypes`, `CGuiFonts` and `CTrueTypeFontReader` read them; and the localisation of every language
measured (`CLocalisation.Load`, the enhanced tables after the rest). In a faithful game, or with no `.ui` file in any
layer, nothing is opened and the run says so and ends 0.

A window that failed at load is built from its `.gui` declaration in the client and is not opened here; its faults are
among the reports at load.

## 3. The looks

Every window is opened under each **look**: a theme, a density, a screen and a language. Themes and densities are every
one the set declares - the densities of the top level and `default` - each chosen by name at every screen where it can be
had: a canvas under some density's `below` has that one whatever is chosen, and one not `offered` is had nowhere else, so
the others are passed over there (`uilanguage.md`, section 18).

**The screens** where `shapes=` does not say, each at the interface scale of 1, and one at the least the slider gives, 0.5
(`gameoptions.md`, section 3) - six in all:

| screen | its shape | the canvas at 1 | a unit, in pixels |
| --- | --- | --- | --- |
| 1920 x 1080 | 16:9, the common one | 1920 x 1080 | 1 |
| 1366 x 768 | 16:9, the common small laptop | 1921 x 1080 | 0.711 |
| 2560 x 1080 | 21:9 | 2560 x 1080 | 1 |
| 1680 x 1050 | 16:10 | 1920 x 1200 | 0.875 |
| 1280 x 1024 | 5:4, the tallest | 1920 x 1536 | 0.667 |
| 3840 x 2160 at 0.5 | the widest canvas there is | 3840 x 2160 | 1 |

**Half scale is tried where it is of use**, on a screen of two thousand lines, to see the windows on the largest canvas. On
a screen of a thousand it halves every key while the words stay at the least size that can be read, so that no window
of any mod keeps the rules there; `scales=1,0.5` tries it all the same.

**The canvas is the client's** (`project.godot`): a base of 1920 by 1080, stretched as `canvas_items` with the aspect
`expand` - shown at the smaller of the screen's two ratios to the base and widened or heightened to fill the screen at it -
then divided by the interface scale. Where the mod holds the stretch (`canvas = { least_scale = 0.75 }`, `uilanguage.md`,
section 18) a smaller screen has a smaller canvas instead: 1024 x 768 one of 1365 x 1024. The table is for a mod that
does not. So a screen taller than 16:9 gives a canvas taller than 1080, and 0.5 doubles the
canvas. **A unit in pixels** - the stretch times the scale - is what layout rounds edges by and what the least text size
(`least_text`, 11 where a theme gives none) and the least hit (`least_hit`, 16) are judged in - the least hit at the
interface scale, since who asks for half the interface asks for half its keys.

**A window with a panel that `widens`** (`uilanguage.md`, section 10.4) is opened once more for each of them with that panel made
wide, and what is found there ends *with `<panel>` made wide*.

**Where a window stands**: its `place` (`uilanguage.md`, section 11.3) measured on the canvas; where it gives none, where
its `.gui` declaration puts it - its position from its orientation's point on the canvas, for a window at the top level of
the files; at the corner, for one inside another. **The anchors** are `screen` and `host`, and stand-ins for what only a
running game has, so that what is measured from it is laid out on the screen: a named part of another window
(`node:topbar/alerts`) is where that window's own declaration puts it under the same look; `window:<name>` is a panel 440
wide at the left; `beside`, a key in that panel; `minimap` and `topbar`, the empty rectangles they are with no game.

## 4. What it measures with

**A row, and a window put in another**, is as wide as what holds it says, which only that knows: `sample_width = 650` on the
window is what the check lays it out in, at the corner. Where such a window stands on the screen is not known, so nothing
of it is outside the screen; how high it is given, neither, so one that fills what holds it down too is as high as its
`.gui` declaration, and a `fill` in it with no height left is not judged.

**Words.** Each node is measured writing, in the language of the look: its `sample`; its `text`; an element's `.gui`
declaration's text (a text box's `text`, a button's `buttonText`); each the language's words where the key is one and as
written where not. A button that says none draws its picture and is sized by it. **A binding is written out as far as it
is known here**: `[loc:KEY]` is the key's words, `[element:name.plain]` what that element says by its own sample or
declaration.

**What only a running game knows is a guess**: a `text` element that says none of these is twelve of its typeface's
widest capital (20.2); a fact, a page's or a row's data in a binding is two figures. Where a guess does not fit it is a
note, *no sample*, and no fault: give the node a `sample` as long as what the game writes there, and the check knows. The
placeholder a `.gui` file has for a text its screen fills is taken at its word.

**The typeface** a text is measured in is chosen as the client chooses what it draws (`interface.md`, section 6):

- a font token's `file`: that file, in whichever layer has it;
- its `gui`, and an element whose style names no typeface - in its `.gui` declaration's font (`uilanguage.md`, 11.1): the
  `bitmapfont`'s file, or the name itself; a `.ttf` or `.otf` of that name beside its descriptor; else, where the glyph
  texture's capital H stands 38 pixels or more, **its own glyphs** - the descriptor's advances over its line, at the size,
  with no kerning, as the client draws it; else the shipped typeface that stands for the one its descriptor names, at its
  weight (the client's table, `src/Gfx/CShippedTypefaces`, copied into `CShippedStandIns` and kept in step by hand); Noto
  Sans SC for a Chinese descriptor; Liberation Sans for a typeface not downloaded, as Breitkopf Fraktur may not be. A
  `font = { }` entry is its `fontname`'s stand-in;
- no font at all: the engine's own, Liberation Sans.

Each typeface chosen is listed at the end of the run.

**The metrics** are the file's own, read by `COpenTypeReader` (`lib/OpenHOI3.Content/Gui`): the em; the line, the
ascender less the descender, as Godot's font height is; each character's glyph (`cmap` format 12, else 4) and its advance
(`hmtx`); and **the kerning**, as a shaper applies it to Latin text - the `GPOS` table's pair adjustments of lookup type
2 (by glyphs and by classes, inside extensions too) under the `kern` feature of the `latn` script's default language,
both glyphs' advances counted; the old `kern` table's pairs where the file has no `GPOS`. A run's width is the
advances and the kerning at the size, plus `spacing` after every character but the last; with `figures = tabular` every
digit takes the widest digit's advance and no kerning; colour escapes take no room; words wrap greedily (`CUiWordWrap`).

**Not followed**, of what the client's shaping does: ligatures (`liga`), marks, contextual kerning, a variable
typeface's other instances (its default is read: EB Garamond and Noto Sans SC are read at their regular weight where the
client draws a bold one heavier), and Godot's placing of glyphs on its pixel grid. **Set beside HarfBuzz 15.1** - the
shaper Godot lays text out with - on eight lines in the ten shipped typefaces: the widths are HarfBuzz's to
the unit of the typeface on every line with no ligature in it, where advances alone were up to 0.84 of an em off (EB
Garamond, "AVATAR WAVE Today"); on "office affluent fjord" ligatures leave 0.05 to 0.08 of an em in Fira Sans and Barlow
Condensed and 0.29 in EB Garamond. At a size of 17 that is up to 5 units on a line full of them, and so a text within
two units of its room is reported as *close*, not as fitting (20.2). `OpenTypeReaderTests` keep six of the lines.

**Pictures** are measured from their headers (`CPictureHeader`): a sprite of the `.gfx` files - a cornered tile or a
progress bar by the `size` it declares, any other by its texture's header, a frame its width over `noOfFrames` - or a
file of the mod's by its path, one frame; a texture found as the client finds one (`ResolveTexture`, `.tga` asked for as
`.dds` first). DDS, TGA, PNG, BMP and JPEG are read, by their content and not their name. A name found nowhere is said at
the end, and laid out at the size its keys give.

## 5. What it reports

The rules are `CUiCheck`'s (`lib/OpenHOI3.Interface/Ui/Check`), each run on every window under every look:

| kind | rule |
| --- | --- |
| missing | a name placed that the window's `.gui` declaration lacks (at load the window fails, so this is seen at load) |
| left out | a name of the declaration's that no variant places and `omit` does not list |
| does not fit | words wider or taller than their room after their `fit` - a line may be a quarter of its size higher than its room, which is the air over its capitals -; a container whose children overflow it with every one at its least; a `fill` with nothing left to take |
| no sample | the same of words that are a guess (section 4), and of a container only such words make too large (a note) |
| close | words within two units of a room that something else sized - a fixed width, a fill, a column - on one line (a note) |
| cut off | words cut by an ellipsis, a clip or `lines`; words raised to the least size that then take more lines than at their own size, *a design to look at*; a node, turned as it is drawn, outside a clip above it or outside the screen by more than a pixel. Of a container it is what it holds that counts, so a plate that runs under the screen's edge is none; words with no colour or no opacity are not words to be read |
| too small | words under the least size in the screen's pixels; the hit area of what a player presses - a button, a checkbox, an edit box, a scrollbar, a key, a field - under `least_hit` on a side |
| overlap | two siblings of a `free` overlapping, but for a line (`rule`) that crosses another or ends on what it leads to; two hit areas overlapping, one of them to be pressed; each where the later does not say `over = yes` and it is more than a pixel |
| blur in a group | a veil, or a material that reads the screen, inside a `tilt`, `lean` or `fade` group or on the HUD's tilted plane |
| hit not drawn | an element's hit area - its drawn shape with its style's lift, scale and turn - elsewhere than the box layout gave it, which is where the engine places the element |
| not themeable | a colour written out, or a bare length, in a window (a note) |
| report | what resolving a look said - a token no layer gives - printed as `look:` before the windows |

**One finding, many looks.** The same finding under several looks is printed once, with the looks it was found under -
`[every look]`, or the first three and how many more - and where the looks gave it other figures (a room of 60 at one
screen and of 42 at another) with the first look's words and *the figures vary by look*. Findings are grouped by window,
each with its file and line; a file outside the install, as a mod's working copy is, is written from its `interface/` on.

## 6. What a mod accepts

A mod of some size has findings that are meant so: a handle that hangs over the screen's edge, a key a pixel under the
least on the smallest screen. `accept=<file>` writes everything a run found into a text file the mod keeps; a run with
`accepted=<file>` then counts those and **ends 1 only for what is new**, which is how the tool guards a mod's files. A
line is, with tabs between them: how many, the kind, the window, the file, the finding with `#` for every figure, and why
it is accepted, which is written by hand and kept as the file is written anew. The line number of the finding is not in
it, so that a file edited above it is still the same finding; the count is, so that one more is new. One that is no
longer found is said as a note, to be taken out. Reports (section 5) cannot be accepted.

## 7. What it gives on BlackICE

    dotnet run --project tools/OpenHOI3.UiCheck -- mod="BlackICE GitHub" accepted=<the mod>/tools/openhoi/uicheck_accepted.txt

384 windows under 20 looks, in some seven seconds: every `.ui` file read clean, 58 findings, all of them in the mod's
file with their reasons, exit 0. More than half are keys a pixel to three under the least on screens of 1050 lines and
fewer; seven, marked *OPEN* there, are words cut on such a screen, whole in their tooltip; the rest is meant so. The first run
gave 1,725: most were the tool's own faults - bindings measured as they are written, plates that bleed over the edge -
or half scale on small screens, and some eighty were the mod's and are mended.

The tests, `tests/.../Tools/UiCheckRunTests`, `Interface/Ui/UiCheckTests` and `Content/OpenTypeReaderTests`, write a fake
install of their own - a window made to break the rules, one that keeps them, one with faults at load, one with bindings,
a sprite of two frames on a picture that is only a PNG's header, the repository's Liberation Sans under the mod's own
name - and check each run's findings, its exit and the accepted file.

## 8. Not built

- *unused* and *differs* (`against=`) of 20.2's table, and `reference`, which writes `docs/uireference.md` from the
  registry;
- `sample_rows` on a list: a list's rows are a screen's (`each`, a later version) and are not laid out here;
- the client's `--uicheck`, which reports the same rules from the windows actually laid out;
- shaping by HarfBuzz itself (20.2's fallback), which the figures of section 4 do not yet ask for.

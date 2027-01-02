# Rivers and crossings in the map editor

**Ours, built** after province shapes (`mapshapes.md`), in the same window (`mapeditor.md`): a mod's `rivers.bmp` drawn, widened and
erased, what counts as a river crossing shown with the reason, and the ways of `adjacencies.csv` - rivers, straits, canals, walls - set by hand.

## 1. What a river is

**`map/rivers.bmp` is two things at once**, and the original never sets them beside each other:

- **What is drawn** (`mechanics/mapdraw.md`, section 4). A number 0 is a source; from it the river is followed pixel by pixel, east, west, north
  or south and never at a slant, over the numbers 2 to 11 - the width, 2 the narrowest - until water, a number 1, which joins it to the river
  beyond, or nothing more to step on. 12 to 22 are the same with a mouth picture; neither map uses them. [exe]
- **What is crossed** (`mechanics/movement.md`, section 2). A way between two provinces is a river where the walk from the one's units'
  point to the other's meets any pixel numbered under 254. Each direction is walked by itself. [exe]

In an enhanced game that declares **kinds of river** (`mechanics/movement.md`, section 2a) the width also says which kind a crossing is, a border
is a river both ways or neither, and a row may name a kind or make the border open land. The view, the sheet and the checks go by that. A row of type `river` is then of the kind called so, as any
kind's name is.

So a river can be drawn along a border that does not count as one, and the reverse. **A row of type `river` in `adjacencies.csv`** [mod] makes a
border a river both ways whatever the picture says. No row makes one *not* a river in the original: the walk comes after the file.

**Two traps for who paints by hand:**

- A river closed into a ring is followed for ever: the original would stand still as it makes its rivers (read, not tried).
- The original makes its caches again only where one of a list of files changed, and `rivers.bmp` is in neither list (`mechanics/map.md`,
  section 6; `mechanics/mapdraw.md`, section 4). Painted alone, the crossings stay as they were and new sources are not followed.
  `terrain.txt` is in both, so a saved river writes a line at its end, as a saved climate does.

## 2. What is shown

**The view *Rivers and river crossings***: the numbers pixel by pixel, a source green, a junction red, a river from light to dark with its width - or, with kinds of
river, in its kind's colour, as the borders it makes a plain crossing are in place of white (`CInspectorViews.KindColour`); and
the borders between land provinces (`CRiverFacts`, `ERiverBorder`):

| border | colour | BlackICE | base game |
| --- | --- | --- | --- |
| a river both ways | white | 5,401 | 5,357 |
| a river one way only | orange | 454 | 452 |
| a river both ways, with none within a pixel of it: the walks meet one that runs elsewhere | pink | 289 | 283 |
| a river along nine tenths of it and more, and no crossing | yellow | 5 | 5 |

For the province chosen the walks are drawn, from its units to each neighbour's, with a ring where one meets a river. The sheet says for
each neighbour why it is one: the pixel met, or the row of `adjacencies.csv`.

**Units standing on a river make every way out a crossing**, wherever it leads: 15 provinces of BlackICE's, Budapest one of them. The user's word
is that they are not moved off it by a button but warned of: in *Move points*, in *Crossings and straits*, on the sheet, as a check, and by their
mark on the map, which is red.

**The checks** (`mapinspector.md`, section 5):

| check | what it finds | BlackICE's own | in the base game |
| --- | --- | --- | --- |
| `river_paint` | a ring, river pixels no source leads to, a source alone, a river that ends a pixel or two short of another, a junction to nothing | 2 | 2 |
| `units_on_river` | units that stand on a river | 1 | 16 |
| `river_one_way` | a crossing one way and none the other | 17 | 452 |
| `river_elsewhere` | a crossing both ways with no river on the border | 8 | 283 |
| `river_uncounted` | a river all along a border that is no crossing | 0 | 5 |

BlackICE's two of `river_paint` are one place: two rivers between Choibalsan and Gen He that stop a pixel short of each other. A river that ends a pixel or two before
the water is none of them: 218 do.

## 3. The tools

- **Draw a river**: a click at its source, then point after point. What is between two points is found (`CRiverDraft`): never at a slant, never beside another
  river or itself, where the game would step over and follow that instead, and - with a tick - along the provinces' borders. It ends by itself at
  the first pixel of water, and on another river, with the junction set. **Begun on a river that ends on land it goes on with it; ended on a source it
  lengthens that river upstream.** Its width grows evenly from one end to the other, in the numbers
  of `rivers.bmp` and `openhoi_rivers.txt`, 2 to 11, each with its kind's name beside it. Right button or Ctrl and Z: the last point back; Enter: finish; Escape: cancel.
- **Change a river**: a click chooses one whole, a second cuts a stretch out of it. It is given a width, or erased: what is left below gets a source, what is too short
  to be a river goes with it, and a river that ran into it keeps its junction, for one drawn there again.
- **Crossings and straits**: the province chosen and one beside it, or any other with the right button. What the way is and why, and what it is to be: by the map, a river, a
  strait through a sea, a canal - which the original reads as an ordinary way - or impassable. In an enhanced game also each kind of river the mod
  declares, and open land; in a faithful one it says, where the map makes a river, that no row can undo that.

**The map follows at the end of a stroke**: its rivers are traced and made into strips anew (`CMapSurface.SetRivers`), about a seventh of a second unoptimised.
**What became a river crossing or ceased to be one is said at the foot of the screen**, whatever did it: a river, a border moved, a split, the units moved, a row -
and with kinds of river also one that is of another kind now.
Rivers do not move with a border.

A river that would change how another is followed, or close a ring, is taken back and refused.

## 4. Saving

As everything else (`mapeditor.md`, section 3). `rivers.bmp` keeps every byte but the painted pixels'; `adjacencies.csv` every row but those changed, a new
one put before the row of minus ones with the two names as its comment (`CAdjacenciesText`), one taken back with the comment it had. Nothing has to be read again after.

## 5. Where the code is, and how it was tried

`lib/OpenHOI3.Content/MapCheck/CRiverFacts` follows the rivers, pixel for pixel as `CRiverTracer` does for the drawing, and keeps the borders up;
`CMapFacts.Way` is a way as `CMapGraph` makes it, by the same walk (`CMapWalk`). `MapEdit/CMapEditorRivers`, `CRiverDraft`, `CAdjacenciesText` change them. The window's side is
`src/MapInspector/CMapInspectorRivers`, the surface's `src/Map/CMapSurfaceRivers`. Tested (`MapRiversTests`). A developer's steps have `point:x,y` and `other:` more.

**Tried on 2026-12-16**, all of it on copies:

- every way of BlackICE's map, 83,622, is the editor's as it is the game's; the base game's still agree with the original's own cache to the last (`savecheck.md`, `adjacency`);
- 1,500 changes at random on BlackICE's map - rivers drawn, erased and widened, points, borders, rows - with what is kept up set beside the whole made anew
  63 times: alike each time, every river followed as it is drawn, none drawn refused; and all undone, the picture as it was read;
- in the client with the mouse's own events on every control, the window's by a probe taken out again. Saved, the four files differ in what was changed and nothing else.

**Seen in the original** by the user: it "works in the original just fine".

## 6. Left out

The kinds of river themselves, which are declared in `map/openhoi_rivers.txt` by hand; the mouth pictures of the numbers 12 to 22, kept where they are painted and not offered.

# The map editor: province shapes

**Ours, built**: the last of three stages (`mapinspector.md`, `mapeditor.md`). Borders and the coast moved with a brush, a
province split off another, two made one, in the editor's window and saved the same way.

## 1. What a map's files hold of a shape

On BlackICE's map (`87ecd368c`): 14,200 provinces, 10,653 of them land, half of those under 117 pixels.

- **A border between two provinces of a kind is one file's**, `provinces.bmp`.
- **A new province is eight files'**: `provinces.bmp`, a row of `definition.csv`, `max_provinces` in `default.map` - and `sea_starts` for one of the sea -
  a block of `positions.txt`, the lists of `continent.txt` and `region.txt` that hold the old one, a file in `history/provinces`, and a row of the
  localisation's names.
- **An enhanced mod's weather regions are one more**, `map/openhoi_weather_regions.txt`, where it has them: a new province goes behind the
  one it was split off, so that its weather is the same. A province is in one region at most, so one merged is taken out and nothing put
  in its place - it may leave a region with none - and a number used again is taken out of the region of the province that had it.
- **The coast is two**: `provinces.bmp` by whose pixel it is, `terrain.bmp` by whether it is water.
- **Numbers run from 1 without a gap** (`mechanics/map.md`, section 2), and `max_provinces` is one more than the last.
- **Scripts name provinces by number**: 3,612 of the 10,653 land provinces somewhere outside `map` and `history/provinces`. (4,859 was said
  first, with the ministers' numbers among them.)

## 2. The tools

In the *Edit* tab. A province is chosen with the right button, or as anywhere in the window.

- **Move borders**: the brush gives pixels to the province chosen, land to land and sea to sea. A province's last pixel stays its
  own. A province left in more pieces than before is told of as the stroke ends.
- **Move the coast**: the same, land taking sea and sea taking land, `terrain.bmp` painted with it: new land with what the province is
  painted with most, new water with what the sea there is.
- **Split**: the part that becomes new cut off by a line dragged across the province, or painted - the left button adds, the right takes
  off - and a name. It is one change, undone as one.
- **Merge**: the province chosen taken in by one beside it, the one with the longest common border offered first. **Not while the mod's
  files name it** (the user's word): the list says where, file and line, and each can be copied or opened.

**The new borders are drawn in yellow over the map**, whatever the view, and the view *Provinces* shows whose each pixel is. The map's own
borders and ground hang on meshes made of the shapes, and follow once it is saved and read again, some nine seconds.

What hangs on a shape follows at once: the box, the neighbours and the pieces; the points `positions.txt` does not give, which stand in the
middle of the box; the terrain counted about the name, the weather, the findings.

## 3. A split

**The new province gets** (the user's word, as BlackICE's own splits did it) the owner, the controller, the cores, the terrain and the
infrastructure, at the start and at every later date of the old one's history file. **Industry, resources, manpower, leadership, victory
points and buildings stay with the old one** (`CProvinceHistory`).

- **Its number** is one left without a pixel by a merge, or else the next. **Its colour** is the next free one after the old one's.
- **Its points**: its name in the middle of the part, and a place for each kind of building the old one has one for, spread over the part; a
  port and a coastal fort only where the part has water beside it. Points of the old one that lay in the part come back into its own.
- **In the lists** it stands right behind the old one.
- Its history file's name has no accents, since the original reads no file with one; its name in the game keeps them.

**Set beside BlackICE's own splits by hand** (`4608c8387`, three of them, and `640981ccd`): the map before each, split along the same pixels, gives the same
`provinces.bmp`, `definition.csv` - the colours too - `default.map`, `continent.txt`, `region.txt`, names and history files, byte for byte but for a space missing in
one line of the maker's. The points stand elsewhere in the part.

## 4. A merge

Its pixels go to the other, its block, its history file and its place in every list go; a list left empty by it keeps the other in its
place. **Its number stays without a pixel**, its row of `definition.csv` with it, and the next split takes it. Where it was the last number, it
goes too.

**What the original does with a province without a pixel nobody knows**: neither map has one, and the fact base has not read it. One merge is to be
tried there before more are made. This engine plays such a map: a copy of BlackICE's with one split and 26 merges ran five days.

Where the base game's own history file names the province and the mod does not replace it, it stays: a mod cannot take it away.

**What counts as naming it** (`CProvinceMentions`) is told by the key, most numbers of a script being something else: `controls`, `owns`,
`capital`, `is_core`, `add_core`, `remove_core`, `province_id`, `where`, `province`, `location` and `base`, a unit made in it, a block headed by its number -
but a minister's or a leader's - `GetProvince(` in the Lua, and the map's ways and weather zones. A name or a number worked out by a script
is not found.

## 5. Saving

As `mapeditor.md`, section 3, with two things more. **A split or a merge makes another map of it: games saved before do not fit it**, in the
original as here; it is asked about first. And the map is read again after, so that what is done up to there can no longer be
undone - the files as they were are in the backups.

## 6. The checks it brought

`CoastDiffers` - land painted as water, or water as land - and `PortOnLand` - a port that opens onto no sea, which is how the original finds a port
(`mechanics/fleetsandair.md`, section 2). BlackICE has 9 and 1 of its own, the base game 14 and 34.

## 7. Where the code is

`lib/OpenHOI3.Content/MapEdit`: `CMapEditorShapes` and the files it writes, `CDefinitionText`, `CDefaultMapText`, `CProvinceLists`, `CProvinceHistory`,
`CProvinceNamesText`, `CPositionsText`; `CProvinceMentions`. `CMapFacts` holds the shapes as edited, apart from the map as read. Tested
(`MapShapesTests`). The window's side is `src/MapInspector/CMapInspectorShapes`. A developer's steps have `part:` and `name:` more.

**Tried in the client** on a copy of BlackICE, with the mouse's own events on every control: split, saved, read again, merged back, the
coast moved. Nothing of it on BlackICE's own checkout.

## 8. Left out

Rivers, straits and canals, which are `maprivers.md`; making a region or a continent; giving a province
that is there another number.

# The map editor

**Ours, built**: the second of three stages (`mapinspector.md`), in the inspector's window. It paints a mod's
`terrain.bmp` and `climate.bmp`, moves the points of `positions.txt`, and says in `terrain.txt` what a palette number stands for. It is also
how BlackICE's provinces too cold or too warm are to be mended: by repainting (the user's word), not by an option of the engine.

## 1. Terrain and paint

Two keys of `terrain.txt` are both called `color`, and only one is paint:

- in `categories`, a terrain's own colour, three numbers: what a province is coloured in on the terrain map mode;
- in an entry below them, **a palette number of `terrain.bmp`**: its `type` is the terrain a pixel of that number means, its `priority`
  the picture of `texturesheet.tga` the ground is drawn with, counted along the sheet's rows of sixteen.

**So the terrain and the look of a number are told apart**, and a terrain no entry names cannot be painted at all. In BlackICE
twelve have none - `mountain_jungle`, `hills_desert`, `hills_jungle`, `highlands`, `swamp` and seven more. Battles and movement go by the
history file and do not mind; the weather goes by the paint (`mechanics/weather.md`, section 1), so a jungle mountain is painted as
plain mountain and 18 degrees too cold.

## 2. Editing

**The Edit tab asks for the folder first**: the mod's own is offered, and another can be chosen where the mod played is a copy of the
folder its maker works in - BlackICE's in the install is. Another folder's map is then read in its place, so that what is seen is
what is edited. The folder is remembered for that mod in `openhoi_mapeditor.txt` in the player's folder (`CMapEditorFolders`). Then:

- **Paint terrain**, on whichever view of the map is up - no tool but the climate's changes it (the user's word): a
  terrain and one of its looks, or a right click on the map to take what is there; a brush of 1 to 40 pixels,
  Ctrl and the wheel too; held to the province the stroke begins in, or free. **Land is painted on land only and water on water
  only**: the coast is made where the two meet, and has a tool of its own (`mapshapes.md`).
- **Paint climate**: the same, chosen by its degrees. Only the one pixel a province's units stand on counts for it.
  **Where an enhanced mod has climates of its own** (`map/openhoi_climates.txt`, `mechanics/weather.md`, section 1a) a number of
  `climate.bmp` is one of them and no temperature: it is chosen by name, with its winter and summer told, and a number no climate has is
  shown in a colour of its own. A weather region counts before the climate, so the brush says where the province chosen is in one that
  gives temperatures of its own. The regions themselves are written by hand.
- **Move points**: the units', the name's and the buildings' marks dragged on the map. *Bring back* puts one that is too far off into
  the province, and a port onto the water beside it.
- **Undo and redo** without end (Ctrl and Z, Y), a stroke or a kind mended being one.

**The map follows at once** (`CMapEditor`, `CMapTouched`): the province's sheet under the brush, the pixel view, and **the ground
itself** - the pictures the land is drawn by are made anew for the tiles touched (`CGroundPictures`, `CMapSurface.SetGround`), no cache
being built, which holds since the land's meshes hang on where water meets land alone. Checked against the same map read again:
alike to the pixel but for the water, which moves. The trees, which some entries plant, follow at *Reload*. The findings
follow at the end of a stroke, those of the provinces beside it too.

## 3. Saving

- **Only when *Save* is pressed, and only what changed** (Ctrl and S). A picture keeps every byte but the painted pixels'; a text
  file every byte but the values changed, its comments, tabs and line ends with them (`CScriptSpans`, `CPositionsText`,
  `CTerrainText`). A point `positions.txt` does not give is put in at the head of its province's block.
- **Never into the base game** (`CMapEditor.Refusal`). A map file the mod does not have is written into the mod.
- **Whole or not at all**: each file is written beside its place and moved into it. As it was before the first save of a sitting it is
  kept in the player's folder, `map/openhoi/backups/<date and time>`.
- **Refused where a file is no longer what was read** - a paint program's work, or git's - and nothing is written then.
- **A saved climate - or river (`maprivers.md`) - writes a comment at the end of `terrain.txt`**, its figure changing with the picture. The original makes its map cache
  again only where one of seven files changed, and `climate.bmp` is none of them while `terrain.txt` is (`mechanics/map.md`, section 6): a
  climate painted alone does nothing there, silently.
- Before a reload or the end loses something not saved, it is asked about.

## 4. The colours

The *Colours* tab lists the 256 numbers (asked for by the user): the picture it is drawn with, as bright as the map shows it; the
colour a paint program shows it in; its terrain and what that does to the temperature; its entry; and how many pixels are painted with
it. By terrain, by number or by pixels, and those painted nowhere alone. A number can be shown alone on the map, taken for the
brush, and - while editing - **given another terrain or another look**, which changes its entry's `type` and `priority` and leaves a
comment of what it was. Water stays water and land land.

**Three of BlackICE's are painted nowhere**: 36, 232 and 237. The user's word: they are to stand for `hills_desert`,
`mountain_jungle` and `hills_jungle`, the three most needed. The editor offers each where *Mend* wants it and writes it when saved.
**That a number may take another's picture** was read from how the original builds its cache (`mechanics/mapcache.md`, section
10), and **seen in the original**, by the user: a province mended with 232 "looks exactly like Openhoi3".

## 5. Mend

The provinces of the check *Painted too cold or too warm*, **one kind at a time** (the user's word): a kind is the terrain their
history files name. What would be painted is shown on the map, whichever way it is looked at, a list says how many pixels each takes and how far off it is before
and after, a province can be left out, and nothing is painted until the button is pressed (`CMender`).

- **What it paints with**: the history file's terrain where a number stands for it. Else one as good for the weather - within 5
  degrees of it, and as dry or as wet - of its kind before others, by the parts of their names, then what is painted there or near.
- **The fewest pixels**: only in the square the terrain is counted in (`mechanics/map.md`, section 9), only of the paint that is wrong, until the new
  has the most. They grow from what there is of it already.
- **Told by the history file and not by the neighbours**, whose own paint may be wrong: told by them, provinces went back and
  forth for ever, 21 of them when stopped. So a province once mended stays so.

**Run over BlackICE's map on a copy** (`87ecd368c`): from 241 to nought, with the three colours 18,278 pixels and without them 15,440.
**327 provinces in all**: with one right, another beside it can stand out that was as wrong as the rest. Read again from the saved files,
none is left.

## 6. Where the code is

| | where |
| --- | --- |
| the changes, the saving, Mend, the colours | `lib/OpenHOI3.Content/MapEdit` - no engine, tested (`MapEditorTests`) |
| the facts and checks they change | `lib/OpenHOI3.Content/MapCheck`: `CMapFacts` holds what is edited apart from the loaded map |
| the tools, the tabs, the marks | `src/MapInspector`: `CMapInspectorEdit`, `...EditWindow`, `...Mend`, `...Colours` |
| a tile's ground | `src/Map/CMapSurfaceGround.cs` |

**A developer's steps** are the inspector's with `edit`, `tool:`, `number:`, `brush:`, `tab:`, `kind:` and `save` (`CMapInspectorSteps`).

**Tried in the client on 2026-12-16** on a copy of BlackICE's map, with the mouse's own events on every control, the window's read from
them by a probe taken out again: 2046 painted right by hand, the saved file differing in the 37 painted pixels and nothing else.
**Not tried**: the system's own dialog behind *Choose...*; and nothing of it on BlackICE's own checkout, which is its maker's to do.

## 7. Left out

Province shapes and the coast, which are stage 3 (`mapshapes.md`); rivers and the ways of `adjacencies.csv`, which are `maprivers.md`; a province's `city`; a name's size and slant.

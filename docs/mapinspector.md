# The map inspector

**Ours, built.** Asked for after a swamp in the Pripyat marshes turned out 20 degrees colder than its
neighbours and finding out why took a script over five files. For **all mapmakers** (the user's word), so it has a button in
the launcher and speaks in plain sentences. It is the first of three stages of a map editor:

| stage | what | state |
| --- | --- | --- |
| **1** | **the inspector**: what a province is, which file says so, and what looks wrong. Reads only | built, this document |
| 2 | painting terrain and climate, moving positions | built the same day, `mapeditor.md` |
| 3 | province shapes: borders, the coast, splits, merges | built the same day, `mapshapes.md` |
| 4 | rivers, and the ways between provinces: crossings, straits, canals | built the same day, `maprivers.md` |

## 1. In a line

Started from the launcher for a chosen mod, with no campaign: the mod's map as the game draws it, a click on a province
telling everything the map files say of it and where, the map coloured by any of those figures, and a list of suspicious
places to walk through. **It writes nothing** until its *Edit* tab is used (`mapeditor.md`), and never into the install. No game
loads any of it.

## 2. How it is started

- **The launcher's *Map editor***, beside *Play*, on the mods ticked (`launcher.md`, section 5). Greyed, with the reason in
  its tooltip, where the engine the choice is played on has none.
- **The engine's switch `--mapinspector`**, after the `--`; `--mapinspector=2046` begins on that province.
- **From the command line, without a window**: `OpenHOI3.SaveCheck mapcheck` (`savecheck.md`) prints the list of section 5.

It comes up in about seven seconds on BlackICE, in silence: no menu, no music, no clock. `CMapInspectorContent` reads the map
with its cache and the check's report, and the world at the start date, for its owners and its seasons; no Lua is run.
Closing its window ends the program.

**Reload the map files** reads the map and the history files again, for work beside a paint program, and keeps where the map
was looked at, the province, the view and the list. It takes some six seconds on BlackICE. The cache the land is drawn from
is built again only where its stamp says the files changed (`mechanics/mapcache.md`), and the ground is drawn from the new one - until the map editor was built, later that day, it was not: the tiles' pictures
were kept by their files' names, which a new cache has too. The localisation and the interface are
kept as they were first read.

## 3. The province's sheet

A click on the map shows a province (`CProvinceSheet`); a box finds one by its number or a part of its name - the game's, its
history file's or its row's in `definition.csv` - and Enter takes the first. Each line says the value and, under it, **the file
and the line it comes from**: a click copies that place - the whole path and the line after a colon, which an editor opens, or
a picture's pixel - and a Ctrl and a click opens the file. What is amiss is orange.

| part | what it tells |
| --- | --- |
| To look at | what section 5 finds of it |
| Province | its row in `definition.csv`, its history file, owner, controller, land or sea, pixels and pieces |
| Terrain | in the game, by its history file, and by its paint: each terrain's pixels with the palette number most of them are |
| Temperature | the base, from its climate and from its paint; its land neighbours' middle; what its history file's terrain would give |
| Temperature by season | what the weather is drawn to in each season, by day and by night, from the rules the game uses |
| the two, with climates of the mod's own | its climate by name, the number painted, its weather region and whether that gives the temperatures; the middle of its year before blending; then mid-January, April, July and October, blended as the game blends them, without the years' own warmth |
| Places | the points of its units, its name, its port and every building; one the file does not give says what is taken instead |
| Neighbours | each with its way - a strait, a canal and through what, a river between - and where that is said or met; a click goes there |
| Belongs to | its continent and every region that lists it |

The sheet that would have answered the question that began this:

    2046 Malkowicze
    Terrain      In the game             swamp
                 By its history file     swamp            history/provinces/bice_Poland/2046 - Malkowicze.txt, line 6
                 By its paint            arctic_forest
                                         arctic_forest: 42 pixels, mostly colour 234 (arcticforest1)   map/terrain.txt, line 2171
                                         marsh: 40 pixels, mostly colour 226 (marshlight3)             map/terrain.txt, line 2111
    Temperature  Base                    -18.4
                   from the climate      1.7, colour 111 where its units stand                map/climate.bmp, pixel 3155, 1737
                   from its paint        -20.0, arctic_forest                                          map/terrain.txt, line 204
                 Its neighbours          1.7
                 Were it painted swamp   1.7

**A picture's pixel is counted as a paint program counts it**, from the top left. The map's pictures are stored with the south
at the top, so a pixel's row there is how far north it lies.

**The line at the foot of the screen** tells what is under the mouse: the province, the pixel, the palette numbers of
`terrain.bmp` and `climate.bmp` there, and what each gives.

**On the map** the province chosen has its points marked, each with its name - the units', its name's, the port's, the other
buildings' - a building too far off in red with a line to it, its stray pixels ringed, and the square its painted terrain is
counted in, twenty pixels a side about its name's point (`CMapInspectorLayer`). A tick puts them away.

## 4. The views

*Colour the map by* (`CInspectorViews`, `EInspectorView`), each with a sentence on what it shows and a legend, laid over the
terrain:

- **by province**: what the check found, where the paint and the history file differ, the terrain by each, the base
  temperature, how far it is off the neighbours, the climate, the continents, one region - and an enhanced mod's weather regions;
- **the rivers**, by pixel, with the borders coloured by what they are to who crosses them (`maprivers.md`, section 2);
- **by pixel**: `terrain.bmp` in the colours `terrain.txt` gives its palette numbers or in those of its own palette, and `climate.bmp`
  by the temperature it gives. A province's one colour hides what tips it over: 2046 is 42 pixels against 40.

The map's own drawing does the rest: province names and borders, the zoom, the mouse.

## 5. The checks

`CMapChecks`, over the facts `CMapFacts` reads: each finding a kind, the province, a sentence and the place to mend it.

| check | what it finds | BlackICE's own | in the base game |
| --- | --- | --- | --- |
| `painted_temperature` | the paint puts a province 10 degrees or more off its neighbours, where its history file's terrain would leave it within 5 | 241 | 0 |
| `building_far_away` | a building's point more than 10 pixels from its province's box | 77 | 1 |
| `units_outside` | the units' point in another province | 16 | 43 |
| `name_outside` | a name written so far off that none of its province is in the square its terrain is counted in | 3 | 0 |
| `stray_pixels` | a piece of under 4 pixels apart from the rest | 67 | 271 |
| `no_region`, `no_continent` | land no region, or no continent, lists | 2, 0 | 3, 0 |
| `no_history`, `several_histories` | land with no history file the game reads, or more than one | 1, 0 | 0, 52 |
| `unknown_terrain` | a history file's terrain that `terrain.txt` does not have | 0 | 0 |
| `sea_painted_as_land`, `no_pixels` | sea with land's paint where its units stand; a row with no pixel of its colour | 0, 0 | 2, 0 |
| `coast_differs` | land painted as water in `terrain.bmp`, or sea as land | 9 | 14 |
| `port_on_land` | a port whose point is no water, and so opens onto no sea | 1 | 34 |
| `river_paint`, `units_on_river`, `river_one_way`, `river_elsewhere`, `river_uncounted` | the rivers and their crossings (`maprivers.md`, section 2) | 2, 1, 17, 8, 0 | 2, 16, 452, 283, 5 |
| `map_files` | what the map's loader complains of | 5 | 16 |

**`painted_temperature` finds nothing where the mod's climates name the province**: its base is then the middle of its climate's year, in
which its paint has no part (`mechanics/weather.md`, section 1a), and *Mend* has nothing to do there.

BlackICE's checkout `87ecd368c`, 2026-12-16: 422 of its own and 354 the base game has too, which is why those are put aside. (412 and
314 before the two checks of the coast; 450 and 1,093 with the rivers'.)

- **The base game is the measure.** A finding its own map has too, for the same province, is the base game's: the window
  shows those only with a tick. Run on the base game alone, everything is its own.
- **Silenced by the mod**: `map/openhoi/mapcheck.txt`, for what is meant so - a line a check and a province,
  `painted_temperature = 2046`. The original never opens that folder. A right click on a finding copies
  the line to add; nothing writes it. A line that silences nothing is told by `mapcheck`, and a name that is no check by both.
- **Not listed**, since a survey showed too many to walk through: the 4,562 provinces of BlackICE whose painted terrain is not
  their history file's, and the 249 that are 15 degrees off their neighbours for whatever reason - mostly mountains. They are
  views.

**The marshes are no single case.** The weather asks the terrain painted on `terrain.bmp`, the rest of the game the one in the
history file (`mechanics/weather.md`, section 1; `mechanics/map.md`, section 9). The base game's files give 223 provinces a
terrain in their history; BlackICE's give every one, and the two have drifted apart. What is left is the 241.

**It found a province nobody owns**: 7864, whose file `7864 - Paysandú.txt` has an accent in its name, so that the original,
and this engine, leave it out.

## 6. Where the code is

| | where |
| --- | --- |
| the facts, the checks, the sheet, a value's file and line | `lib/OpenHOI3.Content/MapCheck` - no engine, tested (`MapCheckTests`) |
| the views' colours and legends | `lib/OpenHOI3.Interface/MapInspect` (`InspectorViewsTests`) |
| the scene, the window, the marks, the reading | `src/MapInspector` |
| a colour for each pixel | `CMapSurfaceTint.SetPixelTint` (`mechanics/mapdraw.md`, section 8) |
| the command line | `tools/OpenHOI3.SaveCheck/CMapCheckCommand` |

The window is drawn with Dear ImGui, as the AI debugger's and the Wiki's, in English.

**A developer's steps**: `--inspectortry=province:2046;view:TerrainPixels;shot:a.png;quit` (`CMapInspectorSteps` lists them), with
`click:` and one step of `--click=`'s for the mouse's own events. Those reach the map; they reach this window only with the
library's mouse read from them in place of the system's, a probe put in and taken out again for the check.

**Seen in the client**, on BlackICE's checkout: 2046's sheet, each of the twelve views, the points, the list, a
reload, and with the mouse's own events the click on a province, the wheel over the map and over the window, the search
by Enter and by a click on what it found, a neighbour, the ticks, the region's list, the copying, the list's menu, the view's
list and the title bar's buttons. (The click on a search result ended the program in the first build, found by the user.)

## 7. Left out of this stage

The pressure zones; a running game's units, resources and buildings; localisation and event references to
provinces, which are the script validator's; the original's own map cache; the tool in other languages.

## 8. Not decided

1. **Whether the check runs on BlackICE's pull requests by itself.** It would need the base game's map files where it runs, which
   may not be published there. By hand at first.
2. ~~The 241 provinces.~~ **To be repainted**, the user's word, with stage 2's *Mend* (`mapeditor.md`, section 5) - not by a
   choice of the enhanced mode.

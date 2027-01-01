# Drawing the map through the install's own effect files

The map's surface - its land, beaches, sea, borders - drawn as the original draws it: the install's own meshes, through
the install's own `gfx/FX` effect files translated to Godot shaders (`shaders.md`), each fed what the executable feeds it,
so that a mod's terrain or water shader - BlackICE changes both - is the one seen. By the user's decision,
moddable shaders are to be supported, and that before the far view. Read in
`reversing/findings/FINDINGS-mapdraw.md` (A the land and camera, B the sea, borders and generated textures, C the scene)
and `FINDINGS-farmap.md` (A the far view's thresholds). **[exe]** a rule the executable holds; **[mod: file]** what a file
may change; *Ours* where this departs.

## 1. What is drawn, in order

The original's scene, `FINDINGS-mapdraw.md` C.1: the land; the beaches; the rivers; the land borders under `border_cutoff`;
the sea; the surf where `waves`; the water borders; the trees under height 100; the country names in the far view; the
province names under 100. **Built so far: the land, the beaches, the rivers, the land borders, the sea, the surf, the sea zones' borders, the trees, the highlight, the country names and the province names, and over them the air map's rings and the hierarchy's lines** (section 6). The overlays this project draws
in 2D - counters, buildings, arrows, the hierarchy, the selection, the weather and the air map's layers - stay as they are,
over the map.

## 2. The meshes (`Content/Map/CQuadCache`)

The original does not make the map's meshes as it starts: it reads them from a cache the install ships,
`map/cache/quad_index.bin` and `map/cache/all_quads.bin` [mod: the map's cache], and so does this. Tiles of 50 map pixels a
side [exe], columns = the map's width / 50 + 1; each record the land's vertices (a tile-local pixel corner and a province
id), its triangles in one group for each province, the land borders' vertices and triangles, the beaches' vertices (floats
and a colour carrying the province id) and triangles, and the surf's records (`CQuadTile`). A record that does not read to
its stated size is reported and left out. `OpenHOI3.SaveCheck quads` reads it whole: on 2026-11-06 TFH's 1,774 tiles, 565,507
land vertices, 443,825 land triangles over 10,621 provinces, 572,496 beach triangles in 941 tiles, tile-local coordinates
−106 to 108, no triangle mixing provinces - the fact base's figures, every one. **A map changed without its cache** - a mod
shipping a new provinces.bmp and no cache - the original makes the cache again (`CProvinceManager_BuildQuads`), and so
does this, read whole and built into the player's folder (`mapcache.md`; section 2.1).

### 2.1 Where the cache is found, and when it is the map's (`Content/Map/CMapCache`)

Read in `reversing/findings/FINDINGS-mapbuild.md`. **Where.** The original resolves a file of `map/cache` in the player's
folder under the Documents folder first - `Paradox Interactive\Hearts of Iron III`, or for a mod the folder its `.mod` file
names as `user_dir` - and then through the content's layers [exe]. It writes every cache it builds there, so a mod's whole
cache is in its own user folder and never in the install: on this machine BlackICE's sit under `Documents\...\Hearts of Iron
III\BlackICE GitHub\map\cache` and the like, while TFH's ships in `tfh/map/cache` and its user folder holds only `map.bin`
and `time`. Each file is looked for so here, one at a time, the user folder's copy first.

**When.** `map/cache/time` holds four bytes, the stamp of the map files the cache was built from: the Fletcher-32 of
`map/default.map` and of the six files it names as `positions`, `terrain_definition`, `provinces`, `terrain`, `definitions`
and `adjacencies`, each through the layers, summed in 32 bits [exe]. The checksum's two sums start at nought and each is
brought back by subtracting 65535 once whenever it passes 65535 - not a remainder, so a sum that lands on 65535 stays there.
A file not there counts nought. `climate.bmp`, `rivers.bmp`, `continent.txt`, `region.txt`, `coastlines.txt` and
`trees.txt` are not in it [exe], so a mod that changes only those keeps its cache - and the original's `climate.bin` goes
stale unseen. **A cache whose `time` is missing or holds another stamp is stale**: the original builds a new one; here
nothing of it is read - no meshes, no border corners. **The game asks the player's folder alone and builds the cache there where it is not the map's** (`mapcache.md`, section 11; `docs/compatibility.md`, entry 22), the map drawn
flat only where it has no terrain to build from; the savegame tool's `quads` still looks in both, as the original does. *Measured* on
2026-11-06: TFH's map files make `93E125C4`, as `tfh/map/cache/time` and the user folder's `time` hold, and BlackICE
GitHub's make `383756A4`, as its user folder's does. Working the stamp out takes about 140 ms, as the session's map is set
up.

**A mod's `user_dir` is asked since mods are layered** (`mods.md`, section 2): with a mod the folder is the
mod's player folder, `...\Hearts of Iron III\<user_dir>\map\cache`, where the original writes it then
(`CDirectorySettings.UserFolder`; `mapcache.md`, section 11).

## 3. Space and the camera

The original's world: x the map's pixel column, z its row counted from the south, y up; a pixel's middle on whole
coordinates; the land at y 0.35, the sea at −0.32 [mod: the effect files]. This project's 2D map has north at the top, a
pixel spanning [x, x+1] and display rows counting down, so **a 2D point (X, Y) is the world's (X − 0.5, H − 0.5 − Y)**, H the
map's height in pixels.

**The points of `positions.txt` are world points.** Every picture the original hangs on a province - a building's, the
capital marker, the large air and naval base pictures, a ring of range, a resource icon - is hung on the province's anchor,
which stands at the label point, after a translation by its point less the label point [exe]
(`reversing/findings/FINDINGS-citypoint.md`, section 3; `FINDINGS-seaair.md`, section 6; `FINDINGS-airmap.md`, section 8):
so it stands at the file's x and y exactly, a pixel's middle on whole figures, and a building the file does not place at
the label point (`mapunits.md`, section 9). The 2D map draws every one of them half a pixel east and south of its figures,
by the rule above (`Interface/Map/CWorldPoint`); the 3D surface takes them as they are - a ring's `WorldMatrix`. *Corrected
since*: at first a building the file placed was drawn at its figures as they are, half a pixel west and south of the
original's, while one it did not place, the capital marker and the counters carried the half pixel.

The camera is the original's: field of view 0.785, near 8 [exe], left-handed (`D3DXMatrixLookAtLH`,
`D3DXMatrixPerspectiveFovLH`), hanging at (0, h, 0) over the origin with the map moved to it - each tile's `WorldMatrix` its
middle less the camera's (x, z), `AbsoluteWorldMatrix` its middle [exe]. Its height is what makes the 2D view's zoom: from
height h it sees 2 h tan(0.785 / 2) = 0.828 h map units from the top of the screen to the bottom, so **h = (the screen's
height / the zoom) / 0.828**, and the 3D surface lies under the 2D layers pixel for pixel. *Ours*:

- **The view looks straight down with north up** - `LookAtLH((0, h, 0), (0, 0, 0), (0, 0, 1))`. The original's own aim -
  (0, −8, 0) straight below with counters only, as this project always is (`CLAUDE.md`, the settled decisions) - and the
  scene camera the effects are handed were not found to meet (`FINDINGS-mapdraw.md`, A.6); this is the view that agrees
  with the original's on screen.
- **The far plane is 1200 or the camera's height and a hundred**, whichever is greater: the 2D view zooms out to the whole
  map, past the original's highest 1000.
- **The camera's place is in the view, not in each tile's world matrix**: the view looks down from (x, h, z) and a tile's
  `WorldMatrix` is its own middle, moved a map's width where the copy east or west is the nearer. `WorldMatrix × ViewMatrix`
  is the original's product to the float, but the view and the projection are then one matrix for every tile - Godot's
  global uniforms, `shaders.md` section 3.11 - and a tile's own matrix changes only where it crosses the seam. Moving the
  camera set some 8,000 parameters and took 9 ms; it sets two and takes a tenth of one (`CMapSurfaceCamera.ViewAt`,
  `WorldAt`). The sea keeps the original's camera-relative form, its one material taking it as water.fx asks.
- **A tile is moved to its copy of the map only when it is drawn** (*ours*, `CMapSurface.PlaceTiles`): the camera
  crossing the seam wants nearly every tile at the other copy, and giving all 1,787 tiles' materials of every way a new
  matrix in that one frame took some 130 ms - a stall each time the view passed over the Pacific (measured).
  The shift each way's materials were last given is kept on the tile; only the way shown, where the culling shows the
  tile, and the land borders where shown and in view are given theirs, the rest in the frame they come into view. An
  off-screen view (section 7) copies the game's materials, so it places every tile first. The custom map modes' tint
  (`custommapmodes.md`, section 9) moves its instances the same way, and only while it is shown: it moved all of its
  1,800 at the seam, shown or not, which held the first crossing of a session some 200 ms more.
- **The camera runs on across the seam, a lap east or west** (*ours*, `CMapSurfaceCamera.Lap`). The 2D view folds its
  camera back onto the map as it crosses the seam; were the surface's folded with it, every tile would change its copy in
  that frame, and the frame held some 40 ms against a few for a move as long anywhere else. So the surface counts the
  folds and its camera's x goes on a map's width further each time, and a tile changes copy only as it passes half the
  world away, as anywhere else. The sea and its tint, which place their own quad from the camera, take its x folded back.
  The rivers, the surf, the trees and the sea zones' borders draw each copy through one of three materials by the
  copy's number counted round three, so a lap on gives the one copy left behind to the slot it frees and no mesh changes
  material; the lines of a hierarchy, the plans and the front are moved by the lap, as they stand on the map itself.
  **Each lap makes the world's coordinates larger and their last bits coarser** - a lap east already moves a few edges'
  pixels by a shade beside the same view in the map's own lap - so a camera further out than a lap either way is set
  back on the map once it has stood still half a second, its frame of giving every tile its copy again (some 45 to 65
  ms) showing nothing moving (`CMapSurfaceCamera.LapAtRest`). While it moves it is set back only where the lap would
  draw coarser than a tenth of a screen pixel at its zoom - some 300 laps with the whole map on screen, 36 at the height
  a game starts at, 3 at the lowest (`TooCoarse`). Set back at two laps whatever it did, a scroll held at the highest
  hitched every third crossing of the seam.
- Matrices are handed as the effects take them - D3DX row-major, `mul(row vector, M)` - each HLSL row a Godot column
  (`shaders.md`, section 3.3); and Direct3D's clip depth, nought near, is turned to Godot's, one near (section 5).

## 4. What each effect is fed

As `FINDINGS-mapdraw.md` A.2 and B.1 have it, by parameter name:

- **The land and beaches, terrain_2_0.fx**: WorldMatrix and AbsoluteWorldMatrix for each tile, ViewMatrix,
  ProjectionMatrix; ColorMapWidth/Height colormap.dds's size; ColorMapTextureWidth/Height *Ours* the same - the original
  pads the picture to 2048 by 1024 and passes the powers of two, which comes to the same texel; MapWidth/Height the map's;
  BorderWidth/Height 50; TerrainIndexOffset the tile's land rectangle's corner less 2 and TerrainIndexSize its size and 4,
  the tile's `quad_textures/quad_texture_<tile>.dds` its tex1. tex0 base.dds; tex2 and tex3 the two province colour
  lookups (5.1); tex4 colormap.dds in the Terrain and Weather modes, colormap_political.dds in any other; tex5
  noise_test2.dds near, map_overlay_tile.dds far; tex6 texturesheet.tga near, texturesheet2.tga far; tex7 stripes.dds. The
  technique: **map style 0 (Terrain, Weather) Graphical at every height; otherwise General near and General_Low far, far
  being a height above 500** [mod: default.map `terrain_sheet_heights`]; the beaches' Beach* the same.
- **The sea, water.fx**: three quads of the map's size, the map and its copies east and west (x, z, u, v), CameraPosition
  the camera's (x, 0, z, 0), ViewProjectionMatrix, MinMaxUV *Ours* (0.5/w, 0.5/h, (w−0.5)/w, (h−0.5)/h) for the texture at
  its own size; Time a sawtooth from −100 to 0 over 100 seconds; ColorTex colormap_water.dds, OverlayTex map_overlay_tile.dds,
  NormalTex sea_normal.dds, FOWTex the fog (5.2), color0/color1 the sea's colour rasters (5.2) and stripes.dds in the
  coloured techniques. The technique: `simpleWater` WaterSimple at every height, else WaterFar far and WaterNear near, each
  `…Color` in map styles 16, 18 and 19 (the Air and Naval modes).
- **The land borders, TerrainShader_Border** (`FINDINGS-mapdraw.md`, B.3): each tile's border mesh from the cache - one-
  pixel quads whose x and z carry a corner flag of ±1000 the effect takes off, their u and v a texel of the lookup, their
  colour's blue and alpha the pattern's columns - its WorldMatrix, the shared view and projection, tex2 `borders.tga`
  under the first of `border_heights` (150), `borders2.tga` to the second (500), `borders3.tga` above [mod: default.map,
  map/terrain], and drawn only under `border_cutoff`, 500, so never in the far view [mod: default.map]; tex4 **the border
  lookup**, 512 by 512, fourteen texels a province from 14 × id: one for each of its edges in the map's order, blue full
  and alpha a quarter where the neighbour's controller is another than the province's - one band down the picture, from a
  province's line to a country's [exe]. `OpenHOI3.SaveCheck quads` checks the cache against the map: on 2026-11-06 the
  lookup texel's province lies within a pixel of its quad on 2,790,070 of 2,790,564 vertices with one, and the slot's
  neighbour, by the map's order of edges, within three pixels on all but 456 - the order is ours and the cache's. **The
  texels after the edges are the province's junction pixels** (`FINDINGS-mapdraw.md`, B.7) - where three or four provinces
  meet, 151,408 vertices of 2,941,972 - each from **the corner cache** (`Content/Map/CBorderCache`): the pixels
  `border_adj.bin` lists for each province and their four neighbours, with the four bytes `border_bitmap.bin` holds at each
  and `map.bin`'s raster byte [mod: map/cache]; texel A the province pattern's column × 8, R the country pattern's, G the
  diagonal's, B nought [exe]. The country byte, nought in the file, is made from the controllers by three passes over the
  junction pixels, by rows from the south (`Interface/Map/CBorderCorners`): a bit for each neighbour held by another where
  the map cache flags no cut that way, the diagonal cuts, and the bits spread to the neighbours - their state carried from
  one change of hands to the next, as the original's is, so the passes run only when a province has changed hands [exe].
  **No cap at fourteen** [exe]: a province with more edges and junctions runs into the next one's texels and the next
  overwrites them - 162 of TFH's. Without the three files the junctions are not drawn and it is reported. *Ours*: the
  lookup made again at most four times a second of the wall clock, a change of hands marking it - the passes and the
  lookup take about 9 and 10 ms in the optimised build, and at the top speed of a war hands change most hours; the corner
  cache read as a map view is made, about 0.1 to 0.2 s.
- **The sea zones' borders, borders_2_0.fx's WaterBorderShader** (`FINDINGS-mapdraw.md`, B.8): a one-pixel quad on every
  water pixel - terrain.bmp's category water [mod: map/terrain.bmp, terrain.txt] - from x 2 to the width less one and y 2
  to the height less one whose `border_bitmap.bin` byte 0 or byte 3 is not nought, its corners (x − 1, y − 1), (x − 1, y),
  (x, y), (x, y − 1) with uv (0,1), (0,0), (1,0), (1,1) and the two bytes, which pick a 64-texel column each of
  `water_borders.dds` and `water_diag_borders.dds` [mod: map/terrain] - a code of 16 or more drawing nothing; gathered by
  tile of 50 pixels, x outer and y inner, as the corner cache is read (`CBorderCache.WaterBorders`), built once and never
  again [exe]. tex1 and tex3 those two pictures; the depth test off, depth written, blended by source alpha; drawn after
  the sea and at every height - what hides them in the far view is their art, at most a fifth of black over a fifth of a
  pixel (*inferred* there; a screenshot of the original's far view shows none). On TFH 668,662 quads in
  3,638 tiles: the borders between sea zones, and never the coast, which is the surf's. *Ours*: a vertex holds the map's
  own coordinates where the original's holds the tile's, the product with the world-view-projection the same, so three
  materials - a tile drawn a map's width west, where it is, a width east - serve every tile and a move of the camera sets
  three matrices. *Ours* too: sixteen tiles, four by four, are one mesh (`CWaterBorderGroups`; `docs/performance.md`,
  section 63).
- **The highlight** (B.9): a selected land province's texels in both lookups lifted - in style 0 the green 25 and nought
  for any other province, in any other style red, green and blue +25 (255 from 230 up) and alpha full - so the land shader
  shows it +0.098 in the terrain modes and about +0.044 in the others, and the sea never [exe]. Which provinces is the
  selection; the lookups are written again whenever it changes (`CMapSurface.SetSelection`); nothing marks the province
  under the mouse.
- **The rivers, river.fx's RiverShader** (`FINDINGS-mapdraw.md`, C.6; `Interface/Map/CRiverTracer`, `CRiverMeshes`): made
  once as the map is built and never again [exe], from `map/rivers.bmp` [mod], 8 bits a pixel - index 0 a source, 1 a
  junction, 2 to 11 a river of width index − 2, 12 to 22 the same with a mouth of frame index − 12, anything else nothing.
  **The trace**: each source in turn, by rows from the south and then from the west; from it the walk tries east, west,
  north and south in that order, never straight back, and steps onto the first river pixel - dropping the last node where a
  step north or south follows one east or west, unless the new pixel stops the river - and stops on a pixel the terrain
  paints as water [mod: terrain.txt `is_water`], keeping it. With no step left it takes each junction about it not yet
  visited, east, west, north, south, with the pixel beyond it, at the last node's width - one found west moving x and one
  found north moving y for the tests after it [exe] - and stops. One list of visited pixels serves every source, and
  nothing but a junction is tested against it. Then a river with a mouth drops its last two nodes, a river that did not end
  at a junction gains one more node a pixel on in its last direction, and a river of one node is none. **The strip**: a
  cardinal spline of tension 0.7 through the nodes' middles, a point before the first (2·P0 − P1, width 1) and one past the
  last carried on from the segment before; three steps a segment, at t = 0, ½, 1, each a pair of vertices across the
  spline's direction to the next step, the half-width (0.1·W + 0.15 + 0.1·r)/2 with r a draw of a generator of the
  original's kind seeded 42, one draw a step in the rivers' order [exe]; the height 0.40, 0.02 more where the side's or the
  middle's pixel one back and one south is not a sea province [exe]; `river_body.tga`'s u 1 on the north-or-left side and
  0 on the other, its v k/8 on the first segment - the picture's tapered tip - and k/8 + ¼ after, each later segment opening
  with the last pair again at ¼; `river_movement.tga`'s v the vertex's count over 3. Six vertices a segment, drawn as a
  strip. A mouth is a quad on the last pair's middle, twice their spacing across and three pixels on, a frame of
  `river_exit.dds` across it - TFH's map has none, so it is built from the reading alone. On TFH's map 722 sources and 282
  junctions make 721 rivers, 61,532 nodes and 364,866 vertices - the fact base's figures - in about 0.1 s.
  **The draw**: at every height and in every mode, after the beaches and before the land borders, blended by source alpha,
  tested at 8, the depth tested and not written [exe]; tex0 `river_body.tga`, tex1 `river_movement.tga`, tex3
  `colormap_water.dds` with its size twice and the map's, AbsoluteWorldMatrix the identity, vTime the clock - river.fx scrolls the
  flow by 0.3 a unit and darkens it to the water's colour; its tex2, the fog, it never reads. **The sources are `map.bin`'s
  list** (`Content/Map/CMapBin`), as the original takes them: a 20-byte head, a count and that many (x, y) pairs, then the
  raster the junctions read. The original tests `map.bin` by date - it is the map's while none of positions,
  provinces.bmp, terrain.bmp, definition.csv, adjacencies, terrain.txt, continent, region and coastlines is missing or newer
  [exe] - and not `rivers.bmp`, so it traces an edited river bitmap from the old sources. **Here `rivers.bmp` is tested
  too** (decided; `docs/compatibility.md`, entry 20), and where the file is missing, stale or
  does not read the sources are those its builder would write - every index-0 pixel by rows from the south and then from the
  west [exe] - and the log says why. On this machine the player's folder's `map.bin` is the original's rebuild of TFH's,
  newer than every file, and its 722 sources are the bitmap's in order; the one TFH ships is older than all ten, some by
  hundredths of a second as the install was written, so a player who never ran the original gets the builder's list -
  the same 722. *Ours*: they are made anew where the map editor draws one (`maprivers.md`); a tile's rivers - by their source's tile - in one
  mesh, under 65,536 vertices, with three materials for the copies of the map as the sea zones' borders have; a loop of
  river pixels, which the original would walk for
  ever, cut and reported; vTime in seconds - its unit not read, and the flow's and the foam's speed were found
  right in play.
- **The surf, beach.fx's BeachShader near and BeachShaderColor far** (C.7; `Content/Map/CWavePixel`,
  `Interface/Map/CSurfQuads`): only where settings.txt's `waves` is on, and made once [exe]. The cache's seventh piece of a
  tile is its wave pixels, 28 bytes each - a coastal pixel the terrain paints as water, x and y, its type of 52 by where
  the land lies about it, and four offsets each type fixes; a province's records go to its own tile. One quad a record:
  its four corners and its texture coordinates by the type, from the original's table, and every fourth record of a tile,
  counted from its first, taking coordinates a tenth larger - but for one set whose u is 60 where a tenth more is 55, and
  0.825 cut to 82 [exe]; each vertex x and z twice the record's place less the tile's middle plus the corner, u and v in
  hundredths, every figure cut towards nought - so sixteen types' quarter corners move a quarter pixel towards the tile's
  middle. The quad's triangles 0-1-2 and 2-3-0, nothing culled. **The draw**: after the sea and before the sea zones'
  borders, at the height 0.31 [exe] between the sea's and the land's, the depth tested and written, so the land hides
  what runs under it; near, under the first of terrain_sheet_heights, `shore.tga` scrolled by 0.2 of vTime and masked by
  `shore_alpha.tga` twice, added (SRCALPHA / ONE, the pass's own) - the foam; far, black at 0.7 of
  `shore_alpha_outline.tga`'s alpha, blended by source alpha (the sea's left states) - the coast's line [mod: map/terrain,
  gfx/FX/beach.fx]. On TFH's cache 141,831 records and 567,324 vertices, x −173 to 219 and z −193 to 207 half pixels from
  their tile's middle - the fact base's figures. *Ours*: each vertex holds the map's own place, twice the tile's middle
  added, so three materials for each technique serve every tile; each tile's mesh drawn by two instances, a layer for each
  technique.
- **The trees, terrain_2_0.fx's TreeShader** (C.8; `Content/Map/CTreeReader`, `Interface/Map/CTreeField`): planted once as
  the map is made, and only where settings.txt's `renderTrees` is on then [exe] - `--trees` plants them whatever it says.
  `map/trees.txt` [mod] gives the tree types in its order, each a sheet and a `tree_density` - read in thousandths, 1.0
  where not given - which is **the chance a pixel has a tree**; terrain.txt's palette entries [mod] name a type in `tree`
  and give a `tree_density` that is **not a density but the sheet's row**: the row is 4 − d, d the key's whole number or,
  where the entry gives none, 4 less the index's place in its `color` list, and nought or less no trees [exe]. **The
  planting**: tile by tile (50 pixels, rows from the south), each tile's own pixels from its south row and west to east; a
  pixel whose province exists and whose palette index has a type and a d above nought takes a draw of a generator of the
  original's kind seeded 42, and has a tree where the type's density is at least the draw as a share of one - every such
  pixel spending a draw - its tree at the pixel's whole coordinates, 0.02 higher on land than on a sea province [exe]. A
  tile keeps its trees by type, then by province in the order of their first tree, then as walked. A hundred more draws
  turn a hundred template trees: **four flat horizontal cards** at heights 0.5, 0.375, 0.225 and 0.05, each a square of
  diagonal 2.4 turned by the tree's angle, from the top the sheet's columns of highlights, middle, dark base and shadow
  [exe] - nothing faces the camera, a canopy seen from above. A tile's n-th tree is template tree n mod 100 on its pixel,
  its v moved down its row by a quarter a row, and in the weather mode a tree of a province colder than −5 takes the
  sheet's snowed right half [exe]. On TFH's map 1,136,896 pixels draw and **1,002,520 trees** stand - forest, forest2,
  jungle and jungle2, whose density is 1 or more, every pixel of theirs, the fact base's figures; woods, woods2 and
  treemoun their 0.7, 0.7 and 0.5 shares - in 1,718 tiles, at most 2,500 a tile. The generator is the original's, its
  seeding and twist both as the bytes have them, so the chance types' trees should stand where the
  original's do; the fact base's simulation, its twist the textbook one, gave 1,002,313. **The draw**: under height 100 [exe], in
  the terrain and weather modes only, after the sea zones' borders, a pass for each type with its sheet; the shader lifts
  every card by the land's height; blended by source alpha, tested at 8, the depth tested and written. **At most 16 tiles
  show trees at once** [exe]: each tile in view, in the tiles' order, takes a slot with no tile or else one whose tile is
  out of view, and keeps it while in view; a slot's snow is fixed when it is filled, and choosing a mode empties them all.
  *Ours*: the planting runs on a thread of its own as the surface is made, about 0.4 s in the optimised build, no tree
  drawn until it is done; the tiles in view the ground the camera looks straight down on and two pixels more, where the
  original's list of visible tiles was not read; a tree's vertices in the map's own coordinates, three materials a type for
  the copies of the map.
- **The air map's rings, circle.fx's Standard** (`reversing/findings/FINDINGS-airmap.md`, section 8): a ring for each
  group `airmap.md` gives, nine vertices about the air base - the centre, then from north round anticlockwise seen from
  above at the radius - their uv `1 − |x|/r, 1 − |z|/r`, so `map/Sector.dds` [mod] is mirrored into each quarter with its
  corner (1, 1) at the centre; the triangles `3,2,1 3,1,0 0,1,8 0,8,7 4,3,0 4,0,5 5,0,7 5,7,6` [exe]; WorldMatrix the
  translation to the air base's position 1.0 above the ground [exe], View and Projection the shared camera's, vStrength
  (share, dim), SectorTex the picture; no technique chosen, so the file's one [mod]; the pass's depth test and write off,
  blended by source alpha; drawn after the whole map and its pictures, in the air mode alone and at every height.
  *Ours*: each ring's world matrix moved to the copy of the map nearest the camera, where the original makes no second
  ring across the seam.
- **The hierarchy's lines, hierarchy.fx's Hierarchy** (`reversing/findings/FINDINGS-hierarchy.md`, section 7): for the
  selected land unit and every land unit under it whose commander stands elsewhere, four vertices from its province's
  unit point to its commander's - `f ∓ a⊥` and `t ∓ a⊥`, a the line's direction times half its width, (size + 1) × 0.2 by
  the unit's rank [exe] - u 0 and 1 across, v 0 at the unit and `|t − f| / 2w × 0.2` at the commander [exe], range 1 in
  radio reach and 0 out, the colour by where the unit stands under the selected one (`mapunits.md`, section 8); triangles
  `0,1,2 1,3,2`; the end further east moved a map's width west where the ends are more than half the map apart [exe].
  The effect places them 2.0 up and runs the arrowheads by Time; drawn after the rings and the whole map, depth tested
  and written by nothing, **where they are and a map's width east, never west** [exe], under the near view's height and
  with `render_hierarchy` on. *Ours*: the effect's camera position nought and its world-view-projection the shared view
  × projection, the shared view holding the camera's place; Time 12 a second, the original's 0.2 a drawn frame at sixty
  frames.
- **The province names** (`reversing/findings/FINDINGS-farmap.md`, B.7; `Content/Map/CProvinceLabel`,
  `Interface/Map/CProvinceNameLayout`, `src/Map/CProvinceNames`): **under height 100, in every map mode and whatever the
  settings** [exe] - the original's shown byte is 1 for every province and nothing clears it - every province, land and
  sea, has its `PROV<id>` [mod: localisation] written **in its own case** in the font called `tahoma_60` [mod:
  interface/core.gfx], TFH's kart_font, black. positions.txt [mod] gives `text_position` as written, `text_rotation` in
  radians (0 where not given) and `text_scale` (1 where not given); a province with no `text_position` - 8,001 of TFH's -
  has its name **two map pixels south of the centre of its bounding box** [exe the 2.0], whatever its scale - the
  point the original's geometry pass writes before positions.txt is read (`reversing/findings/FINDINGS-provincenamepoint.md`).
  The fact base's reading had it at the map's (0, 0), never seen, from the template's constructor; a
  screenshot of the original named Stolp, Belgard and Falkenburg, none with a `text_position`, where ours
  had nothing, and the reading was corrected to the centre; a later screenshot had Bautzen, Lauban, Sagar and
  four more 1.9 pixels south of ours, and the 2.0 was read. Its terrain is still counted around the plain centre
  (section 4 of `map.md`). **The layout** [exe]: a name over 50 characters cut to
  49; broken only at a glyph with no height - the space - and only where the line, the word and its space taken in, is
  wider than 320 font pixels, the break going before that word, so a word is never split and the last never tested; each
  glyph its advance and its kerning with the next; each line centred on the point, the lines stacked upwards, so **the
  block stands on the point**; turned anticlockwise by the rotation; a font pixel 0.05 × text_scale × 0.5 map pixels.
  **The slots** [exe]: at most 1000 names at once; each tile in view (50 pixels, a province's tile by the middle of its
  bounding box), in the tiles' order, gives its provinces' names - by id - free slots until none is left; a name **fades
  in over 1.5 seconds**, alpha 170 a second, nought not drawn, and only under 100; **a tile leaving the view frees its
  names**, while the camera is under 970, so they fade in again when it comes back, and one that stays in view keeps
  them across a zoom past 100. No depth: a later name over an earlier one. *Ours*: drawn on a 2D layer over the surface
  as the country names are, each letter the typeface standing for the font at its glyph's box; the tiles in view the
  ground the 2D view covers, where the original's list of visible tiles was not read; the names fade by the wall clock
  from the frame, as the original's clock is the renderer's seconds; a name is the province's own, so one renamed by
  `change_province_name` (`effects.md`, section 5) is written so the next time its slot is taken.
- **The device states** around each draw, `FINDINGS-mapdraw.md` C.1 and C.2: the land unblended (ONE / ZERO); the beaches
  SRCALPHA / ZERO, which their Graphical and General passes override; the sea SRCALPHA / INVSRCALPHA; the baseline alpha
  test at 8 / GREATEREQUAL where a pass turns the test on - each handed to the translator as the states the pass is laid over.
  **The land is drawn with the alpha test off** (*inferred*, `FINDINGS-airorders.md`, section 8): the land
  passes set none, the last write before the scene is the unit layers' test off, and the General shaders' alpha is the
  lookup's less 0.7, so under the test every colour of an alpha under 0.7 - the air and naval modes' a half, the air orders
  window's "nothing" - would drop its land whole. At first the lookups were written at full alpha and nothing was dropped.

## 5. The generated textures

**5.1 The province colour lookups**: two 256 by 256 pictures, a texel for each province at (id mod 256, id / 256): the first
each province's colour of the map mode, the second its second colour, which the stripes blend in where it differs; texel 0
nothing [exe]. In style 0 the first holds the province's state instead: red 1.0 where the player knows it at 2 or more, 0.5
under, nought where it is not simulated; blue the share frozen in the Weather mode; green the highlight [exe]. In any other
style both hold the mode's colours as written, **alpha and all** - a selected province's alpha full (section 4, the highlight)
- and the sea's rasters take them word for word (B.2); so the air orders window's "nothing", alpha nought, reaches the
shaders as nought (`fleetsandair.md`, section 4). At first every alpha was written full here.

**5.2 The sea's**: two 1024 by 1024 rasters of the map, each texel the colour of the province under it (sampled nearest), grey
(0x80808080) off any province; and the fog, 1024 by 1024 of one channel, each texel four samples blended bilinearly -
1.0 where the province is simulated and the player knows it at 2 or more, 0.6 simulated and less, nought not simulated, and
a sea pixel 1.0 within 3 pixels of a simulated province [exe].

**What looks wrong and is the original's**: a texel of the two is 5.5 map pixels across and 2.1 up, and the shader reads it blended, so where
two sea zones have two colours - the end of an aircraft's reach under the air orders window, the naval mode - the edge is smeared across and
steps in stripes, not along the zones' border. Kept; a mod's water effect may read the provinces' colours by their numbers instead
(`shaders.md`, section 2, `OpenhoiProvinceColours`), as BlackICE's does with the mod's map look on.

*Ours, 2026-12-10: written again only where they changed* (`CMapSurface.SetColours`, `CProvinceTexels`;
`docs/performance.md`, section 18). A colouring comes with every hour that changes hands in a war, and each wrote the five
textures whole into new arrays - 10.8 MB an hour on the frame's thread, which a background full collection made wait half
a second. Now every buffer is kept: the map view writes the palettes' bytes in place as `Image.SetPixel` would - a
channel times 255, cut, not rounded - and gives them to the images only where a province's colour changed; the lookups
are given to their textures only where a byte changed; each sea raster is written again only at the texels of the
provinces whose word changed, and the fog only at the texels whose four samples read a province whose worth changed - a
texel listed once under each province it reads, made once from the samples, as the map never changes - or whole where
more than a quarter of the provinces changed, and a texture is given its bytes only where something was written. Each
texel is worked out by the same code either way, so the textures come out byte for byte as a whole writing gives them:
checked by writing them whole beside every colouring of a run, and by pictures of fixed views before and after. The
border lookup (section 4) is written into one of two kept buffers and given to its texture only where it differs from
the other, and the corners its passes visit are listed once.

*Ours*: Godot's depth is reversed - one near - and its rendering device's clip y runs down the screen, so the translation
turns Direct3D's clip depth with `z = w − z` and its y over after the vertex shader (`shaders.md`, section 3.5).

## 6. Where it stands

**Built: the land, the beaches and the sea** (`src/Map/CMapSurface`, `CSurfaceTile`), drawn through
terrain_2_0.fx and water.fx as translated, under the 2D layers, which it lies under pixel for pixel; tried with
`--screenshot` at four heights in the political and terrain modes, and it has not been reviewed in play. What was seen:
the far view's General_Low with the overlay laid over the political colours and their stripes; near, General's greyed
terrain sheet under them; in the terrain and weather modes Graphical, the terrain sheet itself - forest, plain, town -
dark where the player knows a province under 2, which for Germany on the first day is its own land and one ring round it
(346 provinces, 83 of them at 3); the beaches rounding the coast off the land's pixel steps. **The first screenshot
showed the surface upside down**, Godot's clip y running the other way to Direct3D's (section 5, *Ours*).

- **The map mode's style**: political, and revolt risk (ours, its style not read), 2; terrain and weather 0; supply 9;
  air 18 - which picks the sea's `…Color` techniques.
- **The colours**: `CMapView.RefreshColours` hands its two palettes to the surface, which makes the lookups, the sea's
  rasters and the fog from them (section 5) - about 15 ms, the texel each samples worked out once for the map.
- **What it costs**: at rest a frame of about 7 ms, the 2D map's own; a move of the camera a tenth of a millisecond; the
  surface's making about 0.9 s - the cache read in 0.2 s, 2,700 meshes and 1,774 terrain-index pictures in 0.7 - in the
  optimised build. **A crossing of 500** cost a frame of 120 to 145 ms at first, every time (reported in testing,
  2026-11-06): our own work was some 17 ms, and the rest the rendering server's - giving 2,700 materials another shader,
  and then, measured with each switched off in turn, showing or hiding a few thousand instances, the land's or the
  borders' alike. *Ours* since: **the land and the beaches are drawn four ways** - Graphical near and far, General,
  General_Low - each a material and an instance for every tile, sharing the tile's mesh and made the first time the way
  is wanted, the same style's other height made with it; the sea one material and instance
  for each technique the same way; and what is drawn chosen by **render layers and the camera's cull mask** - a layer for
  each way, one for the land borders, one for each technique of the sea - so a crossing changes one mask and no
  instance. A crossing now costs 13 to 21 ms, the first zoom inwards about 70, of which 37 is the counters' first near
  draw, as on the flat map.
  **The first choice of a mode drawn another way** - any but terrain and weather, the land's General ways, or air and
  naval, the sea's `…Color` techniques - then stalled most of a second on the materials of the way it wanted (reported
  in testing, 2026-11-07, since a game starts in the terrain mode). *Ours* since: the surface makes the rest one at a
  time, a way or a sea technique every fifteen frames, while the player looks at the map; a switch then costs what any
  colouring does, 80 to 150 ms, the colours some 40 of it and the rest the textures they rewrite. **Nothing is drawn ahead
  of its use**: each way made ahead was drawn under the one shown for two frames to warm it, which flickered the map as a
  game began (reported in testing) and, measured, made a first switch no faster; without the warming of
  the other height a first zoom inwards costs about 50 ms instead of 35.
- **What the camera does not see is not drawn** (`CMapCulling`, *ours*, 2026-11-19). The effects place every vertex
  themselves, so Godot cannot tell what is on screen and drew every tile's land, beaches, borders, water borders, rivers
  and surf each frame - 10,010 draw calls and 7 ms of the rendering server's time at the start's view, wherever the
  camera was. Each of those meshes now has the rectangle of the map its vertices reach - a tile's land is the whole of
  the provinces it was given, not its square of 50 - and is drawn only where that rectangle, moved to the copy of the
  map its tile is drawn at, meets what the camera sees: hanging straight down, it sees a rectangle of the ground, and what
  stands above the ground is drawn further out, never nearer. At the start's view 1,617 draw calls and 2.5 ms. **A mesh is
  hidden by taking its render layers away**: hiding the node took it out of the rendering server's tree of bounds, which
  with every mesh's bounds the whole world made the first zoom outwards run a second at a quarter of its frames. A mesh is
  left drawn for its first three frames. **The meshes are drawn in the order they were made**, the tiles' order, by
  each one's sorting offset: with every mesh's bounds the same, Godot's sort had no depth for the transparent ones and
  drew overlapping rivers, surf and borders in an order that changed with what was drawn - which culling would have
  made change as the camera moved. Set beside the uncull'd picture with the clock of the water and the rivers stopped,
  six views - the start's, near, far across the map's seam, and three others - came out the same to the pixel.
  `--nocull` draws every mesh, for setting the two beside each other.
- **A surface gives back everything it made as it leaves the tree** - its meshes, its some 4,500 materials and their
  textures - where until then each lived on until the managed side's collector took its wrapper. Under the debugger that
  was long enough for the lobby's surfaces, one for each world it shows, to still hold their texture sets when the game's
  borders were first drawn on zooming in, and the D3D12 rendering device's descriptor heap ran out, Godot logging every
  frame after (a test run). The heap is also raised to 262,144 descriptors in `project.godot`
  (`rendering_device/d3d12/max_resource_descriptors`), one surface zoomed in using a good part of the default.
- **A DXT1 file's see-through texels are decoded as Direct3D decodes them** - black with no alpha - where Godot's decoder
  makes every DXT1 texel solid (`CTextureManager`, for a file that has any). `map/terrain/stripes.dds` is one, and the
  province techniques mix in the second colour by its alpha: with every texel solid, occupied land was drawn wholly in the
  owner's colour and showed no stripes (reported in testing).
- **A compressed picture whose size is not a power of two is unpacked and each texel set to its nearest colour of five,
  six and five bits** (`CTextureManager`) - *inferred* as what the original's device holds: its texture handler rounds the
  size up to powers of two with no filter (A.3), so D3DX compresses the picture afresh into a texture of the new size, and
  a flat stretch then comes out as that nearest colour. TFH's `colormap_political.dds` is the case that showed it: a land
  and sea mask in DXT3, land 121 and sea 102, which the far technique lays under the province colours. Its own blocks
  decode to (123, 121, 123) near the coasts and (121, 121, 121) inland - a little greener on the GPU - so the far view's
  land near a coast and inland differed by a shade in 12-pixel steps (reported in testing). A screenshot
  of the original has the land (123, 121, 123)'s tint everywhere, red and blue two above green, inland Germany (151, 149,
  151); with the picture set so, ours is (150, 148, 150) and the step gone.
- **The original's `map/terrain/base.dds` keeps five of the ten levels its mipmap chain should have**, which Godot's
  decoder refuses; `CTextureManager` reads such a file's full-size picture alone and makes the levels again.
- **The land borders, built the same day** (section 4, *the land borders*): province lines grey and country lines in the
  original's red dashes, `borders.tga` under 150 and `borders2.tga` to 500, none in the far view. **A blended pass writes
  depth in Direct3D and not in Godot unless told**, so the translator now says `depth_draw_always` for one with
  `ZWRITEENABLE` on (`shaders.md`, section 3.7): without it the sea, drawn after, covered the General technique's beaches,
  which blend, and the coast showed the land's pixel steps. What a General beach lets through is the frame's clear colour,
  the original's mid-grey, which the surface's camera now clears to.
- **The far view's country names, built the same day**: `mapnames.md`.
- **The sea zones' borders and the highlight, built the same day** (section 4), and with them **nothing of this project's
  own is drawn over the surface any more**: `PoliticalMap.gdshader` draws the flat map only where the install has no quad
  cache - a mod with a map of its own and no cache - and the hover marking it drew is gone, the original marking nothing
  under the mouse. Checked with `--screenshot`: the Baltic's faint lines between its zones, and a click on a province
  lifting it while the one before goes dark.
- **The junctions of the land borders, built the same day** (section 4), after testing found the lines "very cut
  up" in a save of 1941: every place three provinces met lost its corner piece on every line into it.
- **The rivers and the surf, built the same day** (section 4), after two readings in the fact base (C.6, C.7), their
  counts the fact base's every one (`OpenHOI3.SaveCheck quads`). Checked with `--screenshot` and not
  reviewed in play: near, the Elbe, the Weser and the rest light bands over the land; far, the rivers fine white lines and
  every coast a dark line. **The near surf's foam was not made out** on a screenshot zoomed in on the German coast - the
  pass adds white by three alphas, so it is faint by its own art, and whether as faint as the original's is for a review in play.
- **The trees, built** (section 4), after a reading in the fact base (C.8), which corrected the record's
  trees.txt reader - it reads `tree_density` too - and its quad a tree - four. Checked with `--screenshot` and `--trees`:
  the Black Forest a canopy of clumps seen from above, the Rhine plain bare; Karelia's trees snowed in the weather mode
  and green in the terrain mode. **The reference settings.txt has `renderTrees=no`**, so without `--trees` none are
  seen, as the original would show none. They have not been reviewed in play.
- **The province names, built** (section 4), after a reading in the fact base (`FINDINGS-farmap.md`, B.7),
  which found the shown byte gating nothing and the record's `MapTile_Update` an instruction inside another function.
  Checked with `--screenshot` under Kassel: every name on its point, Göttingen, Duderstadt and Wuppertal turned as
  positions.txt turns them, in its own case, black. **kart_font's "Another Typewriter" had no stand-in**, and Liberation
  Sans drawn into its boxes left gaps round the narrow letters - "Bi el ef el d"; it is drawn in Liberation Mono since
  (`fonts/readme.md`), its letters 28 to 40 pixels wide being nearly a monospace. They have not been reviewed in play.
- **The hierarchy's lines and the air map's rings, built** (section 4), through `hierarchy.fx` and `circle.fx`
  after readings in the fact base (`FINDINGS-hierarchy.md` 7, `FINDINGS-airmap.md` 8), which corrected the lines' seam
  - the end further east moved a width west, a copy drawn a width east only. Checked with `--screenshot`: OB West's
  corps and divisions in their blues with the arrowheads running, and the air mode's rings green round Germany's bases at
  every height. The 2D layers that drew both stay for a map drawn flat.
- **Next**: the map surface is whole but for terra incognita, a scenario's alone, which there are none of here. The
  counters and the flags are the interface's effects left.

## 7. Off-screen views of the surface

*Ours*, built for the Wiki's maps (`wiki.md`, section 5a): the surface drawn a second time, into a view of
its own, with colours of its own - a picture of the map as it was, or as a page colours it, that looks as the map does,
while the game's map does not change for it. The original has nothing like it.

- **What it is** (`Map/CMapMirror`, made by `CMapSurface.Mirror`): a `SubViewport` with a world of its own and a camera in
  it clearing to the surface's mid-grey. The game's camera never sees what it draws, nor it the game's.
- **Aimed** at a point of the 2D map, a zoom and a size, the camera worked out as the map view's (section 3). It takes the
  political style's way for its height (General near, General_Low far), the sea's technique for its height (or the
  simple one), the land borders under `border_cutoff` with the border picture of the height, the rivers, the sea zones'
  borders and the surf of the height - each mesh **the surface's own**, the culling's rectangles (`CMapCulling.Seen`)
  saying which its camera sees, in the order they were made and with their sorting offsets. **The land borders are
  taken by what their pixels cover**: the culling's rectangle for them is the corner flags' ±1000, which takes in every
  tile for a thousand pixels about - 976 of them for a view of 453 by 302 pixels, against 89 tiles of land - so the view
  takes the flags off first. *Measured*: the game's own culling has the same wide rectangles for the land borders, and
  draws them so; left as it is here. A way or a sea technique the surface has not made yet is made, as it would be in a
  while (section 6).
- **Kept near** (`CMapMirror.AlwaysNear`, for a video of the war: `video.md`, section 4): a view that
  asks for it takes the near look at any height - General, the near sea and surf, and the land borders whatever
  `border_cutoff` says, with the border picture of the height (`borders3.tga` above the second of `border_heights`, a
  country's dashes alone) - where the game's map draws its far paper. Such a view under 2.5 picture pixels a map pixel is
  drawn at twice its size each way and averaged down (`Viewport.Scaling3DScale` 2, bilinear): at a pixel or so a map
  pixel the terrain sheet sparkled and the dashes of a line one map pixel wide broke. Nothing of the original's; the
  Wiki window's own maps keep the game's rule.
- **Its materials** are copies of the surface's, one a mesh: the same effect, made once with Godot's global uniforms
  (`shaders.md`, section 3.11) as plain ones, so that its view and projection are its camera's and its clock is stopped at
  nought; every parameter copied from the surface's material, but a world matrix moved to the copy of the map nearest
  its camera, the sea zones' borders' world-view-projection made for its camera, the sea's camera its own, and the
  textures: **its own province colour lookups, border lookup and fog** in place of the surface's, the border picture of
  its height. Every other texture is the surface's, read and never written. **What a mod's map look reads of the live
  game it is not handed** (section 9; the user's word, that the Wiki's maps and a video drawn on the
  political map look as the political map does): by the effect's name for each parameter or texture (the translation
  the shader was made from, `CEffectShaders.TranslationOf`) and a parameter told apart from a texture
  (`CGodotShader.AskedFor`), as an effect may have one of each under one name - BlackICE's land has its brightness and
  the lamp's light both as `OpenhoiLight`, and the brightness given the texture read nought and left the Wiki's land black -
  `OpenhoiPolitical` is 1 - every Wiki map mode is a
  colouring in the political style - `OpenhoiSun` nought (no night), `OpenhoiGlobe` the surface's, `OpenhoiFieldsFresh`
  nought - the distance fields are the live game's borders, wrong for another moment, so no border band is drawn in a
  view (making fields for each moment was declined for its cost) - `OpenhoiCountryMap` a white texel (every province
  known: its alpha is the live game's fog), only where an effect asks for it by that name and not the sea's `color0`,
  the same texture - `OpenhoiSelection` a texel of nought (nothing selected) and `OpenhoiFronts` one of 255 (no front
  near).
- **Its colours** are what it is given (`Paint`): each province's two colours written as the lookups are in any style but
  0 (section 5.1), alpha and all. **Its land borders** (`Border`): whether two provinces are held alike and a number for
  who holds each - the border lookup made as the map's (section 4), its junctions by the game's passes on a copy of the
  corners as read from the map cache (`CMapSurfaceKeeper`), never the game's view's, whose bytes carry over. One copy
  serves every view of a surface, made on a thread of its own the first time a view is asked for (some 0.1 s, 14 MB for
  TFH's 139,085 corners); each view's passes start from what the last left. **A view made with corners of its own**
  (`CMapSurface.Mirror(parent, ownCorners: true)`) works them out on a copy of its own instead, made
  the same way: a video's two views of the land before and after its sweeps (`video.md`, section 4, *Borders that
  move*) are drawn by turns every frame, and each is to carry its own junctions from one frame to its next, as the
  game's view does, not start from the other's. The fog is a white texel: every province known well.
- **Drawn once** when asked (`Render`, a `SubViewport` updated once), never every frame. A surface given back lets its
  views go first; a view let go gives back its materials and textures.
- **Not drawn**: the trees, the names, the counters, the 2D layers' pictures and lines, the selection, the battle
  plans, the fronts and the rings.

## 8. A tint over the provinces

**Ours** (`CMapSurfaceTint`, `MapTintLand.gdshader`, `MapTintSea.gdshader`), for an enhanced game's weather figures
(`custommapmodes.md`, section 9): a colour and a strength for each province laid over the map as its style draws it, where
the terrain modes' Graphical technique takes no province's colour and the water's Color techniques lay one at a fixed 0.8.

- **The land and the beaches** are drawn once more with their own meshes, their vertices placed as `terrain_2_0.fx`
  places them, each instance at its tile's middle; two materials serve every tile. Their province is read as the effect
  reads it, so the tint ends exactly where the land does.
- **The sea** is the water's quad once more, a tenth of a unit over it, each pixel's province read from the raster's
  texture, the four nearest texels blended. The land hides it by its depth.
- **The order**: the land's at the land's priority and before the rivers, the sea's at the water's and before the surf, each
  put after the other transparent meshes of its priority by its sorting offset - **a higher offset is drawn later**; with
  a lower one the near water, which is blended, was drawn over the tint and hid it, where the far water is not and did not.
- On a render layer of its own, so that the camera's mask shows and hides it and no off-screen view draws it. Made with the
  ways under the loading screen in an enhanced game: made as it was first wanted, the first frame took 340 ms.
- **By pixel instead of by province** (`SetPixelTint`), for the map inspector (`docs/mapinspector.md`, section 4): a
  texture of the map's size holding a picture's palette numbers, and one of 256 colours they are looked up in, with no
  blending between pixels. `SetTint` goes back to the provinces. No game uses it.
- **A tile's ground by another picture** (`SetGround`), for the map editor (`docs/mapeditor.md`, section 2): the tile's
  terrain-index picture (section 4, tex1) put in the place of the cache's in every way the tile is drawn. Each surface reads the cache's
  pictures itself now and not through the texture loader, which keeps a file by its name.

## 9. A mod's map look

*Ours*, for BlackICE's rework of every screen (`frontendlook.md`): `interface/openhoi/maplook.txt`, read in an
enhanced game alone from the frontmost layer whose file has one (`Content/Map/CMapLookReader`), over what
`map/default.map` says - which the original reads too, and draws by.

    map_look = {
        near_at_every_height = yes   # the near view's ways, pictures and sea at every height
        border_cutoff = 3000         # the land borders drawn under this height, in place of default.map's
        political_borders = no       # the original's border lines not drawn on the political map
        country_colours = { GER = { 86 109 95 } ... }
        tilt_close = 0.6             # the camera's lean when closest, in radians
        tilt_from = 220              # the height above which it does not lean
        tilt_to = 60                 # the height under which it leans the whole tilt_close
    }

**A look for each theme** (*ours*). A further `map_look` that names a `theme` of the mod's declared interface
(`uilanguage.md`, section 8) is laid over the first while that theme is in force, and over those of the themes it descends
from, the farthest first (`CMapLooks`):

    map_look = {
        theme = military
        vignette = 0.5
        country_colours = { GER = { 100 101 74 } ... }
        lamp = { allies = 0.7 seen = 0.35 spread = 16 time = 0.6 }
        effect_figures = { OpenhoiSeaDeep = { 0.09 0.12 0.12 } OpenhoiLamplight = 1 }
    }

It may write every key the first may, and what it does not write stays - inside `country_colours`, `effect_figures`,
`openhoi_counter_motion`, `openhoi_battle_effects`, `lamp` and `minimap` too, entry by entry. A theme without a block has the first's look as it is: the
same object, so that nothing at all is done on a switch between two such themes. Each theme's block is taken from the frontmost
layer whose file has one for it, so a mod laid over another may bring a theme's map alone. **A switch is taken at once**
(`CGuiContext.MapLookChanged`), in a game and in the lobby: the screen pass, the lean and the fades as they are read each
frame, the effects' figures and the ways of drawing by the surface (`CMapSurfaceLook`), the map's colours in the next frame
that may read the game (`CMapViewLook`), the minimap and what lies behind a country screen by those. Between two switches it
costs nothing: every figure is set as a material is made and as the look changes.

- **`effect_figures`** - `OpenhoiInner = 0.5`, `OpenhoiSeaDeep = { 0.05 0.07 0.07 }`, one figure or two to four: given to
  every effect of the map's - the land's, its beaches' and borders', the sea's, the rivers', and `billboard.fx` and `counter.fx`, which
  draw the small pictures and the counters' plates (`CMapEffectFigures`) - that has a parameter of that name, in place
  of the value the effect file gives it. The names are the mod's own, each beginning with `Openhoi`; those the engine sets
  (`OpenhoiTime`, `OpenhoiSun`, the arrows' `OpenhoiFill` and the like) are refused. So one effect file serves every theme, and a switch compiles nothing.
- **`grade_shadows`**, **`grade_lights`**: what the screen pass's `grade` multiplies the map's shadows and its lights by, red,
  green and blue; without them the cold and the warm it always had. **`vignette_from`**: how far from the middle of the screen
  the vignette begins, 0.35 without it.
- **`name_colour`** - `{ 0.93 0.88 0.74 }`, each from 0 to 1: the one colour the countries' names are written in, in place of each font's own; not with the player's Legacy map on.
  **`name_colour_lit`**, the same, for the country whose land lies in the whole of the `lamp`: its light would drown a light name.
  **`province_name_colour`**, the same, for the provinces' names, the sea's too, which their font writes in black: on a dark map they are lost.
  **`province_name_colour_lit`**, the colour of the provinces' own names there, near the ground (`CProvinceNames`): a look that prints that land in a dark ink
  would lose their font's black. Which land it is comes with the map's colours, so a hand changed is seen at their next making.
  **`province_name_colour_sea`**, the colour of the sea provinces' names, for a look whose land wants dark names and whose sea light ones; without it
  the sea's are written as the land's. **`province_name_edge_sea`**, the colour of a thin edge round them, for a light name that comes over a light coast;
  without it there is none.
- **`minimap`** - `{ dark = { r g b } light = { r g b } }`: its picture drawn from the one colour in its darkest to the other
  in its lightest, its day and night and the camera's frame over it as ever.
- **`lamp`**: the light on the political map, as it were a lamp over a table. The land the player **holds** - what he occupies
  too, and not what is occupied of his - lies in the whole light; what his faction, his allies, his puppets or his overlord hold
  in `allies` of it; other land he knows at 2 or more in `seen` of it; the rest in the dusk (`CMapLight.On`). In the lobby it is
  the chosen country's, and everything is lit until one is chosen; so it is where nobody plays - or lies in `nobody` of the light, where
  the look gives that (1 without it): a map that is dark in the game is dark there too. The light runs out softly over the
  land about it, by some `spread` map pixels, the sea neither lit nor lighting, and comes to where it now belongs in `time`
  seconds. An effect that would draw by it has `OpenhoiLight`, a quarter of the map's size, the light run out, and
  `OpenhoiLightOf`, each province's own laid out as the lookups; in each the light so far in red and the light to come to in
  green, and `OpenhoiLightShare` how far it has come. What light and dusk look like is the effect's. Made on a worker, and only
  as a colouring of the political map finds a province's light changed; an off-screen view has everything lit. Only what is drawn.

- **`near_at_every_height`**: the surface never takes the far view's ways - `terrain_sheet_heights`' first height
  passed, the land, the beaches and the sea are drawn by the near view's techniques with its pictures - so the map
  keeps one look as the camera rises, the lobby's arrival through it (the user's report: "like a different shader is
  applied"). What else goes by that height is as before: the country names, the counters and the rest of the far
  view (`CMapView.InFarView`).
- **`border_cutoff`**: the land borders, the provinces' among them, drawn under this height; the picture they take by
  the height is default.map's as before.
- **`political_borders`**, yes by default: whether the original's border lines are drawn over the political map. BlackICE's
  effect files draw the borders there themselves, from the distance fields, and leave the original's lines wholly clear, so
  its look says no and they are not drawn - half of all the map drew, for nothing (`docs/performance.md`, section 63); its
  theme "Classic", which has the original's lines, says yes. It holds only while the political mode is shown and the effect
  files draw the mod's map (the player's Legacy map off): every other mode has the lines, and so has the Legacy map. An
  off-screen view (section 7) draws them as before.
- **`country_colours`** - `GER = { 86 109 95 }`, a tag and its red, green and blue from 0 to 255: the colour a country
  is drawn in on the political map, in the lobby and in a game, **while the effect files draw the mod's map colours**
  (the player's Legacy map off; `shaders.md`, section 2) - a tag not given keeps its own. Only the map's
  palette: the country's own colour is what the game holds, and the ledger, the charts, a save and the original see
  that (`CPoliticalMapColours`'s `colourOf`; `CMapSurface.CountryColour`).

- **`tilt_close`, `tilt_from`, `tilt_to`**: the map's 3D camera leans back from straight down as it comes down - none
  above `tilt_from`, the whole `tilt_close` (radians, at most 1.1) under `tilt_to`, eased between
  (`CMapLook.TiltAt`) - **while the effect files draw the mod's map** (the player's Legacy map off), in the lobby and in
  a game; the lobby's arrival leans by its own figures, the more of the two taken (`CMapView.ShownTilt`). The pointer
  finds the province under it through the leant camera (`CMapSurfaceCamera.GroundAt`). The counters, the buildings'
  pictures (capitals, ports, airfields, forts, factories) and the battle markers stand where their places show on the
  leant ground, upright, scaled by their distance from the eye (`CLeanView.Place`; `CUnitCounters.Lean`,
  `CLeanDraw`) - a stack's items moved and scaled about its place, so a counter is drawn as ever - and the pointer
  finds a stack where it is drawn. So do the air, naval and resource modes' pictures and the air bases' rings, the
  allied objectives' flags and the weather's pictures. The country and province names, the battle plans' signs, the
  map texts, the selection box and a hierarchy's lines lie on the leant ground in perspective: `MapLean.gdshader`, a
  vertex shader given to those layers while leant, moves every point they draw to where it shows (a straight line on
  the ground stays one on the screen). The arrows and paths are laid on it by moving their edges (`CPathArrows.Lean`).
  **While the game's hours run beside the frame** the counters' drawing is held (`CHeldRedraw`), so leant counters stayed
  where the camera had been and leapt at each hour's end - at the top speed, scrolling, the whole time (found by the
  user). The stacks drawn are kept with their items, and a camera that moves while the drawing is held places them
  again for the lean as it is (`CUnitCounters.Relean`), reading nothing of the game, a selected unit's way with them
  (`LayWaysLeant`).
  In the lobby's arrival the names fade as before, as it was made to.

Also under the mod's look (the player's Legacy map off), *ours*, at the user's asking:
- **A selected province's edge glows**: the land effects may read `OpenhoiSelection`, a byte a province laid out as
  the lookups, 255 where a province is selected and 128 where a whole country is (the lobby's chosen nation,
  `CMapView.Light`), written with the lookups' lift (`CMapSurface.WriteLookups`), and `OpenhoiTime`, the map's clock
  (the global the rivers' `vTime` is); BlackICE's files glow along a selected province's edge, pulsing - a whole
  country's only along its outer edge, its borders and coast, and not each of its provinces'. **The selection is read
  pixel by pixel**: the land effects may read `OpenhoiProvinceIds`, which province each map pixel is, its number's low
  byte in red and high in green as the lookups are laid out, made with the fields (`CMapSurfaceFields`) - the land's
  mesh carries a province only coarsely, and a glow found through it lit a shape that was not the province's (the
  user's report) - and BlackICE's files read it as they read the borders, between the four nearest pixels,
  each a distance to the selection's edge signed by whether its province is selected, so that the edge runs where the
  province's border is drawn and not in the map's pixel steps. For the same reason, under the look a selected province's lookups are **not lifted**
  (`CMapSurface.WriteLookups`), and keep what is known of it in their alpha.
- **Relief**: the land effects may read `OpenhoiRelief`, a soft height of the land at half the map's size made from
  terrain.bmp - each palette index's terrain a height by its name, a mountain's the most, a highland's and a hill's
  less, the rest nought, blurred (`CMapRelief`) - made with the distance fields on their worker; BlackICE's files light
  it from the north-west, so the ranges stand out under the colours. The original's map holds no heights.
- **Day and night** (`day_night = yes`, with `globe_greenwich`, `globe_equator` - counted from the south, as the
  positions file counts - `globe_degree_x` and `globe_degree_y` saying where the map's longitudes and latitudes are):
  the sun overhead at the longitude the game's hour puts it, Greenwich's, its declination by the day of the year
  (`CMapSun`), eased between the hours, handed to every effect as `OpenhoiSun` and `OpenhoiGlobe` (global uniforms;
  the sea's material given them each frame); and the land's lights (`CNightLights`), at half the map's size, a
  small glow at each owned land province's label with smaller lights about it, by its industry, its infrastructure
  above 3 and its victory points - a province with none of them dark - made once (`CMapViewSun`). BlackICE's files darken the night side to a cold blue and light its towns. The
  lobby stands at one in the afternoon. The land effects read the map's textures with rows counted from the south.
- **Fronts**: the land effects may read `OpenhoiFronts`, at half the map's size how far each point is from a border
  between two provinces whose controllers are enemies (`CMovementRules.IsEnemy`) - made on a worker (`CMapFronts`,
  `CMapSurfaceFronts`) whenever who holds what or who fights whom has changed, as the colours are made again
  (`CMapViewFronts`); not in the lobby. BlackICE's files lay a faint warm glow over the border there, slowly pulsing (made subtle at the user's word: "too on the nose"), and
  draw occupied land as thin diagonal stripes of the owner's colour over the holder's, fixed to the map, in place of
  the stripes' picture.
- **Fog of war as fog**: BlackICE's land effects read what is known of each province from the alpha of
  `OpenhoiCountryMap` (the colours' raster, filtered, so the fog's edge is soft) and draw a slow grey fog drifting over
  land known little of, by the clock (`OpenhoiTime`) - nothing new of the engine's. From the heights where the country
  names show (a screen pixel 1.05 to 1.5 map pixels) the fog and the veil fade away and the map is the plain political
  map (the user).
- **The screen pass** (`tilt_shift`, `vignette`, `grain`, `grade` in the map look, all nought by default): the map as
  drawn - the surface and what lies over it, not the interface - read back over itself by `MapScreen.gdshader` on a
  layer of the map view's own under the interface's (`CMapViewScreen`): blurred along its margins as the camera leans -
  the top sixth of the screen and the bottom twelfth, half as much there, at the user's word that it be "a very subtle
  effect on the margins" - by `tilt_shift` mipmap levels at the most lean, held out of focus as the lobby arrives
  (`CMapView.Focus`, `frontendlook.md`, section 7), and graded - a vignette, film grain, cold shadows and
  warm lights. The map-mode fade's frame is laid over it, so it is not graded twice. Where nothing is blurred the same
  grading is drawn by `MapScreenFlat.gdshader`, which does not have the engine make the screen's halvings
  (`docs/performance.md`, section 63); what both share is `MapScreen.gdshaderinc`.
- **The names and the counters fade** (`layer_fade` in the map look, seconds, nought by default; the user's
  word: "I need both cases fading, not being instantaneous"): the province names fade in and out as a whole as the
  camera crosses the height that shows them (`CProvinceNames.FadeSeconds`) - each name still fading in over 1.5 seconds
  as it takes its slot, as the original's - the country names as the far view begins (`CMapView.StepCountryNames`), and
  what the far view hides - the counters, the buildings, the markers, the objectives - as it ends
  (`CUnitCounters.FadeSeconds`), drawn until they have faded out. Nothing of the game is read for it.
- **The unit counters travel** to where they come to stand (`openhoi_counter_motion`): `mapunits.md`, section 13.
- **The battles show on the ground** (`openhoi_battle_effects`): `mapbattles.md`.
- **The lean sways with the camera's motion** (`tilt_sway` in the map look, a share of the lean, nought by default;
  the user: "maybe the camera itself can tilt a little when moving to a direction"): where the camera
  leans already, it leans up to that share more as it goes north or comes down and less as it goes south or rises,
  by its speed across the screen (2,400 pixels a second the most) and the zoom's rate, eased in and settling as it
  stops (`CMapView.StepSway`). Far out, where it looks straight down, nothing changes.
- **And turns as it goes east or west** (`turn_sway` in the map look, radians at the most, nought by default; the
  user: "I wonder if we can make the camera tilt when moving horizontally"): the leant camera's eye goes round
  from the south towards the west as it goes east - looking on the way it goes - by its speed across the screen, eased
  and settling as it stops (`CMapSurfaceCamera.Turn`, at most 0.6). The north stays up the screen; everything that lies
  on the leant ground - the counters, the names, the pointer's province - goes by the same camera.
- **How much of both sways there is, the player says** (`camera_sway` in `openhoi_settings.txt`, 0 to 1, the options' slider,
  `gameoptions.md` section 3; `CCameraSway`), asked for by the user: "I'd also have a camera sway slider in the settings". **The turn is
  `turn_sway` times it**: the mod's figure is what the slider gives at 100%, and since a player who has set nothing stands at 10%, he sees a
  tenth of it - BlackICE's 0.2 is 0.02 of a radian then, "90% reduced" as the user asked, and the 0.2 it once was at the slider's end. **`tilt_sway`
  does not grow with it**: whole from 10% up, going out in a straight line below, so that at 0% the camera does not sway at all. The lean itself
  stays at every setting.
- **Whether the camera leans is the mod's to say**: with no `tilt_close`, or 0, it looks straight down at every height, and so it does under the
  options' *Legacy map*. The player had a box for it once; `camera_lean` in an older settings file does nothing.
- **The political mode alone**: every effect may read `OpenhoiPolitical`, a global uniform at 1 while the political map
  mode is shown - a mod's own figure in full not over it - and 0 in every other (`CMapSurface.PoliticalShown`, set with
  the style). BlackICE's files keep their look - the country band, the tint deepening to the edge, the fog, the fronts -
  to the political mode and draw every other mode as the original does, with the selection's glow and the night, and
  the original's border lines (the user: "Every other mapmode does [look weird], because of the shader").
  An off-screen view - the Wiki's maps, a video's - is given 1, with no night, selection, fronts or fog of the live
  game's and its fields not fresh (section 7).
- **A change of map mode fades in**: the frame on screen is kept and laid over the map under the interface, and fades
  out over 0.45 seconds as the new mode shows (`CMapViewTransitions`), a frame's step held to a thirtieth of a second.
- **A game opens on the political map**, the camera coming down onto the player's country from 1.4 times the height
  it opens at over 3.1 seconds, eased (`CMapView.PlayOpening`, from `CSession.Begin`); a turn of the wheel or a drag
  ends it. Not in a scripted run unless it asks with `--animate`; a session that takes another's view over keeps it.
  **It comes up from black** (the user's word: "fade in from black, so with a fade out after loading is
  completed, and also focus in from a blur"): the loading screen goes to black over 0.9 seconds (`Main.StartSession`,
  `CSession.OpensFromBlack`), then the map is drawn black and blurred by 5 mipmap levels, both easing away over 2.5
  seconds (`CMapView.PlayFocus`, through the screen pass's `Focus`), and the interface's layers fade in from 1.4 to 2.5
  seconds (`CSession.FadeHudIn`). A window opened during it is shown at once. **It comes up from grey** (the user's
  word): the map starts without colour and gains it over 1.6 times the focus's time, about 4 seconds, eased, so the
  colour arrives last (`FocusGrey`, the pass's `focus_grey`).
- **The camera glides where it is sent** (the user's word: "quick but smooth"): every `CMapView.CentreOn` -
  a major's flag or a country chosen in the lobby, the outliner, a battle, a message's or a unit's Go To, the theatres,
  the Wiki - takes the camera from where it is to the province, and to the height asked where one is, over 0.3 seconds
  near and up to 0.65 across the world (0.3 + 0.12 log2(1 + the distance in screens at the present zoom)), its place by a
  smoother step and its height as a ratio; a journey of more than 1.2 screens lifts the camera on the way, by 0.12 of
  its height for each screen past that, at most 0.45, highest halfway, by a sine's square so that it starts and ends
  without a knock (`CCameraGlide`, `CMapView.GlideTo`). A frame's step
  is held to a thirtieth of a second. A drag, the keys or an edge scrolling, the minimap and any camera put
  in place at once end it where it is, its height going on to what it was to be. **The wheel does not**: the
  glide has the place and the zoom the height, the one under the other. A game's first place (`CentreOnFrom`, its opening) and the lobby's arrival
  (`LookAt`) stay at once. With the player's Legacy map on, without the mod's look, before the view is on screen, and in
  a scripted run unless it asks with `--animate`, the camera is put there at once, as the original puts it. Checked by
  frames of a glide from the lobby's American flag, Europe to Washington.
- **The camera eases by a spring** (the user's word: the original's ease is "smooth but extremely sharp"):
  where the original closes 0.197 of the gap to the height and the look point wanted every frame - full speed at once,
  and quicker the higher the frame rate (`docs/enhanced.md`) - the camera here is brought there by a critically damped
  spring (`CCameraSpring`, `CMapView.EaseCamera`): its speed built up from nought and let down to it, never past a
  place that stays, about 0.18 seconds to come most of the way, the same at any frame rate; the height's on its logarithm,
  so every notch alike. The keys' and the screen's edges' steps are the original's, and a notch's of the wheel at rest: a
  tenth in and a fifth out at the default `zoom_speed`, to the same limits. A frame's step is held to a twentieth. With
  the player's Legacy map on, or without the mod's look, the original's ease.
- **The wheel turned fast, and to and fro** (the user: "the game doesn't feel smooth for some reason when
  zooming in and zooming out. Like cycling it"). Four things were ours, all under the same conditions as the spring:
  - *A notch is sized by the height wanted*, not by the one the camera has got to. The original's camera has all but
    arrived when the next notch comes; the spring lags, and a tenth of a height still far above took several tenths off
    the one wanted: twelve quick notches in ended at 40 where they make 146. Every notch counts, two in a frame too.
  - *The height the spring goes to is itself eased* (`CCameraSpring.Lead`, 0.035 seconds, the spring then 0.14): a
    notch jumps what is wanted, and the spring alone answered each with a knock. Half the way takes as long as before.
  - *The wheel turned round on the way no longer stops the camera dead*: the spring used to stop on a place it would
    pass, which a place moved the other way made it do with its speed still up. It passes and comes back.
  - *The map's point under the pointer stays under it*, in and out (`CMapView.HoldSpot`), worked from the zoom and the
    lean as they stand in the frame, in place of the original's pull of 0.133 of the way a notch towards it - which
    moved it by up to a thousand pixels over some turns of the wheel, and out as well as in. What sways with the camera
    (`CMapView.Felt`) feels the zoom and not these moves: they turn round with the wheel, and swung the interface.
- **The player's movement wins over the zoom** (the user: "when I zoom in and then try to move the camera while
  the zoom is taking effect... the zoom takes precedence and moves the camera towards the point Im zooming to"). The spot
  is held as long as nobody moves the map. From the first frame of an arrow, the pointer at the screen's edge, a drag, a
  press on the minimap or a Go To (`CSpotHold`), nothing of the holding move that goes against that way is made, and what
  goes with it or across it is let go over some hundredth parts of a second (a time constant of 0.025), so that the map does not
  jerk aside; the height eases on to its goal about the middle of the view. **The wheel turned while the player moves the map**
  zooms about the middle too: a scroll that moved it in the last frame, an arrow held - between two of its repeats too - a
  drag that has moved, a glide. Turned after he has stopped it holds the spot again: at once where the zoom was at rest, over
  0.08 seconds where it was going. What a scroll still has to ease to moves with the held spot, or the two pulled at each other.
  The original's zoom has no such fault and is as it was: a notch moves the place looked for an eighth of the way once, and
  the scroll moves the same place on.
- **The camera moves by a paced frame time** (the user: the whole map "jittery" scrolling at the screen's
  edges, on a screen of 180 Hz): the scroll's step and the spring take not the frame's time but the median of the last 31
  frames' (`CFramePace`), and make up what that falls behind the clock by an eighth of it a frame, at most three tenths
  of the median. After a slow frame those kept ready are drawn in a burst - 28 ms told and then six of 2.5 where 5.5 were
  shown, measured - and the map lurched with it; held only from above, as it was at first, it halved its speed
  over the burst and lost the time. A frame rate that falls and stays down moves the median after it within sixteen
  frames. Under the same conditions as the spring.

With no file, or a key not given, the map is drawn as default.map says. The player's *Legacy map* does not
touch it: it is the effect files' colours alone (`shaders.md`, section 2).

A mod's land and water effects may also ask for **the map's distance fields** (`OpenhoiBorderField`; `shaders.md`,
section 2): how far each pixel is from a border between two colours of the map, between two provinces and from the
coast. BlackICE draws its borders and coasts from them rather than from `borders*.tga` and the surf: the original's
border pictures are a chain of tiles a pixel each, red dashes for a country, which close up reads as blocks of
different sizes (the user's report). The fields are presentation only, made from the map and the colours
being drawn, and nothing of the game's. **The coast's distance is smoothed by about a pixel** (`CMapDistanceFields.
CoastSmoothing`, a Gaussian of deviation 1, an island or cape that would be lost kept to its own shape): the map's coast
runs in pixel steps that the beaches already round in the terrain view, and a band measured from it showed them (the
user: "lighter, akin to what the province borders are"); BlackICE's files cut the land and its beaches
to that line, so the coast's edge and its band run smooth together. **They are held in squares of 64 pixels** (`CMapTiles`), one that
is the same all over as one byte, and where provinces change colour only the squares within reach of them are worked out
again; so too the fronts (`performance.md`, section 58).

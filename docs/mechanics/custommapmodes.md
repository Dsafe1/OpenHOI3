# Custom map modes

An enhanced game's own: a map mode's button lists other things its mode can shade the land by. Nothing here is the
original's, which has sixteen map mode buttons and no way to add to what one shows.

It stands where BlackICE's utility had its Custom Mapmode page, and its rules are that page's (the mod's
`docs/bicelib/features.md`, *Custom Mapmode page and the custom map mode*) but for where it is reached from. The
user's words: "This one should also probably be done directly in the engine, skipping the utility step.
For this I think we could just make the Map-Mode buttons right click-able to open a small list (like the unit
upgrade selection)." And, asked whether each kind should go on the button it belongs to or all on the
Victory Points button as the DLL has it: "Yes do the first."

`CCustomMapSource`, `CCustomMapSources`, `CWeatherMapSources`, `CCustomMapShade`, `CCustomMapScale`, `CCustomMapColours`, `CCustomMapLegend`,
`CFactionColours`, `CFactionMapColours` in `lib/OpenHOI3.Interface/Map`; `CCustomMapModes` in `src/Screens`; the painting in `CMapView.RefreshColours`.

## 1. In a line

A right click on the Political, Infrastructure, Resources, Supply or Weather map mode button opens a list; a row chosen, the mode
shades every land province by that one figure in ten shades, with a legend; a left click on any map mode button is the
game's own mode again. The Naval button's list has one row besides the game's own, the convoy map mode, which shades nothing by a figure
and is a mode with tools of its own (`ownconvoys.md`, section 7). The weather's figures have colours of their own and may be laid over the terrain instead of in
its place (section 9). The Political button's one row colours the land by faction (section 10).

## 2. The list

**In an enhanced game** a right click on one of six buttons opens `openhoi_mapmode_list`, its foot on the button
and its right edge on the button's, kept on the screen. A second right click on the same button shuts it, and so
does a left click on any map mode button. Those buttons' tooltips gain the line `OPENHOI_MAPMODE_TIP`.

| button | kind | its rows |
| --- | --- | --- |
| Political | whose land it is | the factions of section 10 |
| Infrastructure | a building's level | every building the game defines, in `buildings.txt`'s order, by its own name |
| Resources | a resource's amount | Energy, Metal, Rare Materials, Crude Oil, Manpower, Leadership |
| Supply | a supply figure | the eleven of section 3 |
| Weather | a figure of the weather | the eight of section 9 |
| Naval | no figure | the convoy map mode, `OPENHOI_MAPMODE_CONVOYS`; no list in a game without it |

The first row is always `OPENHOI_MAPMODE_GAME_OWN`, the mode as the game has it. A row pressed shuts the list, sets
the button's mode and, but for that first row, the source.

**The source lives with its host mode alone.** Any map mode button pressed - the host's too - puts the game's own mode
back; another mode chosen by a key or by a screen leaves the source set and unshown, and nothing brings it back but
the list. The legend's close button clears it too. Nothing of it is in a save, a hash or a command: it is what one
player looks at.

*Ours, against the DLL:* there the one custom mode takes the Victory Points button over and is chosen on a page of
the utility; the Victory Points mode here is the game's own always.

## 3. The sources

**A building**: the level that works in the province - what bombing left, not what was built - cut to whole levels.
Nothing to show under one, or above a hundred. Scale: level.

**A resource**: what the province yields today of energy, metal, rare materials or crude oil, or its manpower or its
leadership. Nothing to show at nought or below, or above 1000. Scale: map.

**A supply figure**, each the day's supply pass's own or made from it (`supply.md`):

| key | what | scale | unit | more is worse |
| --- | --- | --- | --- | --- |
| `days_of_supplies` | the supplies lying there over what the units drawing on the province need a day, held at 365. Nothing where they need nothing | bands 0, 1, 2, 3, 5, 7, 10, 15, 21, 30 | days | |
| `days_of_fuel` | the same for fuel | the same | days | |
| `depot_distance` | how far the province is from its depot as the network counts it; 100000 where the depot cannot be got to. Nothing for a province that draws on no depot | bands 0, 1, 2, 4, 7, 12, 20, 35, 60, cut off | cost | yes |
| `depot_detour` | that distance less the provinces on the way, never below nought. Nothing with no depot or cut off | bands 0, 1, 2, 3, 5, 8, 12, 18, 26, 40 | cost | yes |
| `supply_load` | what was asked of the province today over what it can pass on in a day, held at ten times. Full where it can pass nothing. Nothing where nothing was asked | bands 0, 10, 20 ... 70, 85, 100 percent | percent | yes |
| `fuel_load` | the same for fuel, against the same capacity | the same | percent | yes |
| `supply_tax` | what a load loses crossing the province. Nothing with no depot | bands 0, 0.025, 0.04, 0.05, 0.06, 0.075, 0.1, 0.125, 0.15, 0.19 | amount | yes |
| `supply_traffic`, `fuel_traffic` | what was taken out of the province today for provinces further out. Nothing at nought | map | amount | |
| `supply_stock`, `fuel_stock` | what lies in the province. Nothing at nought | map | amount | |

An amount below nought or above a million counts as nought. A building's row is named by the building's own text; a
resource's and a supply figure's by `OPENHOI_MAPMODE_<KEY>`, and a supply figure has an explanation,
`OPENHOI_MAPMODE_<KEY>_DESC`.

## 4. From a value to a shade

Ten shades.

- **Level**: the shade is the level, held between 1 and 10.
- **Bands**: ten fixed starts, lowest first. The shade is one and how many starts after the first the value reaches.
- **Map**: ten starts worked out from the map and then used as bands. Every province's value above nought is
  gathered and sorted; `low` is the entry at index `floor(0.01 n)` and `high` the one at `floor(0.99 n)`. Where `high`
  is not above `low` all ten starts are `low`. Else start *i* (0 to 9) is `low x (high / low) ^ (i / 9)`, rounded up -
  a billionth taken off first - with the first set to `low` and the last to `high`: the same step up a shade, not the
  same amount, since amounts like these are lopsided. *n* is kept for the legend.

**Where more is worse the shade is turned round**, eleven less it, so the bottom shade is the one to worry about
either way.

**The scale is made again with every colouring of the map** - when the source is chosen and whenever the mode's
colours are made again (`mapmodes.md`, section 1). *Ours:* the DLL works a resource's scale out when it is picked
alone, and a supply source's daily.

## 5. A province's colour

By what the player knows of the province (`intelligence.md`); it is **seen** at 6 or more, where the province view
starts showing buildings.

1. A supply figure, not seen: dark grey 120, whatever it holds.
2. Nothing to show: light grey 200 where seen, dark grey where not.
3. Else its shade where seen, and **shade 1 where not** - that there is some, and not how much.

One flat colour, no stripes. The sea is the host mode's own.

**Two palettes**, the player's choice, kept in `openhoi_settings.txt` as `mapmode_palette = green` or `heat`:

- **green**, the default: green `90 + 165 s / 10`, red and blue `24 + 36 s / 10`, in whole numbers, *s* the shade;
- **heat**: the Infrastructure map mode's own ten colours, red through yellow to green, with its step back in
  brightness between the sixth and the seventh.

## 6. The legend

`openhoi_mapmode_legend` stands while a source is shown in its host mode, and may be dragged: the source's name in
`title`; ten swatches, `swatch_1` to `swatch_10`, white pictures given their shade's colour; under each, `under_1` to
`under_10`, for a building the shade's number and else the value the shade starts at - which where more is worse
runs the other way, the largest under the first; `palette`, a button that says the palette in use
(`OPENHOI_MAPMODE_PALETTE_GREEN`, `_HEAT`) and changes to the other; and `close`, which puts the game's own mode
back.

A start is written by its unit: an *amount* and *days* to about three figures - no decimals from a hundred, one from
ten, two from one and three below, the noughts at the end taken off; a *cost* whole, or `OPENHOI_MAPMODE_CUT_OFF`; a
*percent* whole.

**The background's tooltip** is the lines the page had under its swatches: the source's explanation; for a map
source `OPENHOI_MAPMODE_MAP_NOTE` with `$COUNT$` provinces and `$TOP$` where the top shade begins, or
`OPENHOI_MAPMODE_NONE_HAS_ANY`; for a building `OPENHOI_MAPMODE_LEVEL_NOTE`; and what the greys mean,
`OPENHOI_MAPMODE_GREY_NOTE` or for supply `OPENHOI_MAPMODE_GREY_SUPPLY_NOTE`.

Both windows and the list's row, `openhoi_mapmode_entry` with its button `pick`, are declared in the mod's
`interface/openhoi/mapmodes.gui`, every picture a built-in element (`builtin.md`); the texts are in its
`localisation/openhoi`.

**A declared legend** has the fact `shows`: `some`, or where not one province has any of the source `none` - `no_supply` for one of the supply
map's, of which the days of supplies and of fuel need what the last midnight's supply pass reckoned for each province (`SupplyNeed`), which no save has: **a game
just loaded shows neither until the day turns** (seen by the user, as a map that looked broken). The list shuts by a button `close` where its window has one.

## 7. The province's tooltip

The host mode's own, since the mode is the host's: a supply figure under the Supply mode's lines, a resource under
the Resources mode's, a building under the Infrastructure mode's.

**In an enhanced game the Resources mode's tooltip gains two lines**, in the game's own mode and under a custom
source alike, after the four goods and before the strategic resource: `MANPOWER_IRO` and `PV_LEADERSHIP`, each with a
colon and the province's figure to two places rounded half up, where it is above nought and the player knows the
province at 1 or more - the goods' own test. The DLL adds the same two.

## 8. Trying it

`--custommap=<kind>:<key>` sets a source as its list would: `--custommap=supply:depot_distance`,
`--custommap=buildings:industry`, `--custommap=resources:energy`, `--custommap=political:factions`, `--custommap=weather:temperature` - a weather figure with
`:shaded` or `:full` after it, drawn so for the run whatever the player's setting.

Tried with `--click` - the list from a right click, a row chosen, the legend - and not reviewed in
play.

**The list goes at a click elsewhere and when a main screen opens**: a press of the left or right button anywhere but on the list shuts it and is left to whatever it was meant for, and so does a country screen or the Statistics coming up (`CCustomMapModes._Input`, `ScreenOpen`). A second right click on the list's own button still shuts it and does not open it again.

## 9. The weather's figures, and shading over the terrain

Asked for: eight figures on the Weather button - "temperature with a red - green - blue scale", mud, frozen,
precipitation, overcast, humidity, wind speed and pressure - and "this time I would like to test how it looks if the custom
mapmode only adds to the way the map is drawn", with a switch between that and the usual way. `CWeatherMapSources` in
`lib/OpenHOI3.Interface/Map`; the tint in `CMapSurfaceTint` (`mapdraw.md`, section 8).

| key | what | shade starts | colours | the sea |
| --- | --- | --- | --- | --- |
| `temperature` | degrees | -50, then 20, 10 and 5 under `LANDLOWTEMPERATURETHRESHOLD`; it, and two even steps to `LANDHIGHTEMPERATURETHRESHOLD`, to the whole degree; over that, and 5 and 10 over it | four blues, three greens, three reds | yes |
| `mud` | the share muddy. Nothing at nought | tenths | browns | no |
| `frozen` | the share frozen. Nothing at nought | tenths | pale blue to white | no |
| `precipitation` | the same of what falls | tenths | blues | yes |
| `overcast` | the same of the sky clouded | tenths | light to dark grey | yes |
| `humidity` | percent. Nothing at nought | tenths | sea greens | yes |
| `wind_speed` | km/h. Nothing under 1 | 1, 2, 5, 10, 15, 20, 30, 45, 70, 100 | violets | yes |
| `pressure` | millibars | five even steps from `PRESSUREMIN` to `PRESSUREDEFAULT`, it, and four more to `PRESSUREMAX` | violets below, oranges above, nothing laid at rest | yes |

**Where the figures live**: the two temperatures and the three pressures are `[defines]`, the `weather` block - BlackICE's
blues end at 5 degrees and its reds begin over 27, the base game's at -1 and 20; every colour, strength and other start is
this engine's. **The blues and the reds are where the rules are**: a temperature under the one threshold is cold to a land
unit and one over the other hot (`weather.md`, section 5), and at either it is neither.

- **Shown of every province**, whatever the player knows of it, as the weather's pictures and its tooltip are.
- **Colours of its own**, so the palette does not change them, and the legend's `palette` button is put away for the
  button `display`.
- **They follow the hour**, at most four times a second, where the game's own weather colours do not (`weather.md`,
  section 6): shaded, the tint alone is made again, half a millisecond; in full, the map's colours.

**The two ways of drawing them**, `display` in the legend (`OPENHOI_MAPMODE_DISPLAY_SHADED`, `_FULL`), kept in
`openhoi_settings.txt` as `mapmode_weather = shaded` or `full`:

- **shaded**, the default: the weather mode as the game draws it - the terrain's own picture, the water, the borders, the
  weather's pictures - and each province's colour laid over its ground and its sea, as strongly as its shade says (0.15 to
  0.8, the stronger the further from ordinary). A province with nothing to show is left as it is.
- **full**: as every other custom map mode: the land in the General techniques' flat colours, light grey where there is
  nothing to show, and for a figure shown of the sea the water in the provinces' colours, by the map style the air mode
  has. Mud and frost leave the sea as it is. The weather's pictures stay.

A mod that declares no `display` has the figures shaded. *Only the weather's*: the other three buttons' sources are drawn
as they were; what shading over their host modes would look like was not asked or tried.

**Seen in the client**, BlackICE's saves of June and November 1941: all eight shaded, the temperature in
full, the list, a row and the button by the mouse's own events, close in and over the whole world, across the map's edge,
and the fronts moved on after 20 hours. The flat map, where the install has no surface to draw, is shaded in its own
colours and was not looked at. **The colours and how strongly each is laid were judged good by the user**.

## 10. The factions

Asked for: "Faction display for the political map mode. So that the provinces a colored according to faction colors".
`factions`, the one row of the Political button's list; `CFactionMapColours`.

- **The ground is the controller's faction's colour, the stripes its owner's faction's**, as the political mode does with
  the countries' own colours: land one faction holds of another is striped, land held within one faction is not. Where
  the controller is no country, the ground is the owner's.
- **A country is in the faction the game has it in**, and no other: one at war beside a faction, or the puppet of a
  member, is shown in none until it joins. The Wiki's war videos put the first of those with its fellows; this does not.
- **The colours are this engine's**, `CFactionColours`, and the Wiki's maps and videos take the same (`video.md`, section
  3): the Axis grey 132 132 138, the Allies blue 32 82 200, the Comintern red 196 32 32, and a faction of a mod's own one
  of three spare colours. No file of the original gives a faction a colour. Land of no faction, and nobody's, is a pale
  paper, 236 232 222.
- **The same whatever the player knows of the province**: not at half brightness where little is known, as the political
  mode has it - who is in a faction is no secret, and the paper at half brightness is near the Axis's grey.
- **Coloured again** when the political mode is: land changing hands, a faction joined or left (`mapmodes.md`, section 1).

**The legend** is a window of its own, `openhoi_mapmode_faction_legend`, in place of the shades': `title`, `close`, and
as many pairs `swatch_1`, `under_1` ... as the mod declares - a faction each, by the game's own name for it, and the last
shown `OPENHOI_MAPMODE_NO_FACTION`. Swatches not needed are put away; with more factions than swatches the last factions
are left out. The background's tooltip is `OPENHOI_MAPMODE_FACTIONS_DESC`. In a window declared in the interface language `shows` is `some`. The province's tooltip is the political mode's.

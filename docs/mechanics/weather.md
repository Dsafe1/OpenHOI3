# Weather: fronts, a province's hour, the seasons, and the weather map

Every province has a weather, made again every hour: humidity, pressure, wind, temperature, precipitation, cloud, and
on land mud and frost. **Fronts** born at the map's low pressure zones carry humidity, low pressure, wind and warmth
across the provinces they step into; **high pressure** spreads out of its own zones; each province then makes its cloud
and rain out of its humidity, its frost and mud out of rain and cold, and pulls its temperature toward a target set by
`climate.bmp`, its terrain, the **season** and the night. What weather does to a march, a battle, supply and the air was
built before it (section 5); this is the weather itself. Read out of the original - `reversing/findings/FINDINGS-weathersim.md`,
which consolidates and corrects `FINDINGS-weather.md`, `FINDINGS-weatherfront.md` and `FINDINGS-temperature.md` - and
checked against two reference saves an hour apart (section 7). `confirmed` unless marked.

Every figure is in thousandths and every division C's, cut toward nought; a figure marked *fixed* is compiled into the
original, and a define is Their Finest Hour's value in `common/defines.lua`'s `weather` block.

## 1. Where a province's temperature starts, and its season

**The base.** `map/climate.bmp`'s palette **index** - not its colour - under the province's unit point (`positions.txt`'s
`unit`, a sea zone's `text_position`, else its bounding box's centre), and the temperature of its terrain in
`terrain.txt`:

    base = (index - 100) x 0.150 + terrain.temperature                *fixed*: 100 and 0.150

The terrain is the one the map gives the province.

**Latitude** is how far north of the map's middle the province's bounding-box centre is, in thousandths of the way to
the top: `max(y - height/2, 0) x 1000 / (height/2)`. **Everything south of the equator is nought** - the original's own
clamp - and so has no season.

**An enhanced game's choice `southern_seasons`**: latitude is the distance from the map's middle **either
way**, `|y - height/2| x 1000 / (height/2)`, wherever a season, a temperature or a day's length asks for it
(`CDaylight.Latitude`). So a province south of the middle and more than 250 from it takes the table's own **south**
column below, the north's half a year on, which the original's clamp keeps it from ever reaching; winter there is
colder past 650 and 950 as in the north; and its days lengthen and shorten by the month, six months on as the night
already turned them. Nothing north of the middle changes. The "equator" is the map's middle row, whatever the map shows
there [exe]. BlackICE starts with this fix under its `without`, by the user's word: it brings winter to the
whole south, and the mod is to look at it first.

**The equator under `southern_seasons`** [defines: `OPENHOI_EQUATOR`, `weather`; an enhanced game alone]: the row of the
map, counted from the bottom as the unit points are, that divides the north's year along the curve (section 1a) from
the south's: a province whose unit point is at or above it rides the north's, one below it the south's. Without it the
map's middle row divides them. On BlackICE's map the middle runs at about 15 degrees north, so West Africa, Central
America, the north of South America, India's south and South-East Asia had the south's year - their rains in January -
until the mod put the define at the equator's row, 806 (the row the provinces' unit points cross it at, fitted to
their real latitudes: 20 of the 1,598 provinces within 12 degrees of it land on the other side). Only the curve heeds
it: a season of the original's table and a day's length still go by the middle.

**The season**, 1 to 5, made again at the start of every province's day (so the midnight hour still has the day before's):

- latitude 250 or less: **3**, all year;
- otherwise winter's width `L = (latitude - 250) x 1000 / 750 x 183 / 1000` days, summer's `X = 183 - L`, and with
  `d` = the day of the year (1 January is 0) less `L / 2`:

| d | band | north | south |
| --- | --- | --- | --- |
| 0 or less | F | 5, winter | 3 |
| 1 to 45 | A | 1, late winter | 4 |
| 46 to 91 | B | 2, spring | 4 |
| 92 to 91 + X | C | 3, summer | 5 |
| 92 + X to 136 + X | D | 4, autumn | 1 |
| 137 + X to 182 + X | E | 4, late autumn | 2 |
| over 182 + X | F | 5 | 3 |

"North" is a unit point in the map's northern half. At the top of the map winter is half the year and there is no
summer; just above 250, the reverse.

**Night** is the province's own hour, by how far east it is, outside six to eighteen widened or narrowed by the month and
its latitude (`landcombat.md`, section 4, as built before): made again for each province as its weather is.

## 1a. An enhanced game's year as a curve: the climates and `smooth_seasons`

Ours, not the original's: an enhanced game may draw a province's temperature along a curve over the year instead of
the five seasons' steps, and a mod may give each climate its own summer and winter. **The season number is untouched**
- fronts, the frost and the step of section 2 still read it; only the target of section 2 changes. Everything is made
from the map, the mod's files and the date, so nothing is added to a save and a loaded game plays on as it would have.

**The curve** (`CSeasonCurve`) is how cold a day is in its year, in thousandths: 1000 on 15 January (day 14 of the
year, counted from nought), 0 on 15 July (day 195), and between them a smoothstep, `3t² - 2t³` of the way along each
half - 181 days warming, 184 cooling - so that the temperature turns gently at both ends and moves fastest in April
and October, never more than 0.9 % of the year's swing from one day to the next. Whole numbers throughout. In the
**south** of the map (a unit point below its middle row) the curve is the middle of the year, 500, all year round, as
the original keeps the south in one season; under the choice `southern_seasons` it is the north's turned over, coldest
on 15 July. **The night's fall** goes along it from the summer's 2 degrees to the winter's 5: `2 + 3 x cold`.

**The climates** [mod: `map/openhoi_climates.txt`]: a block a climate, under a name of the mod's, with the palette index
of `climate.bmp` it is painted with and the mean of its day and of its night at its warmest and its coldest time:

    subarctic = { index = 22 summer_day = 17.0 summer_night = 11.5 winter_day = -16.5 winter_night = -19.0 }

A season may give one figure instead, `summer = 14.5`, the mean of the two, read as a day half the original's night
fall above it and a night as far below - 1 degree either side in summer, 2.5 in winter. A province whose unit point
stands on an index the file names takes, by day, `day = summer_day + (winter_day - summer_day) x cold`, and by night
the same of the night's figures - so the night's fall is the climate's own, a desert's large and a coast's small.
**The original's base, its terrain's `temperature` and its season's term play no part**: the figures are the place's
own, its height and its coast already in them. The curve runs wherever the province is north of the map's middle, also
at a latitude of 250 or less, where the original has no season, because the file's figures say how much the year
turns there. An index the file does not name keeps the original's rule. The file is read in an enhanced game alone,
whether or not `smooth_seasons` is chosen; a key not among `index`, `summer`, `summer_day`, `summer_night`, `winter`,
`winter_day` and `winter_night`, an index outside 0 to 255 or given twice (the first is kept), a figure that is no
number, a climate with no index and a season given both ways, in part or not at all are reported
(`CClimateSeasonReader`). Which hours are night is the original's own (`CDaylight.IsNight`).

**A year that is not the same both ways** [mod: `map/openhoi_climates.txt`, `map/openhoi_weather_regions.txt`]: beside
its summer and winter a climate or a region may give its day's and its night's temperature for mid-spring and
mid-autumn, `autumn_day = 27 autumn_night = 16`, and for the middle of any month, `oct_day = 29 nov_night = 14`, by the
months' first three letters; the year is then drawn through them as a weather figure's is (below), straight from the
middle of each month that has a figure to the next, January's the winter's and July's the summer's where they give
none. The curve alone turns as fast into the autumn as out of the spring, so October comes out as cold as April; a
coast the sea keeps warm into the autumn - Libya's and Egypt's run 3 to 4 degrees warmer in October than the curve
puts them (*measured*, GHCN stations 1936-1950 beside BlackICE's game) - needs its own. A region's figures stand in the
place of all of its climate's; a region that gives none takes its climate's, drawn about the region's own summer and
winter. **Where a climate in the blend's reach gives them**, the blend is made of the middle of every month - each
climate's figure there, weighed as the four are - and the year is drawn straight between them; elsewhere the blend
and the curve are as they were, to the thousandth. Made from the files at load, never kept in a save.

**`smooth_seasons`** [mod: `common/openhoi_enhanced.txt`, `with`], for a province the file does not name: by day, the
original's base and `5 + (winter - 5) x cold`, the winter's term the original's season 5 - `-4`, `-8` over a latitude
of 650, `-10` over 950 - and at night the night's fall less. At a latitude of 250 or less, where the original has no
season, it is the original's summer all year, `+5` and `-2` at night.

**How fast a climate is followed** [defines: `OPENHOI_CLIMATE_CATCH_UP`, `weather`]: where the define is above nought,
a province the file names goes that share of the way from its temperature to its target each hour, cut toward nought,
in place of section 2's step - which, outside season 3, moves 0.15 of a degree an hour within 5 degrees of the target
at Their Finest Hour's and BlackICE's speeds, and so shows only part of a night. A share of a third reaches nine
tenths of a change in six hours, and never overshoots. Nought, or no define, keeps section 2's step.

What stays, for both: section 2's wind chill, where the season is 5 and the day's target below -3 on wholly frozen
ground; then the cloud's chill and the rain's 4 degrees, as before.

**A climate's weather** [mod: `map/openhoi_climates.txt`]: beside its temperatures a climate may give three figures
of its weather, each optional and each for the whole year - `humidity = 0.3` - or as a summer's and a winter's -
`summer_humidity = 0.3 winter_humidity = 0.1` - drawn along the same curve as its temperatures, so that in the south,
without `southern_seasons`, it is the mean of the two all year. Beside a summer's and a winter's, or the year's, a
figure may give a mid-spring's and a mid-autumn's - `spring_humidity = 0.1 autumn_humidity = 0.2` - and the year is then
drawn through it: from the summer's figure to the spring's or the autumn's along the first half of the curve's way, and
on to the winter's along the second, the spring's in the half of the year that warms - 15 January to 15 July in the
north, the other half in the south under `southern_seasons` - and the autumn's in the half that cools; without one,
that half is drawn between summer and winter as before, and in the south without `southern_seasons` neither counts.
Without them a season between is the mean of the two, and Russia's spring and autumn, whose real rain falls in an
eighth of their hours against a sixth in summer and winter, rained in a third; and the Amazon's April, as wet as its
January in truth, was half way to its dry July. Spring or autumn with neither a summer and winter nor the year's figure
is reported and left out. A figure may also be given for the middle of any month by the month's first three letters -
`may_humidity = 0.1` - and where one is, the year is drawn straight, day by day, from the middle of each month that
has a figure to the next, round the year, January's taking the winter's figure, April's the spring's, July's the
summer's and October's the autumn's where the month gives none, and the curve is not used for that figure. In the south
under `southern_seasons` the months are the north's, its year half a year on: its July's figure is a southern
January's. Months alone stand where January and July are among them; otherwise they go with the year's figure or a
summer and winter, as spring and autumn do. Without them every month between the four is wherever the curve puts it:
BlackICE's Australia, fitted in January, April, July and October, rained in 28% of March's hours against a real 16 and
in 21% of November's against 8; nudged month by month it is at 21 and 13, its land's rain over the year 2.1 points from
the record in place of 2.6, though its sky is some ten points clearer than the record from April to December, as dry
air under this rain bar cannot be both cloudy and rainless (`CClimateFigure`):

- `humidity`, on land: how fast the province gathers humidity of its own, in section 2's step 2 in the place of its
  terrain's `humidity` - `cap = humidity x 5`. Most terrains have none, so in the original land gathers humidity only
  from a front; a negative figure dries the land as a desert's `-50` does.
- `precipitation`, on land: in step 3's bar for cloud, `50 - precipitation - 30`, in the place of its terrain's.
- `sea_precipitation`, at sea: in step 3's bar for cloud, `50 - sea_precipitation`, in the place of the sea terrain's
  `precipitation`. Most sea terrains have none, so the sea's bar is 50 and a warm sea, whose wetness is its humidity
  over a tenth of its temperature, seldom gathers cloud: BlackICE's oceans were overcast a quarter of the time against
  two thirds in truth.
- `front_wind`, on land and at sea: the share of the wind a passing front hands the province (section 3) that it
  takes; without it, all. BlackICE's tropics blew at twice their real 7 to 9 km/h, from fronts born in tropical
  low-pressure zones whose real lows are weak.
- `front_humidity`, on land: the share of a passing front's moisture the province takes (section 3), in the place of
  the defines' `OPENHOI_FRONT_LAND_HUMIDITY` and `OPENHOI_FRONT_ARID_HUMIDITY`, held to nought and one. A front's rain
  falls wherever it reaches land wetter than a quarter overcast, however dry the climate: Siberia's winter, which snows
  in a sixteenth of its hours in truth, snowed in more than a quarter at the driest figures a climate could give, and
  the southern dry seasons of Mozambique and northern Australia rained in a fifth to a third against a twentieth.
- `wind`, on land and at sea: away from a front, the wind goes a quarter of the way back to this figure each hour,
  `wind + (figure - wind) x 250 / 1000`, in place of step 1's `wind x 750 / 1000`, which dies away to nought.
  `sea_wind` is the same for the climate's sea zones, where it differs from its land's; without it they take `wind`.
  And the wind chill of section 2's target in winter counts only the wind above the province's own figure,
  `0.125 x max(wind - figure, 0)`, since the climate's temperatures were read with its usual wind blowing.

A sea zone's humidity stays the original's, its cap a fixed 5, and its bar for cloud its terrain's unless the climate
gives `sea_precipitation`. The terrain's own
keys still count for anything else that reads them - a terrain with any `humidity` is humid ground for the heat's
`jungle_effects` (`landcombat.md`). A figure given both ways, or by one season only, is reported and left out; the
climate is kept (`CClimateSeasonReader`).

**A climate's target keeps none of the original's chills but the wind's** [exe; an enhanced game alone]: a climate's
figures are the real means, frozen and snowy days among them, so a province pulled toward one takes off neither the
winter chill's fixed 5 nor section 2's 4 where anything falls under 3 degrees; only the wind above its own, above.
Measured over BlackICE's map, the two took 2 degrees too many off Europe's January once its frozen land snowed.

**Weather regions** [mod: `map/openhoi_weather_regions.txt`; an enhanced game alone]: a block a region, under a name of
the mod's, with the provinces it holds and any of a climate's weather figures - `russia_plain = { provinces = { 241 242 }
summer_humidity = 0.3 winter_humidity = 1 precipitation = 0 }` - which its provinces take in the place of their
climate's, keeping any figure the region does not give (`CWeatherRegionReader`). A region may give a season's
temperatures too, as a climate does - `winter_day = -2 winter_night = -9` - and its provinces keep the climate's where
it gives none; a season given only in part is reported and the climate's kept. The regions may hold sea zones. The climates
group the map by temperature, and `climate.bmp`'s 256 palette places bound them; a region groups provinces by their
rain without a place of the palette. A province that is not on the map, has no climate of the mod's or is in a region
already is reported and passed over; the first region keeps it. BlackICE's regions are the land provinces of each
climate in Russia, Britain, France, Iberia, Siberia, northern Australia, East Africa and Madagascar, the Pacific
Northwest, northern Canada, West Africa and India, whose rain differed from the rest of their climates': Russia had rain in a
third of its spring and autumn hours against an eighth in truth, and western Europe in a twentieth of them against a
fifth, because one figure was a compromise between them and the climate's provinces elsewhere. Its `_snow` regions
give the Cascades and the Oregon plateau colder winters than their climates' means - provinces under snow or frozen
ground through the real January that the game kept thawed a month in three - and one region holds the Caribbean's sea
zones, whose trade winds blew at 20 km/h against a real 27 under their wider climate's figure.

**The cloud the sea holds before it rains** [defines: `OPENHOI_SEA_RAIN_BAR`, `weather`; an enhanced game alone]: step
4's bar at sea, under a front or not, in the place of the original's 0.500: the sky over the sea holds that much cloud
dry and rains `2 x (cloud - bar)` above it. Nought, or no define, keeps the original's. A climate's or a region's
`sea_rain_bar` [mod: `map/openhoi_climates.txt`], by season as its other figures are, takes the define's place for its
sea zones: a cold sea's sky stays overcast for days without raining, as a warm one's does not - BlackICE's Arctic and
North Pacific rained in a third of January's hours under one bar for every sea, against a twentieth in truth.
A climate's or a region's `rain_bar` [mod: `map/openhoi_climates.txt`] does the same for its land away from a front,
in the place of `OPENHOI_LAND_RAIN_BAR`; under a front the bar stays 0.250. Cloud is held to its range only at the
end of the hour, so it stands at 1.200 when it rains off a full sky, and a bar of 1 still lets 0.400 fall: a bar
above 1.2 keeps land dry away from fronts, its sky as overcast as the air makes it. BlackICE's northern India, whose
moisture comes from passing fronts, rained in 12% of January's hours against a real 4 and was clear where the real was
a quarter overcast; with a bar of 1.25 from November to May and half the front's moisture, it rains in 5% under 25%
cloud.

**How the sea's sky clears and its rain dries the air** [mod: `map/openhoi_climates.txt` and
`map/openhoi_weather_regions.txt`, `sea_clearing` and `sea_rain_drying`; an enhanced game alone]: at sea, the 0.050 of
cloud step 3 takes in an hour of dry air is multiplied by the first, and the humidity step 4's rain burns off away from
a front by the second, for the year or by season and month; none, or 1, keeps the original's. With the bars alone every
wet hour both clouds the sea over and, once the bar is reached, rains, so a sea as overcast as the real one rains too
often: a slower clearing keeps it overcast between the rains, and rain that takes more of the moisture ends sooner.

**How hard it rains** [mod: `map/openhoi_climates.txt` and `map/openhoi_weather_regions.txt`, `rain_strength`; an
enhanced game alone]: on land and above nought degrees, step 4's rain is multiplied by it after the cloud and the
humidity it burns off are worked out, for the year or by season and month as the other figures are; none, or 1, changes
nothing. What falls is then more or less while the hours of rain and cloud stay as they were. The rain's strength is
otherwise the cloud over the bar alone, so a land whose bar is high enough to hold its real cloud dry can only drizzle,
and drizzle makes no mud: section 2 asks for more than 0.500. A strength under 1 also takes the lightest rain below what
counts as rain at all, and one over 1 weighs on everything else that reads the rain over land: aircraft's figures and
section 5's effects. BlackICE's Russia, given its real hours of rain, had mud in 1% of June's hours against a real 19.

**Cold air lets less fall** [defines: `OPENHOI_COLD_PRECIPITATION_HALF`, `weather`; an enhanced game alone]: below
nought, step 4's `2 x (cloud - bar)` is halved for each whole step of the define's degrees under nought, and between
two halvings drawn along the straight line from one to the next - at 10, a half at -10, a quarter at -20. Less falls,
so less of the cloud is burnt off by it, the sky stays overcast longer, and an hour's fall more often stays under the
pictures' snow limit and section 2's frost and mud bars. Air at -20 holds about a quarter of the water it holds at
nought, and the original lets the same cloud fall alike at any temperature: Siberia's January snowed in 18% of its
hours against a real 6 at the driest figures its climates could give and keep their cloud. Nought, or no define,
keeps the original's (`CProvinceWeather.ColdShare`). BlackICE's 7 brought Siberia's January snow to 7% of its hours
and northern Canada's January cloud from 52 to 75, against a real 6 and 71, western Europe's winter unchanged.

**The cloud land holds away from a front** [defines: `OPENHOI_LAND_RAIN_BAR`, `weather`; an enhanced game alone]: the
bar of step 4 on land with no front over it, in the place of the original's nought. Under the original's, any cloud
on land with no front rains at once, `2 x cloud`, and the rain burns the cloud off, so land is overcast only where it
rains; with a bar the sky holds that much cloud dry and rains `2 x (cloud - bar)` only above it. Under a front the bar
stays 0.250, and at sea 0.500. Nought, or no define, keeps the original's.

**The least warmth land gathers by** [defines: `OPENHOI_LAND_LEAST_WARMTH`, `weather`; an enhanced game alone]: step 2's
`t` on land is `max(temperature, this)` in the place of `max(temperature, 0)`. Under the original's, land at nought
degrees or below gathers no humidity, and with none step 3 gathers no cloud and step 4 rains nothing, so a winter's
frozen land is clear for weeks on end and snow, which falls only from rain under -5, is all but never seen on it.
The sea's `+ 10` is untouched. Nought, a negative figure, or no define keeps the original's.

**Climates blended across their borders** [defines: `OPENHOI_CLIMATE_BLEND`, `weather`; an enhanced game alone]: the
reach, in pixels of the map. Each province of the mod's climates is given, for its four temperatures, the average of
those of every province of the climates whose centre (the middle of its box on the map) lies within the reach of its
own, itself among them, each weighed by `reach² - distance²`, the map going on across its left and right edges;
rounded half away from nought. It is worked out once when the game is loaded, from the map and the climates alone,
and is never in a save, so a loaded game has the same. A climate is a group of provinces with one set of figures, so
without it two climates meet in a step of their whole difference from one province to the next. Humidity, cloud and
wind are not blended. Nought, or no define, keeps each province to its own climate's.

**Thaw mud only when it thaws** [defines: `OPENHOI_THAW_MUD_ABOVE`, `weather`; an enhanced game alone]: in step 5,
frozen ground gathers mud, rain or not, where the temperature is above this, in the place of the original's -5 or
warmer. Measured over BlackICE's map at 0, it takes a quarter off central Europe's March mud and a third off the
eastern United States', and leaves European Russia's spring mud as it was; a mild winter's mud is mostly its rain's.
No define keeps the original's.

**Mud from rain capped, and cool ground drying** [defines: `OPENHOI_MUD_RAIN_GAIN_CAP` and `OPENHOI_MUD_DRYING_COOL`,
`weather`; an enhanced game alone]: in step 5, an hour whose mud comes from rain over 0.500, and not from thawing
ground, gains at most the cap in the place of `(1 - infrastructure) x 0.05`; and a dry hour above nought and up to 15
degrees dries the second figure more. Under the original's, an hour of heavy rain makes as much mud on land without
roads as three weeks of cool weather dries, so a mild, wet winter - South China's, France's, Korea's - is muddy for
months. Measured over BlackICE's map at 0.02 and 0.002: South China's winter muddy in 25-49% of hours against 54-78,
France's in 33-47 against 45-61, European Russia's spring mud five weeks against seven and its autumn's two against
three - the record's four to six and four - and the monsoon lands' summer mud 2-13%. Neither is a cure alone: the cap
by itself at 0.01 left the monsoon no mud at all, and the drying by itself left South China's winter as it was.
Nought, or no define, keeps the original's.

**How fast warm ground dries** [defines: `OPENHOI_MUD_DRYING_WARM`, `weather`; an enhanced game alone]: in step 5, an
hour over 15 degrees takes this off the mud, wet or dry, in the place of the original's 0.005, which with the cap above
is a quarter of what an hour of the heaviest rain makes: the monsoon's mud dried as it fell. Measured over BlackICE's
map as it was, twelve years against ERA5's top 7 cm of soil of 1940 to 1950, one day in four - muddy where unfrozen and wetter than its soil type's field capacity - in weeks a year at 0.005, at 0.003, at 0.002 with
the cool drying at 0.001, and in the record: Burma and Indochina 10.2, 18.7, 24.5 and 21.0, South China 8.3, 14.9, 21.2
and 22.6, the Amazon 14.4, 22.6, 28.9 and 26.7, India 6.8, 12.2, 15.7 and 11.2, European Russia 6.6, 6.8, 8.4 and 8.7.
Indonesia and Malaya, too muddy already at 31, came to 44 against 22.6, from raining too often. BlackICE has 0.002 and
0.001, with its regions' rain fitted beside them. No define keeps the original's.

**Mud through light frost** [defines: `OPENHOI_FROZEN_GROUND_AT`, `weather`; an enhanced game alone]: mud slows a land
unit (`movement.md`) and taxes supply (`supply.md`) unless the ground is frozen to at least this share, in the place of
the original's any frost at all; and the province view's ground shows frozen only from it, so the icon says what the
mud does. Under the original's, a night's frost that leaves a trace of frozen ground cancels the province's mud until
it thaws, so an autumn's mud is over at the first cold night. Measured over BlackICE's map at 0.5, with the cap and
the cool drying above: European Russia's autumn mud is three weeks and a third against two, and its spring's six and
a half against five, against the record's four and four to six. No define keeps the original's.

**Roads that soften mud, not stop it** [defines: `OPENHOI_MUD_ROADS_FROM`, `weather`; an enhanced game alone]: in step
5, the infrastructure mud is made and dried by is held at this, so roads above it make no less mud and dry it no faster
than roads of this level; and mud's toll on a land unit's speed (`movement.md`) and on a load of supplies (`supply.md`)
is cut by `(infrastructure - this) / (1 - this)`, held between nought and all of it - the province's infrastructure as
supply has it, its damage counted, the province the unit stands in and the one the load arrives in. Each toll is
worked out as before and then times `1000 - relief`, in thousandths, cut. Under the original's, roads of ten levels keep
a province free of rain's mud, and in a mod with `OPENHOI_MUD_RAIN_GAIN_CAP` roads change rain's mud only above six
levels and its drying only above four, so the mud the map shows is the roads' as much as the weather's: Britain, at
5.8 levels on average in BlackICE, muddy in 26% of February against the soil record's 52. Where roads stand at or
under the define, the mud and its toll are the original's to the thousandth, so with 0.4 European Russia, at 2.9
levels on average, is as it was. What the game holds is the mud as the weather makes it; nothing new is saved, and
the relief is read again from the roads each time. Measured over BlackICE's map at 0.4, forty-five years against the
soil record of 1940 to 1950 above (muddy: mud at 0.3 or more on ground under half frozen). With its regions' rain as it
was fitted under the original's roads, well-roaded land came out too wet in spring and autumn, its rain fitted with
roads drying it: the Low Countries and northern Germany muddy in 87% of April's hours against 41, the gap over all land
6.1 points a month against 2.9. BlackICE's regions have their `rain_strength` refitted month by month for it, wherever
the rule had moved a month by more than 3 points away from the record; how often it rains is as before, 17.0% of land
hours against 17.1. Before and after, in weeks a year, against the record: Britain 8.2 and 14.2 against 18.5, its
February 26 and 50% against 52; the Low Countries and northern Germany 10.9 and 18.6 against 15.4; France 12.6 and 13.7
against 13.8; Poland 9.9 and 11.5 against 13.2; the American Midwest 10.5 and 13.6 against 16.8; European Russia 11.4 and
12.0 against 11.2; and the gap over all land 2.9 points a month and 3.6. The toll a march pays over a year, the mean mud
after the relief, is less on good roads: the Low Countries and northern Germany 0.221 and 0.160, France 0.244 and
0.166, Britain 0.160 and 0.131, European Russia 0.234 and 0.232. Drying cool ground faster everywhere in the place of
the refit does not mend the spring: `OPENHOI_MUD_DRYING_COOL` at 0.003 in the place of 0.001 brings northern Germany
near the record, but Britain's February to 23% and European Russia's May from 43% to 8. No define, a negative one, or one
of 1 or more, keeps the original's.

**Frost that holds through a mild afternoon** [defines: `OPENHOI_THAW_ABOVE`, `OPENHOI_THAW_PER_DEGREE` and
`OPENHOI_DRY_FROST_PER_DEGREE`, `weather`; an enhanced game alone]: in step 5, frozen land thaws only above the first,
in the place of the original's nought, and loses the second for each degree above it in the place of `HOURLYTHAW`
whatever the warmth; and with no snow falling to freeze it, land below nought gains the third for each degree of cold,
up to all of it, in the place of the original's creep to a quarter under -2 and a half under -10. Under the original's,
any hour above nought takes `HOURLYTHAW` off the frost, so an afternoon at +1 undoes what a night's cold made, and the
Alps, at -3 in January, are frozen in under a fifth of their hours. Measured over BlackICE's map at 2, 0.004 and 0.002,
against ERA5's top 7 cm of soil below nought or snow on the ground (the winters of 1941, 1943, 1945 and 1949): the
Alps frozen in 71, 100, 99 and 29% of the hours of December to March against 80, 95, 90 and 76; the Carpathians 98,
100, 100 and 60 against 58, 88, 75 and 52; the Balkans 47, 100, 85 and 11 against 49, 80, 61 and 38; Germany and
Poland 80, 96, 93 and 43 against 41, 78, 50 and 29; the American Midwest 77, 95, 94 and 38 against 60, 81, 76 and 46;
and the gap over every province north of 25 degrees 14 points against 17 under the original's. European Russia's
spring mud is four weeks against five and a half, and its autumn's three as before. A slower thaw, 0.002 with 0.003
of dry frost, keeps March's frost nearer the record - the Alps at 55% - but leaves Russia's spring mud at three and a
half weeks; a faster, 0.008, gives it nearly five and thaws the mountains by March. Where a province's climate is milder
than its mountains - the Pyrenees, the Anatolian plateau, Japan's - its land does not freeze whatever the rule, since
its temperatures are those of the whole province, blended with its neighbours'. No define, or nought for the
last two, keeps the original's.

**Years that differ** [defines: `OPENHOI_YEAR_WARMTH`, `OPENHOI_YEAR_WETNESS` and `OPENHOI_YEAR_CELL`, `weather`; an
enhanced game alone]: the map is cut into cells of the third's size in pixels, and for each cell, each 1 January and
each of two streams a figure between -1 and 1 is drawn - the mean of three even draws, so the middle is likelier -
out of a hash of the game's seed, the stream, the cell and the year (`CYearAnomaly`). A province's figure that hour is
blended between the four cells' corners about it, the map wrapping east to west, and between this year's draw and the
next's along the day of the year. The warmth stream times the first define is added to the day's target of every
province of the climates; their land's humidity figure, where the climate gives one, moves by its own size times the
second define times the wetness stream - a share of itself, so that a dry climate's year never turns to a desert's, as
a figure added outright did: BlackICE's western Europe, at 0.1 in winter, ran as a desert in half its years at 0.8. Nothing is drawn from the game's generator and nothing is saved: the seed is in the save already, so a loaded
game, a replay and a machine following another's have the same years. Without it every year is its climates' mean
year: Europe's January frozen in 58% of its hours every year within a third of a point, against a real spread of 13.
Measured over BlackICE's map at 4, a share of 0.5 and 600, fifteen years from 1936, with no spells: the year-to-year
spread of January cloud is 1.4 points over Europe against a real 5.2, of North America's January rain 1.0 against 3.0,
of France's 2.9, of East Asia's frozen ground 3.7 against 4.1, and of Europe's 2.7 against the four real winters'
12.8, of which 1941 is most. The share keeps a dry climate's years apart less than the figure added outright did, which
is why the spreads fell; the spells below bring them up. Nought, or no
define, for the first two keeps every year alike.

**All of a climate's figures hold for a day**, so they are worked out once a day and kept (`CClimateDays`;
`docs/performance.md`, section 66). A figure that is to change within the day may not be put among them.

**Spells, and what wetness moves** [defines: `OPENHOI_SPELL_WARMTH`, `OPENHOI_SPELL_WETNESS`, `OPENHOI_SPELL_DAYS` and
`OPENHOI_WETNESS_CLOUD`, `weather`; an enhanced game alone]: two more streams are drawn over the same cells as the
year's, but for each period of the third define's days counted from the start of the calendar in place of each year,
and blended between one period's draw and the next's along the days of the period. The spell's warmth times the first
define is added to the target beside the year's; the spell's wetness times the second is added to the year's wetness
share, and the sum is what moves the land's humidity figure. That share also moves two things the year's wetness alone
did not: the share of a front's moisture a land province of the climates is handed (section 3, and *Fronts that dry
over land* below) grows by the share of itself, never below nought; and the climate's precipitation figure, the bar
cloud has to clear over land, falls by the fourth define times the share, so that a wet spell clouds over sooner and a
dry one stays clear. Like the year's, nothing is saved: the draws come from the seed. Nought, or no define, adds none.
Measured over BlackICE's map with the year's 6 degrees and a share of 0.5, spells of 5 degrees and 0.6 every 42 days,
and 8 for the cloud, fifteen years from 1936 against ERA5's 1940-1950, in boxes of ten degrees over the land in
January, April, July and October: the spread of a month's rain hours from year to year is 0.70 of the real (0.38 with
the year's alone), of its cloud 0.72 (0.30), and the long-run means move by under half a point. Europe's January
cloud spreads 3.1 points against 5.2, North America's January rain 2.7 against 3.0. Western Europe still moves about
half as much as it did, and India, South-East Asia and Australia up to twice as much. 20 for the cloud brought the
boxes to the real spread, but a wet year tipped Russia's overcast January into snow at once - 37% of its hours in one
year against a mean of 13 - which 8 does not.

**A climate's swing** [mod: `map/openhoi_climates.txt` and `map/openhoi_weather_regions.txt`, `swing`; an enhanced
game alone]: a climate or a region may give `swing = 2.5`, for the year or by season or month as its other figures, and
the warmth and the wetness its provinces take from the years and spells (both above) are that many times the defines',
never below nought, the wetness still within a whole share either way. Without it, the defines' alone. The real swing
from year to year is not the same everywhere - Western Europe's January rain moves by 5 points between years, the
Amazon's July by under 2 - while the defines are one figure for the map. BlackICE gives the climates and regions lying mostly in
western Europe 2.5, East Asia 1.4, Russia and Siberia 1.2, southern South America 1.5, Canada 0.85, West Africa 0.7,
Australia 0.65, the Amazon and North Africa 0.6, and every region of sea zones 0.5 - at the climates' own the seas' rain
spread 1.7 times the real from year to year and their cloud 1.9 times, and at 0.5 they spread 1.1 and 0.95 times; measured over twelve years, the median of each region's spread of
rain and cloud over the real's, January, April, July and October, came from 0.44 to 0.96 for western Europe and from
1.5 to 1.1 or 1.2 for Australia, the Amazon and North Africa, every land region now between 0.87 and 1.19. Western
Europe rains about a point more often over the year for it, a stronger swing letting more fall in its wet years than
it holds back in its dry ones.

**The warmth's own swing** [mod: the same two files, `warmth_swing`; an enhanced game alone]: a climate or a region may
give its warmth a swing apart from its wetness's, by season or month as well, and `swing` is then the wetness's alone.
Without it, `swing` is both; a region that gives a `swing` and no `warmth_swing` takes its own `swing` for both,
whatever its climate gives. A maritime climate's rain differs much from year to year and its warmth little: at 2.5 for
both, Britain's and France's rain spread about as far as ERA5's of 1940-1950, and their months' mean temperatures 2.5
to 3.6 times as far as the GHCN stations' of 1936-1950. BlackICE gives them 1.3 for the winter, 0.85 the spring, 0.95
the summer and 0.7 the autumn, and Britain a `swing` of 1.8.

**Harder winters** [defines: `OPENHOI_WINTER_WARMTH`, `weather`; an enhanced game alone]: the warmth a province of the
climates takes from its year and spell (both above), after its climate's `swing`, grows by itself times the degrees its
day's figure stands under its climate's summer day, over the define - so at 20, a day 20 degrees under its summer swings
twice as far, one 40 under three times, and a summer's day as before. Its wetness is untouched. The real years differ
far more in winter than in summer and on a continent than in the tropics - a January's mean high over the stations of
1936-1950 north of 50 degrees spreads 4.0 degrees from year to year, a July's 1.6, the tropics' about 1.2 - where the
defines are one figure for the year; and a climate's `swing`, which moves the wetness with the warmth, was fitted to the
rain and the cloud. Measured over BlackICE's map at 20, forty-five years on nine seeds, against the GHCN stations below
800 metres at their nearest land province: January's spread north of 50 degrees came from 0.34 of the real to 0.89,
between 23 and 50 from 0.52 to 1.09, July's there stayed at 0.74 and 1.08, and the land's rain and cloud went from 0.78
and 0.72 to 0.81 and 0.78. The months' means hold within half a degree. Nought, or no define,
swings every day alike.

**Winters and summers of the century** [defines: `OPENHOI_EXTREME_SEASON_CHANCE`, `OPENHOI_HARD_WINTER`,
`OPENHOI_HOT_SUMMER` and `OPENHOI_EXTREME_SEASON_CELL`, `weather`; an enhanced game alone]: each winter, and each summer
apart from it, is rolled for over cells of the fourth's size in pixels, and strikes a cell by the first's share
(`CExtremeSeasons`). A winter that strikes is colder by the second's degrees and a summer hotter by the third's, in the
warmth that the year and the spell add to: so the climate's `warmth_swing`, or its `swing`, and the harder winters above
take it as they take theirs, and a continent's winter is struck harder than a coast's. Every winter and summer is moved
back by the chance's share of the same degrees, so that the climate's long-run mean stays. The season sets in as the day
stands past 0.65 of the way to the year's coldest or its hottest, holds in whole past 0.85, about six weeks either side
of the middle of January or July, and leaves as it came; a winter is one across the new year. The cells wrap east to
west, their borders are blended over a fifth of a cell, and the lattice is laid anew for every season, so that no place
stands always on a border. Like the years it comes from the game's seed and the date: nothing is saved, and nothing is
drawn from the game's generator. It moves no wetness. A south without seasons has none. Nought, or no define, for the
first or the last has none. Measured over BlackICE's map at a chance of 0.2, 3.5 degrees, 2.5 and 900, with the year's
warmth at 4.5 in place of 6 to leave them room, forty-five years on nine seeds: a January that is struck is 6.8 degrees
colder than the others in Germany and Poland and 8.9 round Moscow, a July 2.9 and 3.7 hotter; January's spread from year
to year is 4.3 degrees against the stations' 4.1 of 1936-1950 in the first and 4.9 against 4.9 in the second, but 3.4
against 2.3 in England; and the land's rain, cloud and mud keep their means.

**Fronts that dry over land** [defines: `OPENHOI_FRONT_LAND_HUMIDITY`, `weather`; an enhanced game alone]: a front
stepping into a land province hands it this share of the humidity it would have handed it (section 3), in the place
of the original's all of it; what it keeps for itself, and what it hands the sea, are untouched. Under the original's
a front born on a coast carries the ocean's humidity unchanged across a continent, so under it a desert or a high
plateau rains as often as the coast it came from, whatever its climate's figures. Clamped to 0 to 1; 1, or no define,
keeps the original's. Measured over BlackICE's map at 0.8, with its dry climates refitted: the land's
rain worldwide moves by a point, and northern Mexico rains in 24, 18, 10 and 10% of hours in January, April, July and
October against 36, 27, 8 and 17 before - a real 7, 4, 13 and 9 - while Tibet, the Taklamakan and the Great Basin,
reached by fronts still all but saturated, keep two to five times their real winter rain.

**Fronts that dry over arid land** [defines: `OPENHOI_FRONT_ARID_HUMIDITY`, `weather`; an enhanced game alone]: the
share in the place of `OPENHOI_FRONT_LAND_HUMIDITY`'s, or of all of it, for a land province whose climate gives a
humidity below nought that hour, along its curve - so a plateau dry in winter and wet in its monsoon summer is dried
only in the months its humidity is below nought. Clamped to 0 to 1; no define keeps the land share. Measured over BlackICE's map at 0.3, the climates of Tibet, the US
Southwest, northern Mexico, India and inland Australia refitted with it and their rain weighed five times their
cloud, and the Tibetan plateau given climates of its own: the share of hours with rain in January, April, July and
October is 11, 21, 33 and 20% in Tibet against a real 4, 11, 39 and 16; 7, 7, 5 and 5 in the US Southwest against 7,
4, 4 and 4; 9, 9, 11 and 4 in northern Mexico against 7, 4, 13 and 9; 7, 11, 36 and 10 in India against 4, 5, 42 and
16; and 0-4% in the Sahara, Iran and the Taklamakan against 0-7. Europe's and Russia's rain and mud are as they were.
The land's mean cloud falls by about five points, to 52, 56, 46 and 55% against a real 63, 57, 51 and 58. Refitting
every climate with it, rain and cloud weighed as before, undid most of this: the fit buys back the cloud that dry
fronts take away with humidity, and with it the rain.

**Measured**, by running this weather alone over BlackICE's map (the mod's figures and its own start, every hour of
1936): with its climates' figures, `OPENHOI_LAND_RAIN_BAR = 0.9`, `OPENHOI_LAND_LEAST_WARMTH = 3`,
`OPENHOI_CLIMATE_BLEND = 100`, mud drying 0.002 faster for each degree over 15 (a define since taken out for `OPENHOI_MUD_DRYING_WARM`), its low pressure zones bearing fronts in winter
too and `CLOUDCOVERAGETEMPERATUREDROP = 0`, land rains in 18, 23, 14 and 21% of hours in January, April, July and
October - real 1936-1950: 15, 15, 16 and 15% (ERA5 for 1940-1950, with 1936-1939 from the 20th Century Reanalysis) -
against 8-13% under the original's rules, and its mean cloud is 59, 61, 49 and 60% against a real 63, 57, 51 and 58%,
where the original's rules give 3-4%; spring and autumn rain more than they should, since a climate's figures are
for its summer and its winter and the two seasons between take the curve's middle. With its climates' winds the mean
wind on land is 13.1 km/h in January and 11.5 in July, against a real 13.1 and 11.6, and at sea 26.7 and 24.7 against
25.3 and 24.7; the original's rules give 2 on land and 6 at sea. Europe's land (45 to 60 north, 5 west to 30 east) is
at -3.5 in January against its climates' -3.4 and snows in 6% of its hours, where without the least warmth it snowed
in under 3% and was clear under frozen ground for weeks. Its mud, unfrozen ground at 0.3 or more: European Russia
muddy most of April and May and half of October, about six weeks in spring and three in autumn, against the four to
six and four of the record; the wet tropics 5 to 8 weeks of the year, where the original's drying alone gave 30.

## 2. A province's hour

In this order; nothing is held to its range until the end, so each step reads the one before unclamped:

1. **Wind**, with no front over the province: `wind x 750 / 1000` (*fixed*).
2. **Humidity**: `t = max(temperature, 0)`; on land `cap = terrain.humidity x 5`, at sea `cap = 5` and `t += 10`; where
   humidity is 1 or more, `t = t x 1000 / humidity`; then
   `humidity += (1000 - p) x t / 1000 x cap / 1000`, where `p` is where pressure stands between `PRESSUREMIN` 870 and
   `PRESSUREMAX` 1090, 0 to 1000. Deserts' `humidity = -50` dries them out.
3. **Cloud**: the air's wetness for its warmth, `humidity x 1000 / temperature x 10` where it is above 0 and humidity
   otherwise, against `50 - terrain.precipitation`, 30 less on land: at or over it and with any humidity, cloud gains
   **0.100 under a front and 0.200 without**; otherwise it loses 0.050 (*fixed*).
4. **Rain**: `2 x (cloud - bar)` where cloud is over the bar - **0.250 on land under a front, 0 on land without, 0.500 at
   sea** - else nought. **Without a front** it burns off `0.2 x rain` of cloud and `10 x rain` of humidity; under one,
   nothing, which is why a front means days of rain and clear air a shower.
5. **On land, mud and frost**, from last hour's temperature and frost and this hour's rain: infrastructure (the
   province's, as supply has it, 0.010 to 1) - mud gains `(1 - infrastructure) x 0.05` where rain is over 0.500 or the
   ground is frozen at -5 or warmer, else loses `max(infrastructure x 0.005, 0.002)`; above 15 degrees it loses 0.005
   more, and below -5 it is nought. Frost: **below 0 with rain over 0.250, it gains `HOURLYFROZENINCREASE` (0.01) where
   it is below -5, and nothing at all between -5 and 0**; otherwise below -10 and under 0.500 frozen it gains a fifth of
   that, below -2 and under 0.250 a tenth; otherwise above 0 it thaws by `HOURLYTHAW` (0.01).
6. **Temperature** steps toward its target (below): 2 on land and 1 at sea, x10 where the target is over 10 degrees away
   either way, **x5 only where cooling** by over 5, x10 again in season 3 while `TEMPERATURECHANGESPEED` is positive, all
   times that define (0.1): a step of 0.2, 1.0, 2.0 or 20.0 degrees on land an hour. It steps down where it is above the
   target and up otherwise - so it overshoots, and moves up when equal.
7. **Pressure** below `PRESSUREDEFAULT` (1013) rises by `PRESSURESTEP` (5), on land always and at sea only with no front
   over it.
8. **The ranges**: wind 0 to 200, temperature -50 to 50, humidity `MINHUMIDITY` to `MAXHUMIDITY` (0 to 100), mud, frost,
   rain and cloud 0 to 1, pressure 870 to 1090.

**The target**: the base, then by season - **3** +5; **2 and 4** +1; **1** -1, -1 more over latitude 950 and -1 more
over 650; **5** -4, -2 more over 950, -4 more over 650, and where that is under -3 and the ground wholly frozen a wind
chill of `0.125 x wind + 5` - and night's -2 (**-5 in winter**); then where it is over 10 or at sea, less
`cloud x CLOUDCOVERAGETEMPERATUREDROP` (8); then where it is under 3 and anything falls, 4 less. The latitudes and the
0.125 are *fixed*.

**The picture** the weather shows - snow, or a blizzard in a wind over `GFX_SNOW_STORM_LIMIT`, where rain is over
`GFX_SNOW_LIMIT` and it is under -5; else rain, or a storm over `GFX_STORM_LIMIT`, where rain is over `GFX_RAIN_LIMIT`;
else overcast over `GFX_CLOUD_LIMIT`, partly cloudy over `GFX_PARTIAL_CLOUD_LIMIT`, or clear - is chosen after the hour.

## 3. Fronts and high pressure

**The hour's own weather**, before anything else in it, in this order:

1. every low pressure zone's cooldown counts down an hour, with no floor;
2. **each of `default.map`'s `high_pressure_zones`**, in its order, sets its province to `PRESSUREMAX` and walks out in
   the order provinces are reached, each step costing the next province's size (1 to 4, as supply counts it): a province
   whose pressure is under `PRESSUREMAX - cost x PRESSUREREDUCTION` (2) is raised by `PRESSUREPROPAGATION` (10) - one step,
   which may pass that - and the walk goes on through it while the figure is above nought; one at or over it stops the
   walk there;
3. **fronts are born**, as many as the cap allows - `low_pressure_zones` x `MAXFROMEACHPRESSURE` (8) - one at each zone
   that may bear one now, in the file's order (below);
4. every province is cleared of its front;
5. **each front ticks**, the oldest first; one that dies frees its zone's cooldown and the provinces it held.

**A zone may bear a front** where its province's season is in its mask (`low_pressure_zones`' number: a bit for each
season by its number, so `31` misses season 5, winter), no front is over it as the hour before left the markers, its
cooldown has run out, and fewer than 8 of its fronts live. Its **heading** is drawn (0 to 999) the first time and then
turned on by `1000000 / MAXFROMEACHPRESSURE` - an eighth of the compass - at each front; its cooldown is drawn,
**24 to 71 hours**; and the front is born at the zone with its home's pressure dropped by `LOWPRESSUREBASE` and a drawn
`0 to LOWPRESSUREOFFSET - 1`, 100 to 199 hPa, curving at `-10` in the north and `+10` in the south (*fixed*). The draws, on
the game's generator, are heading, cooldown, depth, a front at a time - the first of the hour.

**A front's hour.** Between moves - every `WEATHERMOVEMENTDELAY` (2) hours - it only marks its provinces as its own. On a
move its arc's half-width is 200 thousandths of a turn, 350 while it covers under 3 provinces, halved over 30 and again
over 100 (*fixed*); its direction turns by its curve and the curve keeps four fifths of itself. It dies with no
province, or under 4 provinces more than 1000 pixels from home. Otherwise it leaves everything it stood on and, from
each province it stood on still under `PRESSUREDEFAULT`, takes the neighbours - in the edges' order - with no front,
not over `PRESSURETHRESHOLD` (300) more pressure, and **whose bearing's arc holds its direction** (over 100 provinces,
one a province), handing each province's weather to them:

    rain = humidity x 0.98;  the province keeps humidity - rain / 5, once
    each taken:  humidity + rain;  wind + 0.97 of the difference, or where its pressure was higher, the more of that and
                 0.25 of the pressure's difference; pressure pulled 0.98 of the way down; temperature + 0.95 of the
                 difference, at most 10 either way

The arc test is the original's: the window is `bearing +/- arc`, each end taken modulo 1000 with C's sign, wrapping only
where the low end comes out over the high - so a bearing of 1000 wraps and one of 0 does not; the direction is never
brought back into 0 to 1000.

**An edge's bearing**, worked out with its distance (`movement.md`, section 2) from the same two points - between land
and sea the land end's naval base: thousandths of a turn from due west, north 250, east 500, south 750, due west
**1000**, in single precision: `floor((atan2(y1 - y2, x2 - x1) / 2pi + 0.5 + 0.0005) x 1000)`, never wrapped round the
map. It is every bearing in the base game's own `map/cache/adjacencies.bin`, 83,596 of 83,596. The fix
`date_line_fronts` has an enhanced game's fronts go by the bearing worked out the short way round the map
(`CProvinceEdge.ShortBearing`), which is the same on every edge but those across its left and right edge.

## 4. When

**In the hour**: the fronts and high pressure first (section 3), before the units move; every province's weather after
the countries' hour and before the battles - so a march and a country's hour see this hour's fronts and last hour's
rain, mud and frost, and a battle the hour whole. **In the day**: each province's season, first in the province's day.

**A new game**, before its first day: every province's weather cleared, its pressure `PRESSUREDEFAULT`; its season and
night for the hour the game starts; its temperature set to its target; then **`INITIAL_SIMULATION_HOURS_AHEAD` (96)
hours of fronts and every province's weather with the clock, the night and the season standing still** and no picture
chosen. With the first days' hour that is 97 hours before the first played.

**A save** keeps each province's eight figures - a figure left out where nought, pressure where `PRESSUREDEFAULT` - and the
fronts in their order, and nothing of the zones' cooldowns and headings. **A load** [exe] keeps the save's weather and
fronts, and entering the loaded game makes each province's season and night again for the saved hour - no temperature
seed, no ninety-six hours, no first days. No picture is chosen and no front marked on a province until the first hour,
and the zones' cooldowns and headings start at nought - in the original only in a fresh process, a process that has run
a game keeping that game's - so a front over its home holds no zone back in that hour and any zone may spawn one (`reversing/findings/FINDINGS-weathersim.md`, A.6; `savegame.md`, section 20; `docs/enhanced.md`).

## 5. What weather does

Built before the weather itself, each in its own spec: a land unit's speed (`movement.md`, section 5) and the supply
lost in mud (`supply.md`); the weather term of a land battle, of a sea battle and its breaking off, of the battle in the air
and of bombing (`landcombat.md`, `navalcombat.md`, `aircombat.md`, `bombing.md`); a ship's firing range and the sighting
at sea; and the cloud an air unit may not fly into (`fleetsandair.md`). **Attrition**, which reads the temperature and
the wind, is built (`upkeep.md`, section 3a; `CAttrition`).

## 6. On screen

**The weather map mode**, the button `mapmode_3` (`minimap.md`, section 4; "Weather Mapmode"): land is its terrain's
colour, **greyed and lightened by how frozen it is** and **at half brightness where the player's intelligence of it is
under 2**; land nobody owns is greyed and dimmed as six tenths of each; the sea is the terrain mode's. Its colours are
made when the mode is chosen and again when a province changes hands - **not each hour**, as the original's.

**Its pictures**, only in that mode: over each province whose weather shows anything, a plain icon - the
`weatherBillboardType` of `interface/mapitems.gfx` named for its picture with `_simple` after it:
`weather_partialcloud_simple`, `weather_cloud_simple`, `weather_rain_simple`, `weather_thunderstorm_simple`,
`weather_snow_simple`, `weather_snow_storm_simple`, one `textureFile` each. A picture is twice `scale` (2.5) high and as
wide as its texture's shape, its middle 4 map units over the province's point - 4.3 over a sea zone's, whose anchor
stands 0.3 off the water - up off the map drawn as north. **They are drawn through the install's own
`weather_billboard.fx`**, translated for the canvas, by the technique the type's `effect` names, fed as the original
feeds a picture's cloud: `vTime`, `vXOffset` nought, `vFlip` one - so a plain icon is a still sample of its texture.
The file is the one the first type naming that `effect` gives, as the original keeps the effect under that name
(`reversing/findings/FINDINGS-weathersim.md`, C.3.1). *Ours:* the pictures of one kind are drawn together, where the
original draws them in the order its scene reaches them; and they are drawn over the counters, which the reading leaves
open. They
follow the hour, and draw at every zoom - dots from far off. **Measured** on screenshots of the original:
at 33 screen pixels to a map pixel, the square cloud over the Breton Coast is 162 pixels wide - 4.9 map pixels against
the 5 a map unit to a pixel gives - and its middle 133 pixels, 4.0 map pixels, north of where the sea zone's name is
written.

**Only the plain icons**: the original draws them where its `alwaysCounters` setting is on, and with it off draws the
same names without `_simple` - a cloud with rain or snow falling under it, and lightning in a storm. **`alwaysCounters`
off is not supported** (`docs/compatibility.md`, entry 12; `settings.md`), by the user's decision, so
those are never drawn. They were built and taken out the same day; the original's `weather_billboard.fx` moves
the rain at uv + (0.000025t, -0.00005t) for its colour alone and the snow at uv + (sin(-0.00001t x 3 x 3.14) / 100,
-0.00001t), and the lower picture hangs `2 x scale - 0.3` under the cloud (`reversing/findings/FINDINGS-weathersim.md`,
section C.3). **t is not milliseconds**, as this said at first: each frame adds the seconds since the game was
launched, modulo 1000, so the rain and the lightning run with the frame rate and speed up for 16.7 minutes before
falling back to nothing (C.3.1). **Should the full art ever come back, that clock is built as read** -
decided: "Keep it as read for now."

**An enhanced game** may shade the map by one of the weather's eight figures in this mode, over the terrain or in its
place: `custommapmodes.md`, section 9.

**Its tooltip** takes the place of the province's name and owner:

    Temperature: -1.1C            TEMPERATURE, 1 place, "C"
    Pressure: 1013.0mb            PRESSURE, 1 place, "mb"
    Wind speed: 12.3KPH           WINDSPEED, 1 place, KPH
    Humidity: 55.55%              HUMIDITY, 2 places
    Overcast: 56.70%              OVERCAST, cloud x 100
    Precipitation: 23.40%         PRECIPITATION, rain x 100
    Mud: 10.00%                   MUDDY
    Frozen: 0.00%                 FROZEN

then, under a front, `WEATHER_FRONT` "This low pressure zone is moving §Y$DIR$§W." with its heading as a compass point
(`DIR_WEST` to 63, `DIR_NORTHWEST` to 188, ... `DIR_SOUTHWEST` to 938, west again over it), and **straight after it with
no break** the picture's word (`WEATHER_RAIN` "Rain", `WEATHER_CLEAR_SKY` "Clear Sky", ...); then the tooltip's usual
tail. The two figures are kept apart in the game, so the original shows ground both 100% muddy and frozen, from autumn's
mud frozen over between -5 and 0 degrees and spring's thaw gathering mud faster than it loses frost, though its mud
counts for nothing then. **An enhanced game shows no mud** - 0.00% in the tooltip and no shade in the mud map mode -
on ground frozen enough that its mud counts for nothing (`OPENHOI_FROZEN_GROUND_AT`, section 1a); what the game holds is
untouched, and the mud shows again when the frost falls under the define.

**The province view's weather strip** (`provinceview.md`, section 3) now shows the province's own weather.

## 7. Against the saves

`OpenHOI3.SaveCheck weather <install> <earlier save> <later save>` gives every province the earlier save's weather and
the game its fronts, runs an hour of weather and sets it beside the later save, leaving out a front born that hour (its
draws and the zones' cooldowns are no save's); a land province that disagrees is tried with every terrain in turn.
*Measured* on 2026-10-15:

| saves | fronts' provinces, in order | every province's eight figures |
| --- | --- | --- |
| 8 January 02:00 - 03:00 | 29 of 29 | all but 48 land provinces |
| 8 January 06:00 - 07:00 | 27 of 27 | all but 49 land provinces |

**Each of those land provinces agrees in everything given another terrain** - Phongsali as jungle and not mountain, Al
Hufrah as desert and not hills: the map's choice of a province's terrain, which `map.md` lists as not established, and
which this check now measures. **Settled**: none of them has a `text_position`, and the original counts a
province's terrain round its default text point, two pixels south of the centre (`map.md`, section 9); with it both
pairs of saves agree in every province's eight figures (`reversing/findings/FINDINGS-liveread.md`, section 74). `OpenHOI3.SaveCheck weather <install> <start-date save>` is a look: a new game's weather
spread over the provinces beside the start save's - 20 fronts to its 21, and every figure's spread alike.

## What looks wrong and is built so

1. Frozen ground between -5 and 0 under rain neither freezes nor thaws.
2. The temperature overshoots its target, moves up when equal to it, and only cooling gets the x5.
3. Season 5's x2 is dead while `TEMPERATURECHANGESPEED` is positive.
4. The south has no season: latitude nought everywhere south of the equator.
5. A province reads its season from the day before in the midnight hour.
6. `31` in `low_pressure_zones` misses winter; `default.map`'s own comment on the bits is a season off.
7. The cooldowns count down without a floor, and a dying front frees the cooldown of its zone's place in the whole list
   where a new front's slot counts only the zones its climate lets through.
8. Markers are cleared before any front ticks, so an earlier front can take a later front's provinces.
9. A bearing of 0 and one of 1000 behave differently, and an edge across the map's seam points the long way round, so
    next to no front crosses the date line, and humidity, cloud, rain, wind and pressure are cut there. **Mended by the
    enhanced fix `date_line_fronts`.** Pressure spreading from a high crosses it either way, asking for no bearing.
10. The weather map's colours lag the weather; its pictures do not.
11. The tooltip drops the province's name, and the word follows the front's line with no break.
12. A front of under four provinces dies only far from its home, and its arc - 350 thousandths of a turn either side
    while it holds under three - lets it turn back on itself, so a small front can circle near home for good; a zone
    with its share of fronts alive (`MAXFROMEACHPRESSURE`) bears no more, and on BlackICE's map the Icelandic,
    Aleutian, North Sea and Brazilian zones each hold eight two-province fronts from the first months of a game on.
    The North Sea's fronts cross it in a tenth of January's hours in 1936 and in under a hundredth from 1937, and
    France's from three hundredths to none. **Mended by the enhanced fix `stuck_fronts`**: a zone with its share alive
    retires the oldest of them, the first of its in the list of fronts, to bear the next.

## Ours

- **The weather defines are read as they are needed.** The original copies them once, at the first weather hour a
  process runs, so a mod's `PRESSUREDEFAULT` meets the built-in 1013 in the first game of a process.
- **A new game starts every zone's cooldown and heading at nought.** The original's carry over from a game played
  before in the same process.
- **Only the `_simple` pictures** - a decision, not a guess: `docs/compatibility.md`, entry 12.
- **Up off the map is drawn as north** (`mapunits.md`); measured against the original for the simple cloud (section 6).
- **The tooltip's labels are plain**; the original writes them in the settings' text colours, not read.
- The province of id 0 has no weather.

## Not built

What this listed is built: attrition (section 5; `upkeep.md`, section 3a), loading a save and what a
load does to the weather (section 4), and the terrain mode dimmed where the player knows little, as the weather mode is,
since the fog of war (`mapdraw.md`, section 5: style 0's lookup holds what the player knows).

## Not established

- **A province's terrain**, for about one land province in two hundred: the weather check names the terrain the
  original holds for each (section 7).
- ~~Whether the pictures draw at every zoom, and how big they are; the tooltip without the province's name.~~ Settled by
  screenshots of the original (section 6): every zoom, the size read, and no name.
- **Half brightness where the player knows little**: read and not seen - the reference game ran with `debug fow`,
  which gives every province 9.
- **The texture's green** the original's map gives a province, nought here.
- **The seed of the generator during the 96 hours**: a new game's weather cannot be the original's roll for roll.

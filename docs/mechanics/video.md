# A video of the war

**Ours**, at the user's word of 3 and 4 December 2026 ("The video would be good. Without music. Just the progress, like
we said."): an enhanced game's record played back as a film, a frame a day - the map of Europe or another view, each
side's land in its faction's colour, the front, the men of each army written large over its land, the date in a corner
and a caption of what is happening. The reference is the film "World War II Every Day with Army Sizes". Nothing of the
original's; nothing here changes the game, and the game runs no hour while a video is made. The far goal of the Wiki's
map work (`wiki.md`, section 5a, *What a video asks of it*), drawn by the same renderer as the Wiki's maps.

## 1. Making one

    Godot --path . -- --load=<save.hoi3> --export-video=<war.mp4 | frames/> [--video-from=1939-09-01] [--video-to=1945-05-08]
        [--video-area=europe] [--video-fps=8] [--video-size=1920x1080] [--video-caption=2.6] [--video-ffmpeg=ffmpeg]

A developer switch (`src/CSession.cs`, above `RunDeveloperArguments`), with `--mod=` for a mod's game. The save is loaded
as `--load=` loads one; the clock is stopped for good (`CPace.Stop`); the video is written and the game quits, 0 where
every frame was written. Only an enhanced game keeps a record (`wiki.md`, section 1); another is refused.

- **From and to**: the first and last day (`1939-09-01` or `1939.9.1`). By default 1 September 1939, or the record's
  first day where it began later, and the game's day; neither earlier than the record nor later than the game.
- **The area** (`CWikiVideoArea`): a preset, or `x,y,width,height` in map pixels with y counting north. A preset is the
  box of some countries' capitals grown on each side by a share of it, so that a mod whose map is drawn otherwise - as
  BlackICE's own `provinces.bmp` is - still gets Europe: `europe` (the United Kingdom, Portugal, Norway, Finland, the
  Soviet Union, Turkey and Egypt; grown 10% west, 32% east, 12% south and 32% north), `east`, `mediterranean`, `asia`,
  `pacific`, and `world` (the whole map less the poles' rows). Every view is widened or heightened about its middle to
  the picture's shape.
- **The frames a second** are days a second: 8 by default, so 1939-1945's some 2,080 days are four and a half minutes.
  At 30 they are 70 seconds, too fast to read a caption.
- **The output**: a name ending `.mp4`, `.mkv` or `.mov` is H.264 (CRF 19, `yuv420p`, `+faststart`), `.avi` MJPEG,
  `.webm` VP9 - each made by ffmpeg from the frames piped to it raw, with **no sound track at all** (`-an`); a name ending
  in a slash, a folder already there or a name with no extension is a folder of PNGs, `frame-00000.png` on.

## 2. Why not Godot's Movie Maker

Godot 4.7.1's Movie Maker (`--write-movie`) writes what the window shows, at the window's size and at a fixed step of
the engine's clock. A video here is not the window: it is one off-screen view the size of the film, made a frame at a
time as fast as it can be drawn and read back, and the user's tiling window manager sets the window's size whatever is
asked. So each frame is drawn off-screen and read back (`Texture.GetImage`) by the export itself, and handed to the
writer on other threads (`CWikiVideoWriter`: four PNG packers, or one pipe to ffmpeg, six frames held at most).

## 3. Sides

`CWikiVideoSides`, walked forward with the frames. **Exact**: the state at the first frame is the game's now with every
later change the record tells undone, the latest first - each country's faction (`faction`'s from) and each war's sides
(`war_side`: a joining undone takes the country off its side, a leaving puts it back) - and each change is made again
as its hour passes.
- **The sides** are the factions, the usual three first - Axis grey (132, 132, 138), Allies blue (32, 82, 200),
  Comintern red (196, 32, 32) - then any a mod's ideology groups name, in a spare colour; and last **the others at
  war**, amber (232, 140, 16). The grey is a clear mid one, between the sea's dark blue and the neutrals' paper.
- **A country's side**: its faction's; in no faction but in a war, the faction most of its fellows on its wars' sides are
  in (the first of the list where as many) - a country at war in no faction is with the Allies where the United Kingdom
  is on its side; with none in a faction beside it, the others at war; at peace and in no faction, none - **neutral**.
- **Enemies**: two countries on opposite sides of any war now.

## 4. A frame

`CWikiWarVideo.Next`, a day at a time; a frame shows the day's **last hour**.
- **Each province's holder** (exact): the game's controller now with every later `province_controller` undone, then
  each change made as its hour passes - the frame shows the land as it stood when the day ended.
- **The moment** of the video's scene (`wiki.md`, section 5a): a borders layer of each land province in view, its
  holder and its holder's side, and the **front stressed** - each pair of neighbouring land provinces whose holders are
  enemies; the scene's layers the sea's fills; its sides the factions and the others at war, a shade and a name each
  (a faction's name the game's localisation of its key, raw where it has none); each country's colour.
- **The factions' mode** (`EWikiMapMode.Factions`, built for the video and offered to every scene; `CWikiMapColouring`):
  land of a side its side's shade with 0.18 of its holder's own colour through it, so that Germany and Italy are told
  apart in the Axis grey; land of no side its holder's colour faded 0.72 toward a light paper (236, 232, 222). The
  sea, as ever, the map's water. A scene may give its own tint and fade (`CWikiMapScene.FactionTint`, `NeutralFade`):
  **the video's are 0.05 and 0.86**, so that a side reads as one flat colour, as in the reference, the countries told
  apart by their borders alone, and the neutrals stay a pale, quiet paper with a hint of their own colour.
- **The wash** (`src/Screens/CWikiVideoWash`): the game's far map lays its paper over the political colours, which at a
  continent's size leaves a faction's colour half lost (the Allies' blue measured at (107, 114, 151) in a BlackICE frame,
  its sea (81, 81, 81)). So each land texel of the view is given its province's colour in the factions' mode again, at
  **0.88** - nearly solid, a little of the map's relief still showing through - and each sea texel a muted dark blue
  (36, 54, 80) at 0.78, so that the sea reads as sea beside the Axis grey (at 0.6, with BlackICE's grey sea left clear,
  Italy showed green through the grey, the Balkans mixed, and the Axis was hard to tell from the sea). A picture a texel
  a map pixel, filtered as it is stretched, under the lines. Not where the map is drawn flat.
- **The lines** (`CWikiVideoEdges`, `src/Screens/CWikiVideoFronts`): the game's far map draws no land borders, so the
  video draws its own along the edges of the province raster as the view cuts it, cut once a view - runs along a row or
  a column between one pair joined: the **front** dark, 2.8 pixels of 1080 on a light edge of 5.5; **each country's
  border** thin, 1.1, faint.
- **The armies' men** (below), as labels: white edged dark, Liberation Sans Bold, through the Wiki's own overlay
  (`CWikiMapOverlay`), their capitals 1/38 of the view's height tall, from 0.75 to 1.3 times that as an army's men go
  from fewer to more than a million (the fifth root).
- **Over all** (`CWikiVideoTitles`): the date in the top left corner, large; the caption on a dark band at the top's
  middle, clear of the date, the day it tells of over it in small; the legend in the bottom left corner, a swatch and a
  name for each side and for the neutral.

**The armies** (`CWikiVideoArmies`, `CWikiWarVideo.Labels`) - **a visualisation figure, not a Wiki figure**. The
Wiki's rule that a figure stated is exact (`wiki.md`, section 5a, *What is exact*) holds for its pages; a video may
smooth what it draws (the user, 4 December 2026: "it's not like the data in the video is perfect day by day").
- **Who**: every division (`unit_created`'s kind), from its making to its removal (`unit_removed`), its owner
  (`unit_owner`) and its province (`unit_moved`) exact at the hour.
- **Its men**: its strength as `unit_month` wrote it at each month's turn, a strength point a hundred men. Between two
  turns it falls by each of its land battles' losses as the battle ends (`battle_unit`'s `strength_lost`, the battle's
  kind from `battle_ended`), and the rest of the change - what it was given back - is spread evenly over the month:
  `s0 - lost so far + (s1 - s0 + lost in the month) x (hours since the turn / hours of the month)`. Before its first turn
  its first; after its last, its last less what it lost since. A division never seen at a month's turn is not counted.
- **Grouped**: each side's divisions by the **stretch** of its land they stand on - its land joined by land, each of the
  others at war a side of its own here, as two of them may be at war with each other - and, where that stretch meets an
  enemy's land, by the enemy whose front is nearest (spread through the stretch from its front provinces, nearest
  first). So the Axis in Europe facing the Soviet Union and facing the Allies are two armies, the Axis in Africa another,
  and the British at home a fourth. A division in an enemy's province or at sea is counted with its side's land beside
  it, or not at all.
- **Written** (`CWikiVideoLabels`): a group facing an enemy from 30,000 men, one facing none from 250,000, and only where
  its divisions' middle is in the view; at the middle of its divisions weighted by their men, gliding there from
  yesterday's place 0.18 of the way a day (the same army: the nearest of its side and front within 160 map pixels); kept
  off the top 16% of the view, where the date and the caption are, 2% from its sides and 4% from its foot, and off the
  legend's corner. **No two figures are ever written over each other**, each figure's box its digits at 0.8 of its
  capitals' height, a comma 0.4, and 0.7 more for the dark edge, 1.6 capitals high. In turn:
  - a **garrison** - an army facing no enemy - near a larger one of its side also facing none, their figures within a
    capital's height of each other across or one and a half up, is written with the nearest such, the smallest first: so
    the British in Ulster are written with those in Britain, not over Ireland, and Britain's home army is still not the
    army in France;
  - two of a side whose figures would cover each other where they stand are **one army**: their men summed, at their
    middle weighted by their men, the larger's front;
  - the largest first, each where it would be if that is free, or else **nudged** to the nearest free place on its own
    stretch of land - steps of 0.6 of its capitals' height across and 0.4 up, seven each way, the nearest first;
  - one with no such place that would cover an army of its side is **merged** into it, and the day's placing begun
    again;
  - else nudged to the nearest free place over the sea or its side's other land - never over an enemy's or a
    neutral's, where it would read as theirs;
  - and only else **left out**; then at most nine, the largest first.
  A nudged place is where it glides from the next day, so that a figure stays where it was put rather than jumping.

## 5. Captions

From the record's own events, as plain sentences in the Wiki's words (`w.Text`, English; a country "the United Kingdom"
as `TakesThe` writes it, capitalised at a sentence's start):
- a war begun (`war_started`): "Germany declares war on Poland";
- countries joining a war at one hour on one side (`war_side`), the war's opening two left to its declaration: "The
  United Kingdom and France join the war against Germany" - three named at most, then "and 4 others";
- a surrender (`surrender`): "Poland surrenders to Germany";
- an annexation (`annexed`): "Germany annexes Austria";
- a faction joined or left (`faction`): "Italy joins the Axis";
- an encirclement of three divisions or more (`pocket_started`, as it is told, a week after it formed; the divisions as it
  formed, exact): "107 Soviet divisions are encircled near Netyshin";
- a capital taken by an enemy (`province_controller`, a country's capital in the game now, while that country holds land
  - not one of the countries the game may release, which BlackICE has many of): "Germany takes Warsaw".

An event is told only where one of its countries has its capital in view, or its province is in view.
**Weight**: surrender 8, war declared 7, joining 5, encirclement of ten divisions or more 4.5, capital, annexation and
faction 4, a smaller encirclement 3, each times 1 + log10(1 + the largest country's provinces held) / 4 - so that among
a kind the great powers' come first, and a war declared or a surrender comes before a capital taken whoever took it.
**One at a time** (`CWikiVideoCaptioner`): held the caption seconds (2.6 by default), the weightiest waiting next and
the earliest of as weighty; one waiting longer than half the caption seconds, and never more than ten days, dropped, the
war having moved on; one held two thirds of its time giving way to one half again as weighty. So a caption may come up
to ten days after its event, the weightiest of those days, and says the day it tells of.

## 6. Drawing

`src/Screens/CWikiVideoExport`: the record read (`CWikiRecord`), the view and the video made, then a picture of the
Wiki's renderer at the film's size - through the map's own surface (`CWikiMapMirror`, `mapdraw.md`, section 7), or flat
where the map has none (`CWikiMapCanvas`) - with four layers drawn into its own off-screen view: the wash (through the surface
only), the lines, the Wiki's overlay (the labels) and the titles. Each frame: the next day's moment shown in the factions' mode (its colours and the
mirror's borders), the layers given it, one frame of Godot drawn, the view's texture read back, handed to the writer.
Vsync is off while it runs. The first frame waits for the surface's copy of the borders' corners.

## 7. Checked

- `tests/OpenHOI3.Tests/Interface/WikiVideoTests.cs`: each day's holders with later changes undone; the front only
  between enemies; the captions of a war and a capital, with their days; a division's men at its month, stepped at its
  battle and spread; the captioner's turns; the factions' mode's colours; the lines cut from a raster; a view's shape.
- `tests/OpenHOI3.Tests/Interface/WikiVideoLabelsTests.cs`: two of a side over each other written as one at their
  weighted middle; a garrison written with a larger army facing none, and not with a front; one of another side nudged
  onto its own land; one with no room there put over the sea, never over another's land; however crowded, no figure
  over another or over the legend.
- **Looked at** (4 December 2026): the BlackICE film's frames before and after - "994,330" written over "2,048,863" in
  the Low Countries, the British in Ulster written over Ireland, Italy green through the Axis grey and the Axis hard to
  tell from BlackICE's grey sea at the wash's 0.6; after, the figures apart day after day, one side one colour, the sea
  blue.
- `OpenHOI3.SaveCheck video <install> <save> [from=] [to=] [area=] [every=7] [fps=] [frames=FOLDER]`: the walk as text
  without the client - every so many days the provinces a side, the front's pairs and the armies written, each caption
  as it comes, the walk's time - and with `frames=` those days painted flat.
- **Measured** (4 December 2026, the debug build): the BlackICE master game to 1945, its record walked 1 August 1939 to
  31 December 1941 (883 days) in 2.9 s by the tool. The film of that game's 1946 save, Europe, 1 September 1939 to 1
  January 1946: 2,313 frames, 4 minutes 49 seconds at 8 a second, 30 MB of H.264 at 1920 by 1080 with no sound track,
  rendered in 180 s after the save's load - 78 ms a frame, of which the record's walk 7 ms and the read back 17 ms, the
  rest the mirror's colours and land borders, the wash and the drawing. The vanilla 1940 save's September 1939 as PNGs:
  148 ms a frame, the PNGs' packing the most of it. After the polish, the same game's 1950 save, Europe, 1 September
  1939 to 28 February 1946 (the Axis's last land in view gone in late January 1946): 2,371 frames, 4 minutes 56 seconds,
  28 MB, 77 ms a frame; the east, 1941 to 1945: 1,825 frames, 3 minutes 48 seconds, 66 ms a frame. Placing the labels
  costs nothing measurable: the record's walk is still 7 ms a frame.
- **The game did not leave** after its quit once a BlackICE film was written (the vanilla one did): what holds it is not
  found, so 20 seconds after the quit the export ends the process itself, the film being whole by then.

## Not established

- The capitals are the game's now: a capital moved during the war is the new one's for the whole film.
- Labels are level; the scene's label carries an angle for text laid along a front, which the overlay draws, but
  nothing yet works one out.
- Men a day are interpolated; a daily record table (`wiki.md`, section 5a) would be needed only if it looks wrong.

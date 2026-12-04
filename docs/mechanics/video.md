# A video of the war

**Ours**, proposed here on 3 and 4 December 2026, without music: an enhanced game's record played back as a film, a frame a day - the map of Europe or another view, each
side's land in its faction's colour, the front, the men of each army written large over its land, the date in a corner
and a caption of what is happening. The reference is the film "World War II Every Day with Army Sizes". Nothing of the
original's; nothing here changes the game, and the game runs no hour while a video is made. The far goal of the Wiki's
map work (`wiki.md`, section 5a, *What a video asks of it*), drawn by the same renderer as the Wiki's maps. Made from the
Wiki's Save menu in a game being played (section 8), or by a developer's switch from a save (section 1).

## 1. Making one from a save

    Godot --path . -- --load=<save.hoi3> --export-video=<war.mp4 | frames/> [--video-from=1939-09-01] [--video-to=1945-05-08]
        [--video-area=europe] [--video-fps=8] [--video-size=1920x1080] [--video-caption=2.6] [--video-ffmpeg=ffmpeg]

A developer switch (`src/CSession.cs`, above `RunDeveloperArguments`), with `--mod=` for a mod's game. The save is loaded
as `--load=` loads one; the clock is stopped for good (`CPace.Stop`), and the making reads nothing of the game until
hours already running beside the frames are collected (`CWikiVideoExport.Busy`, waited for before the record is read);
the video is written and the game quits, 0 where every frame was written, else 1 - a path refused, a failure, or the
making thrown out of, which is printed. The quit is the ordinary one (section 7, *The quit*). While a film is made from
a save the game's own map is not drawn: the window's 3D is off and the map's 2D layers hidden, given back after (section
6). Only an enhanced game keeps a record (`wiki.md`, section 1); another is refused.

- **From and to**: the first and last day (`1939-09-01` or `1939.9.1`). By default 1 September 1939 - or the game's
  day, for a save from before it - and the game's day; neither earlier than the record nor later than the game
  (`CWikiVideoPlan.SwitchSpan`).
- **The area** (`CWikiVideoArea`): a preset, or `x,y,width,height` in map pixels with y counting north. A preset is the
  box of some countries' capitals grown on each side by a share of it, so that a mod whose map is drawn otherwise - as
  BlackICE's own `provinces.bmp` is - still gets Europe: `europe` (the United Kingdom, Portugal, Norway, Finland, the
  Soviet Union, Turkey and Egypt; grown 10% west, 32% east, 12% south and 32% north), `east`, `mediterranean`, `asia`,
  `pacific`, and `world` (the whole map less the poles' rows). Every view is widened or heightened about its middle to
  the picture's shape. **A preset's view is no taller than the world's rows** (10% to 93% of the map's height;
  `CWikiVideoArea.KeptToRows`), as a page's is (section 8): where shaping would run past them it is cut to them, and its
  sides with them, about its middle. **`world` keeps the map's whole width instead, letterboxed** (4 December 2026;
  `CWikiVideoArea.Bands`, `CWikiVideoBands`): its view is the whole width shaped to 16:9 - on the base game's map 5,616
  columns by 3,159 rows, from row -467 - and what of it lies outside the world's rows, the poles' and past the map's
  edges, is covered by a nearly black band at the top and at the foot, 683 rows of the view each, some 234 rows of a
  1080 picture; the map stands in the 613 between. The date and the caption stand in the top band and the legend and
  the credit in the foot's; the armies' figures are kept on the map, a hundredth of the view clear of each band
  (section 4, *Written*). Until that day `world` was cut to the middle 3,187 columns of its rows, from the Americas'
  east coast to India, and East Asia and the Pacific fell outside it. A box typed is kept as typed, bands of no map and
  all, with no letterbox.
- **The frames a second** are days a second: 8 by default, so 1939-1945's some 2,080 days are four and a half minutes.
  At 30 they are 70 seconds, too fast to read a caption.
- **The output**: a name ending `.mp4`, `.mkv` or `.mov` is H.264 (CRF 19, `yuv420p`, `+faststart`), `.avi` MJPEG,
  `.webm` VP9 - each made by ffmpeg from the frames piped to it raw, with **no sound track at all** (`-an`); **any other
  name is a folder of PNGs**, `frame-00000.png` on - one ending in a slash, a folder already there, one with no
  extension, and one with any other, `war.gif` or `run.1939`. The writer, the dialog and the " (2)" below all ask the
  one rule (`CWikiVideoPlan.IsFilm`); a `.gif` was once handed to ffmpeg as H.264, and a dotted folder failed. **The
  switch keeps the dialog's guards** (section 8; `CWikiVideoPlan.Switched`, 2026-12-04): a path inside the
  install is refused, its links followed both ways, and the game quits with 1; a film there, or a folder of frames with
  anything in it, is given " (2)" and on - `war (2).mp4`, `frames (2)/` - and the name written is printed. ffmpeg is
  still told never to write over a film (`-n`, where it once had `-y`), should one appear meanwhile. Its arguments are
  given one by one (`CWikiVideoPlan.FfmpegArguments`, `ProcessStartInfo.ArgumentList`), never as a line split again, so
  a path with quotes or spaces in it is one path. Each frame's picture is disposed of once written, as is the wash's
  picture once in its texture and ffmpeg's process once the film is closed - native memory is not left to the collector.

## 2. Why not Godot's Movie Maker

Godot 4.7.1's Movie Maker (`--write-movie`) writes what the window shows, at the window's size and at a fixed step of
the engine's clock. A video here is not the window: it is one off-screen view the size of the film, made a frame at a
time as fast as it can be drawn and read back, and a tiling window manager sets the window's size whatever is
asked. So each frame is drawn off-screen and read back by the export itself, and handed to the writer on other threads
(`CWikiVideoWriter`: four PNG packers, or one pipe to ffmpeg, six frames held at most).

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
  name for each side and for the neutral; and **the credit** in the bottom right corner (section 6, *The credit*).

**The armies** (`CWikiVideoArmies`, `CWikiWarVideo.Labels`) - **a visualisation figure, not a Wiki figure**. The
Wiki's rule that a figure stated is exact (`wiki.md`, section 5a, *What is exact*) holds for its pages; a video may
smooth what it draws, its figures drawn to show the war's course, not to be read day by day.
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
  legend's corner and the credit's (`CWikiVideoLabels.CreditCorner`, section 6); in a letterboxed film, on the map
  between the bands, a hundredth of the view clear of each (`CWikiVideoLabels.Bands`, section 1). **No two figures are ever written over each other**, each figure's box its digits at 0.8 of its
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
  United Kingdom and France join the war against Germany" - three named at most, then "and 4 others"; the enemy is the
  other side as it stood at that hour (`CWikiWarPage.SideLeader`, as the Wiki's pages and papers name a side): the
  country the war began by or against while it was still in it, else the first of that side still in it - so "Finland
  joins the war against the United Kingdom" after Poland has gone, not "against Poland" (until 4 December 2026 the
  declaration's country was named for the whole war); "joins the war" alone where the record holds none of the side;
- a surrender (`surrender`): "Poland surrenders to Germany";
- an annexation (`annexed`): "Germany annexes Austria";
- a faction joined or left (`faction`): "Italy joins the Axis";
- an encirclement of three divisions or more (`pocket_started`, as it is told, a week after it formed; the divisions as it
  formed, exact): "107 Soviet divisions are encircled near Netyshin";
- a capital taken by an enemy (`province_controller`, a country's capital in the game now, while that country holds land
  - not one of the countries the game may release, which BlackICE has many of): "Germany takes Warsaw". Whether it held
  land is asked before the province changes hands, so a country's last province, its capital, is told as taken too
  (Luxembourg's, on 12 March 1940 in the base game's test game, was not until 4 December 2026).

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
- **Read back without a stall** (`CWikiVideoReadback`): where the renderer has a rendering device and the view's texture
  is eight-bit RGBA at the film's size, each frame is copied back with `RenderingDevice.TextureGetDataAsync` as soon as it
  is drawn - the copy ordered before anything drawn into the texture after it - and handed to the writer when it comes,
  a few frames later and in order, while the next frames are drawn; those still coming are waited for before the film is
  closed, cancelled or not. The wait is 600 frames at most: copies still not back then are dropped as they come and the
  making fails, the film ending at the last frame in order - never a late frame after a newer one (until 4 December 2026
  a late copy was still handed over). Otherwise - the compatibility renderer - `Texture.GetImage`, which waits for the GPU to
  finish everything it was given, as every frame once did.
- **The land borders kept on a quiet day** (`CWikiMapMirror.Border`): the mirror's border lookup hangs only on which
  provinces are alike in shade and holder and on the pairs stressed (`CWikiMapColouring.LinesAsIn`); a day on which
  neither changed keeps the lookup it has, and the corners are not worked out again over the whole map.
- **The game's own map not drawn** from a save (section 1): the window's 3D off and the map's 2D layers hidden while the
  switch makes its film, given back after. The film's view has a world of its own and is drawn as before. In the game
  (section 8) the window draws on, the player looking at it.
- None of the three changes a frame: the BlackICE film of 1 September 1939 to 31 December 1944 below came out byte for
  byte the same MP4 before and after them, and six PNG frames of June 1941 the same to the byte.

**The credit** (`CWikiVideoCredit`), proposed here on 4 December 2026 so that a film shared tells what made it - the
engine, its version and the main mod - and credits OpenHOI3: one line in every frame's bottom right corner, the same from the switch (section 1) and
from the dialog (section 8). Its words are the main menu's version label's parts (`CVersionText`;
`checksum.md`, section 5): our name, then the **play checksum** as the menu shows it (`checksum.md`, section 8), then a
middle dot and the **frontmost mod's localised name**, as the label's `Mod:` names it, or, with no mod, **"Hearts of
Iron III: Their Finest Hour"** - nothing in the install's localisation names the game plainly, so this is the game's own
title in the Wiki's words (`WIKI_VIDEO_CREDIT_BASE`); the line itself is `WIKI_VIDEO_CREDIT`, `$ENGINE$ · $GAME$`.
- "OpenHOI3 CE28-F00E · Hearts of Iron III: Their Finest Hour", and "OpenHOI3 007D-3AF1 · BlackICE GitHub".
- An engine whose `engine.txt` names its version (`launcher.md`, section 2; an export, not a run from the sources) says
  it before the checksum, without the file's `openhoi3-`: "OpenHOI3 2026.12.01-28611e83 3F9A-01C7 · ...". The checksum
  itself hashes that version, the rules and every file a game reads, so two films with one figure were made by the same
  engine from the same files.
- **Left out**: the original's four letters in brackets, `(GSKH)`, which the menu writes between the name and the
  checksum - they guard less (`checksum.md`, section 7) and say nothing the play checksum does not.
- **Worked out** as the main menu does, with the rules and the engine's version, on a worker beside the record's reading
  (`CWikiVideoExport.Directories`). *Measured* (4 December 2026): the record read, the video made and the checksum
  worked out in 0.6 s for the vanilla save and 1.6 s for BlackICE master's, the files in the system's cache. Where it
  cannot be worked out, the name alone, as the menu's label is before it.
- A mod's name longer than 40 letters is cut, its 40th an ellipsis (`CWikiVideoCredit.MostModLetters`).
- **Drawn** in Liberation Sans Regular, 16 pixels of 1080, 20 from the corner, white at 0.86 on a dark edge of 0.25 of
  its size at 0.62 and a fainter shadow under it - small and quiet, and still read over the pale paper of the neutrals.
- **Kept clear**: its corner - the margin, 0.6 of its size a letter, 1.3 of its size high and a gap - is a box the armies'
  figures are kept off as they are off the legend's (`CWikiVideoLabels.CreditCorner`). The caption's band is at the top
  and the legend at the left, so neither meets it.

## 7. Checked

- `tests/OpenHOI3.Tests/Interface/WikiVideoTests.cs`: each day's holders with later changes undone; the front only
  between enemies; the captions of a war and a capital, with their days; a division's men at its month, stepped at its
  battle and spread; the captioner's turns; the factions' mode's colours; the lines cut from a raster; a view's shape;
  a war's view past the world's rows cut to them; the world's whole width kept, its bands 683 rows of 3,159 above and
  below on the base game's map, and no band for another preset or a box typed.
- `tests/OpenHOI3.Tests/Interface/WikiVideoLabelsTests.cs`: two of a side over each other written as one at their
  weighted middle; a garrison written with a larger army facing none, and not with a front; one of another side nudged
  onto its own land; one with no room there put over the sea, never over another's land; however crowded, no figure
  over another or over the legend; armies standing in a letterboxed film's bands written on the map between them.
- **Looked at** (4 December 2026, the world letterboxed): `--video-area=world` on the vanilla 1938 save, 5 to 16 July
  1937, and on the vanilla 1940 save, 30 August to 6 September 1939, frames read as PNGs: the map's whole width on its rows,
  the Americas to Japan, Australia and New Zealand, the bands 234 rows each; the date and "Germany declares war on Poland" with its day in the
  top band, the legend's five lines and the credit in the foot's, every army's figure on the map. 200 to 256 ms a frame
  in the optimised build, the record walked in 5 to 16.
- `tests/OpenHOI3.Tests/Interface/WikiVideoCreditTests.cs`: the credit with a mod, with none, with the checksum not
  worked out, with an exported engine's version, a long mod's name cut, the localisation's words where it has them; and
  armies standing in the bottom right corner written over the credit without its corner and clear of it with.
- **Looked at** (4 December 2026, the credit): ten days of the vanilla 1940 save from 1 September 1939 and of the
  BlackICE master 1945 save from 22 June 1941 (`--mod=BlackICE GitHub`), a frame of each: the line small and read over
  the Middle East's pale neutral land and its sea, clear of the legend, the caption and the figures.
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
- **Measured, the frame's time** (4 December 2026, the debug build, the BlackICE master game's 1945 save, Europe, 1
  September 1939 to 31 December 1944, 1,947 frames to MP4): **68 ms a frame** before section 6's three changes, of which
  the record's walk 6 ms and the read back 13 ms; **61 ms** with the frames read back without a stall and the borders
  kept on quiet days; **50 ms** with the game's own map not drawn as well - 133 s for the film, then 98 s. The same
  film to the byte each time.
- **The quit.** A BlackICE game was once seen not to leave after its quit, and the switch then ended the process itself
  20 seconds after it, from a thread of the pool while the engine might still be closing - which could crash at the exit
  and lose its code. That is gone: the quit is the ordinary one. The hang was not seen again in seven BlackICE and vanilla
  exports of 1 to 1,947 frames (4 December 2026), each leaving 0.6 to 0.8 s after the film was written, with that exit
  in place and without it. What once held the process is not established. Since then ffmpeg's process is disposed of
  once the film is closed, and the wash's picture, 5 MB a frame, is let go at once rather than left by the thousand to
  the collector, which runs their finalizers into the engine as it closes. Should it come back, the worklist's *Loose
  ends* says how to look.

## 8. In the game

Proposed here on 4 December 2026, for a campaign, a region or the whole war: the same film, made from the Wiki while a
game is played. The windows are the Wiki's own, drawn with Dear ImGui, their words through `w.Text` (`WIKI_VIDEO_...`).

**Where.** The Wiki's Save menu, after the cards (`CWikiWindow.DrawVideoItems`): on a campaign's page *Export this
campaign as a video*, on a war's *Export this war as a video* - each where the page has a map to frame it by - and on
every page, the main page among them, *Export a video of a region…*. Greyed while a video is being made, and in a game
between several machines, which a film would stop for everyone; the tooltip says which.

**The dialog** (`src/Screens/CWikiVideoDialog`; what it holds and checks, `CWikiVideoPlan`):
- **the region**: the page's own map - *This campaign's area*, *This war's area*, or *Around this page's map* - where it
  has one, then the presets of section 1 (Europe, Eastern Europe, the Mediterranean, Asia, the Pacific, the world);
- **the first and last day**, written `1939-09-01` (or `1939.9.1`), with *Whole playthrough* putting back the record's
  first day and the game's; the record's span is said under them, and a film is cut to it;
- **the days a second**, 1 to 30 on the slider (to 60 typed), and the film's length worked out under it;
- **the file**, below the player's folder in `openhoi_wiki/`, beside the Wiki's saved pages: the title and the days,
  `Polish campaign 1939-09-01 to 1939-09-29.mp4`, " (2)" and on where one of the name is there already, so that nothing
  is written over. Where ffmpeg is not found on the system's `PATH` it is a folder of that name for the PNGs, and the
  dialog says so; a film's name typed with no ffmpeg is made that folder. A name typed with no folder goes into
  `openhoi_wiki/`; one inside the install is refused, its links followed both ways - a link to the install from outside
  it, or the install's path reached through one (`CWikiVideoPlan.Inside`, `Real`). **A name typed is never written over
  either** (`CWikiVideoPlan.Free`, 2026-12-04): a film there, or a folder of frames with anything in it, is
  given " (2)" and on as the name offered is, before a film's extension - `war (2).mp4`, `frames (2)/` - and the window
  says where it went; an empty folder is used as it is.

**Filled for the page.** A campaign: its area, from its first battle's start to its last's end, or to the game's day
while one is still fought - its page's dates. A war: its area, from its declaration (`war_started`), or the record's
first day where it was under way before, to its end (`war_ended`) or the game's day - its page's. Any other page: Europe,
the whole playthrough, its map offered. The area is the view of the page's first map - its infobox's, else the first
strip's or slider's in its sections - grown by **a quarter of its larger side** on each side, at least **9% of the map's
height**, no larger than the map, and shaped to 16:9 about its middle: a campaign's map is drawn tight about its battles,
and a film wants the land about them. A view that shaping would make taller than the world preset's rows (10% to 93% of
the map's height) - a war fought across the world - is cut to those rows and its sides with them, about its middle,
rather than show bands of no map above and below. The speed is 8 days a second, but a film of fewer than 96 days is slowed so that it
lasts about 12 seconds - the days over 12, two at the least: the Polish campaign's 29 days at 2 a second, 14.5 seconds.
The film is 1920 by 1080 with captions held 2.6 seconds, as the switch's are by default.

**Making it.** *Export* checks what was typed (a day that is no date, the last before the first, days outside the record,
a speed out of bounds, no file) and pauses the clock as a player's pause does. From then until the video is done or
cancelled the Wiki **holds the clock** (`CWikiWindow.HoldsClock`): the session starts no hour and runs no order
(`CSession.StartHours`), and a player's resume is taken back at once - in a game of one machine only, the one a video is
made in: the hold is asked after no network, so that between machines it could neither stop a client's hours, which
are the host's, nor pause every player from the host. The making begins on the first frame no hours run,
those in flight collected, and each frame is made only while `CSession.GameBusy` is false - a page the Wiki makes
meanwhile, beside the frames, is waited for. It draws as section 6 does, off-screen through `CWikiMapMirror`, while the
game's own window draws on. A window shows the title and the path, a bar of the frames done of all, the day reached, and
*Cancel*; at the end it says *The video is written: …*, or *Cancelled after 12 frames. What was made is in …* - a film
cancelled is closed as far as it got - or *The video was not written:* and why, with *Open folder*, *Copy path* and
*Close*. **The game is left paused.** Vsync is given back as the player had it. The game left while a video is being made
stops it, the film closed as far as it got: the export's `_ExitTree` gives vsync back and lets ffmpeg finish what it was
handed then and there, since a node freed with the game never comes back from the wait it was in; and after every wait
the making asks whether it was cancelled, left the tree or freed before it touches a picture again - it once read a
freed picture back, left vsync off and ffmpeg waiting. **The off-screen view is let go however the making ends** -
written, cancelled, failed, the game left (in `_ExitTree` too) or an exception thrown out of it: a `CMapMirror` stays
in the surface's list, with its lookups, fog and materials, until it is freed, and one left there was held until the
surface was made again (until 2026-12-04). Nothing of the game is changed and nothing is written into the
install: the record and the game are read, the map's surface lent to an off-screen view of its own.

**Scripted** (`--wikitry=`, `CWikiWindow.Try`): `video` opens the dialog for the page shown; `video:region=east,from=1941-06-22,to=1941-09-30,speed=8,file=PATH`
sets its boxes; `video:export` presses Export and `video:cancel` Cancel; `video:leave` frees the making's node mid-way, as
leaving the game does, for what it leaves behind to be looked at - it tells how many off-screen views the map's
surface holds then and a quarter of a second after (`CMapSurface.MirrorCount`); `video:snap=PATH` saves a picture of the screen;
`shot:PATH` does so as an ordinary step. While a video is made the steps wait, but `video:snap=`, `video:cancel` and
`video:leave`; a
`--screenshot=` waits for the video too - its ten seconds of settling counted from the last frame the steps or the
video held the game - and gives up after five minutes in all, telling what still held it and quitting with 3, no
picture written.

**Checked.**
- `tests/OpenHOI3.Tests/Interface/WikiVideoPlanTests.cs`: a war's page filled with its own map framed, its declaration
  to its end, slowed as it is short, and to today while it is fought; any other page with Europe and the whole
  playthrough, its map found in a fold; the framing's margin, floor and shape; the checks on what was typed; a film's
  name and " (2)"; ffmpeg found on a path; the install refused. `WikiVideoPathTests.cs`: a film typed over one there
  given " (2)" and " (3)"; a folder of frames used while empty and given " (2)/" once it holds one; ffmpeg's arguments
  with `-n` and no `-y`, a path of quotes, spaces and a `-y` of its own its last argument whole; the install refused
  through a link to it and when named through a link of its own; the switch's path (`Switched`) refused in the install
  and below it, kept while free, and given " (2)" over a film and " (2)/" over a folder holding a frame.
- **Tried** (4 December 2026, the vanilla `Wiki-1940.hoi3` in the client): `east.mp4` typed over a file of that name
  there - written as `east (2).mp4`, the file left as it was; `video:leave` after 20 of 122 frames - `east (2).mp4`
  closed playable at 20 frames, no ffmpeg left running, the game and the Wiki drawing on; `east.mp4` typed again -
  written whole as `east (3).mp4`, 45 frames. After the last fixes of that day (the same save): `--export-video=war.mp4`
  over a file of that name - written as `war (2).mp4`, 20 frames, the file left as it was, exit 0; a film named in the
  install - refused before anything was written, exit 1; `video:leave` on Germany's page after 24 of 122 frames - the
  map's surface held 2 off-screen views as it was left and 1 after, the infobox's map's, `east.mp4` closed playable at
  24 frames.
- **Looked at** (4 December 2026), the BlackICE master game's 1945 save in the client: the dialog on the Polish
  campaign's page filled with *This campaign's area*, 1939-09-01 to 1939-09-29, 2 days a second; the making's window at
  11 and at 29 of 29 frames with the game paused; the film's frames framed on Poland with Germany, France and Britain
  about it, "Germany declares war on Poland" and "Hungary joins the war against Poland" captioned, Poland's armies
  shrinking to 497,712 and 80,750 east of the Vistula by 21 September. The War of German Aggression's page filled with
  *This war's area*, 1939-09-01 to 1945-01-01, 1,948 frames; cancelled at 25, the film closed playable at 3.1 seconds and
  the window saying so. Its first film had grey bands of no map above and below - the war's map, shaped to 16:9, ran
  past the map's rows - and after the cut to the world's rows it runs from the Atlantic to Japan with none. A film of
  the east from the main page's *Export a video of a region…*, 22 June to 30 September 1941, 101 frames: "Germany
  declares war on the Soviet Union", the front carried east from the border by September. Through every run the
  game stayed at 0:00 on 1 January 1945, paused, and was left so.
- **Measured** (the debug build, the game's window drawing beside): the Polish campaign, 29 frames, 14.5 s of film,
  made in 2.2 s - 76 ms a frame - after 190 ms reading the record; the east, 101 frames in 5.7 s, 56 ms a frame; the
  world war's view, 122 ms a frame.

## Not established

- The capitals are the game's now: a capital moved during the war is the new one's for the whole film.
- The presets and the factions' colours are the base game's: a preset names base-game tags (a mod's map is followed
  through the capitals, but not its tags), and the colours are keyed on `axis`, `allies` and `comintern`. Nothing in the
  game's files gives a faction a colour or a region a name; a data file of a mod's own would (`worklist.md`, *Loose ends*).
- Labels are level; the scene's label carries an angle for text laid along a front, which the overlay draws, but
  nothing yet works one out.
- Men a day are interpolated; a daily record table (`wiki.md`, section 5a) would be needed only if it looks wrong.

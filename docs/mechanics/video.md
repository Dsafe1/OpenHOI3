# A video of the war

**Ours**, proposed here on 3 and 4 December 2026, without music: an enhanced game's record played back as a film, a frame every few hours of the war (section 4, *The frames*; a frame a day until 8 December 2026) - the map of Europe or another view, each
side's land in its faction's colour, the front, the men of each army written large over its land, the date in a corner
and a caption of what is happening - by default; the land may be coloured as the Wiki's other map modes colour it, and
the divisions' counters, the counters with each army's men lettered onto its land, or nothing drawn over it instead
(section 4, *The choices*, 8 December 2026). The reference is
the film "World War II Every Day with Army Sizes". Nothing of the
original's; nothing here changes the game, and the game runs no hour while a video is made. The far goal of the Wiki's
map work (`wiki.md`, section 5a, *What a video asks of it*), drawn by the same renderer as the Wiki's maps. Made from the
Wiki menu's *Share* in a game being played (section 8), or by a developer's switch from a save (section 1).

## 1. Making one from a save

    Godot --path . -- --load=<save.hoi3> --export-video=<war.webm | war.mp4 | frames/> [--video-from=1939-09-01] [--video-to=1945-05-08]
        [--video-area=europe | campaign:N | war:N | x,y,w,h] [--video-zoom=100] [--video-speed=8] [--video-fps=30] [--video-size=1920x1080] [--video-caption=2.6] [--video-ffmpeg=ffmpeg]
        [--video-shading=factions | political | mixed] [--video-overlay=numbers | counters | counters-and-numbers | nothing]
        [--video-preset=normal | quality | low | discord] [--video-estimate | --video-estimate-only] [--video-discord-limit=BYTES]

A developer switch (`src/CSession.cs`, above `RunDeveloperArguments`), with `--mod=` for a mod's game. The save is loaded
as `--load=` loads one; the clock is stopped for good (`CPace.Stop`), and the making reads nothing of the game until
hours already running beside the frames are collected (`CWikiVideoExport.Busy`, waited for before the record is read);
the video is written and the game quits, 0 where every frame was written, else 1 - a path refused, a failure, or the
making thrown out of, which is printed. The quit is the ordinary one (section 7, *The quit*); **every wait of the making
is bounded** (9 December 2026, section 7, *Bounded waits*), so a film from a save always ends in it. The reason a making
stops is written in the Wiki's words, each under a key of its own (`WIKI_VIDEO_FAILED_...`, section 7) - the same
sentence the dialog shows after "Not saved:" (section 8) - with the system's or ffmpeg's own detail inside it as it
comes. While a film is made from
a save the game's own map is not drawn: the window's 3D is off and the map's 2D layers hidden, given back after (section
6). Only an enhanced game with the rule to collect statistics on keeps a record (`wiki.md`, section 1); another is
refused, the refusal naming both.

- **From and to**: the first and last day (`1939-09-01` or `1939.9.1`). By default 1 September 1939 - or the game's
  day, for a save from before it - and the game's day; neither earlier than the record nor later than the game
  (`CWikiVideoPlan.SwitchSpan`). Where the Wiki's rule on intelligence restricts the country played, never later than a
  year before the game's day, and refused with 1 where the record is younger than that (section 8, *Under the Wiki's
  rule on intelligence*).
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
  all, with no letterbox. **`campaign:N` and `war:N`** (8 December 2026; `CWikiVideoFit.Subject`) are a campaign's or a
  war's area by its number, fitted to its fighting as the dialog fills it for its page (section 8, *Filled for the
  page*) - so that a campaign's film is made from a save as the game makes it; a number of none, or one fought on no land
  the map draws, is refused with 1.
- **The zoom**, `--video-zoom=`, in hundredths from 50 to 200, 100 by default (8 December 2026; `CWikiVideoFit.Zoomed`,
  `ZoomOf`): the area zoomed about its middle - 150 shows two thirds of its width and height, 50 twice - no wider than the
  map, moved back onto its rows, and, but for `world` and a box typed, no taller than the world's rows; a box typed that
  lies between the map's edges is kept between them zoomed out (16 December 2026). `150%` is taken
  as `150`; out of its bounds, or no whole number, it is refused with 1 before anything is read. A URL command's
  `zoom=150%` is taken alike since 9 December 2026 (`wiki.md`, section 5, *URL commands*); it was refused until then.
- **The speed** is the war's days a second, `--video-speed=`, from 1 to 60: 8 by default, so 1939-1945's some 2,080
  days are four and a half minutes. At 30 they are 70 seconds, too fast to read a caption.
- **The frames a second**, `--video-fps=`, from 1 to 120: 30 by default, so a frame is 6.4 hours of the war at the
  usual speed (section 4, *The frames*). As many as the days a second make a frame a day, as every film was made until 8
  December 2026, when `--video-fps=` was the days a second: `--video-fps=8` alone still makes the film it made, since
  the speed is 8 by default. Either given out of its bounds, or as no whole number, is refused with 1 before anything is
  read (`CWikiVideoPlan.Rate`).
- **The shading and the overlay** (section 4, *The choices*): `--video-shading=` `factions` (the default), `political`
  or `mixed`, and `--video-overlay=` `numbers` (the default), `counters`, `counters-and-numbers` or `nothing`, case
  aside, the third also as `countersandnumbers` (`CWikiVideoPlan.ShadingNamed`, `OverlayNamed`); any other name is
  refused with 1 before anything is read.
- **The output**, by the name's extension (`CWikiVideoPlan.FormatOf`, `Target`), with **no sound track at all**. Two
  video formats and the pictures (decided 4 December 2026, from the research into a video without ffmpeg):
  - **`.webm`: a WebM the engine writes itself, always** - nothing installed and nothing shipped. Each frame is packed
    as a lossy WebP by Godot's own encoder (`Image.SaveWebpToBuffer`, quality 0.8, the frame made RGB first so that the
    WebP is the plain kind, one chunk); a lossy WebP's `VP8 ` chunk is a whole VP8 key frame (`CWebpVp8`, RFC 6386),
    and `CWebmWriter`, plain .NET under `lib/`, puts each in the film as it is: the EBML header (DocType `webm`); a
    Segment whose size is written as unknown until the end; room for the SeekHead; the Info, a millisecond a tick, with
    room for the Duration; the Tracks, one track `V_VP8` of the picture's size and a frame's duration; a Cluster a
    second, each frame a SimpleBlock marked a key frame at its time to the millisecond; and at the end the Cues, a point
    to each Cluster, then the Segment's size, the Duration and the SeekHead written into their room. **Every frame is a
    key frame**, so a WebM is several times an MP4's size (section 7, *Measured*). A film never finished - the game left,
    the process ended - still plays to its last whole second: each Cluster is written whole and flushed. Godot's encoder
    always turns libwebp's sharp YUV on, which costs most of a frame's packing; four threads pack at once, and the frames
    go into the film in their order. VP8 is BT.601 by definition.
  - **`.mp4`: H.264** (CRF 19, `yuv420p`, `+faststart`) **by ffmpeg** where it is found - `--video-ffmpeg=`, else on
    the system's `PATH` - the frames piped to it raw; **else, on Windows, by Windows' own H.264 encoder** through Media
    Foundation's sink writer (`CWikiVideoMediaFoundation`), the frames made NV12 here (`CNv12`, BT.601's limited range
    as ffmpeg's `yuv420p` makes it, so that nothing hangs on which converter a machine has) and the encoder asked for 2
    megabits a second. It is looked for once: `mfplat.dll` and `mfreadwrite.dll` loaded, `MFStartup`, and an H.264
    encoder listed by `MFTEnumEx` - only a software one that works synchronously (`MFT_ENUM_FLAG_SYNCMFT`, sorted), the
    one a sink writer made with no attributes uses: until 4 December 2026 hardware and asynchronous encoders were listed
    too, and a machine with only those was told MP4 was there; a Windows N edition, which lacks Media Foundation until
    its Media Feature Pack is installed, has none. Its interfaces are called through their tables of methods in the
    SDK's order, with no package. The frames handed in and the film are declared BT.601 limited range
    (`MF_MT_YUV_MATRIX`, `MF_MT_VIDEO_NOMINAL_RANGE`), as `CNv12` makes them - untagged 1080-line H.264 is commonly read
    as BT.709; each frame's time is worked out from its number, its length to the next's (`frames × 10,000,000 / fps`,
    no rounded step added up); the path is taken as a new file first, never over one there, as the WebM's and ffmpeg's
    `-n`; and `MFStartup` is undone, and COM with it, where any step fails. **It has not been run on Windows** (the
    worklist's *Loose ends*): the five points just named were settled from the SDK's declarations alone, and the first
    run on Windows should compare a frame of it with the WebM's. With neither, a `.mp4` is refused and the game quits
    with 1.
  - **A folder of PNGs**, `frame-00000.png` on, for a name ending in a slash or a folder already there - no video, and
    only where it is asked for.
  - **Any other name is refused**, with 1: `war.mkv`, `war.gif`, `frames` with no slash. Until 4 December 2026 `.mkv`,
    `.mov`, `.avi` and a VP9 `.webm` were made by ffmpeg and any other name became a folder of PNGs - a film's name
    typed with no ffmpeg among them, silently.

- **The presets** (11 December 2026; `EWikiVideoPreset`, `CWikiVideoPresets`), for an MP4 by ffmpeg only - a WebM,
  the pictures and Windows' encoder have none: `--video-preset=` `normal` (the default), `quality`, `low` or `discord`,
  case aside; any other name refused with 1. Sizes and times on the Poland clip are in section 7, *The presets,
  measured*.
  - **Normal**: CRF 19, x264's `medium`, 1920 by 1080 - the MP4 as it was before the presets, **the same to the byte**:
    the same arguments (`WikiVideoPresetTests`), and the Poland clip made by the build before and after, 7,906,005
    bytes each, alike under `cmp`.
  - **Quality**: drawn at twice the width and height, 3840 by 2160 (`CWikiVideoPresets.Drawn`; the overlays scale with
    the picture's height, as `--video-size=` always made them), CRF 20, `slow`. The counters' marks, the borders and the
    lettering stay sharp zoomed in; the land's own texture gains nothing past 1.5 times (1.5 and 2 times looked at
    side by side), but the counters do.
  - **Low**: 1920 by 1080, CRF 26, `veryslow`: some 40% of Normal's file, the land's grain and the large lettering a
    little softer. CRF 28 was looked at too: its lettering smeared.
  - **Discord** (`CWikiVideoDiscord`): a file under 20,000,000 bytes whatever its length. Its bit rate is 92% of that,
    less 16 bytes a frame of index, over the length; the film's height and frames a second go down a ladder - 1080 at
    30, 900 at 30, 720 at 30, 24 and 15, 540 at 15 and 12, 432 at 12, 360 at 10, never more than asked, the width the
    height's in the shape of the picture asked for (16:9 in the dialog; a film asked in another shape by the switch
    keeps its own, where until 12 December 2026 it was given 16:9's width and stretched) - to the first
    step leaving 0.035 bits a pixel a frame (looked at on Poland: 0.02 at 720 lines blurred the counters, 0.035 kept
    them). The frames are drawn at 1920 by 1080 and the step's frames a second, put losslessly into
    `<file>.discord-part.mkv` beside the file at the step's size (Lanczos), and that packed by two passes of x264 `slow`
    at the rate, the first pass's log beside it too; the file is measured, and one at the limit or over packed again at
    a rate lowered by its overshoot and a tenth more, three times at most - else the making fails and says so. The part
    and the logs are taken away however it ends; cancelled, nothing is made, a Discord film being packed only from every
    frame - **nor is one whose making failed half way packed**, from the frames it got (`CWikiVideoExport.Make`), **and
    Cancel during the packing stops it** (`CWikiVideoWriter.CancelPacking`): the pass under way is ended, no further
    pass or try made, and what the passes wrote taken away with the part, as a pass that fails takes its own away.
    Until 12 December 2026 a cancelled packing ran on to its end with the game held, the making then saying nothing
    was made beside a whole film, and a making that had failed packed what it had. **Offered only where Low's estimate is over nine tenths of the limit** (section 8, *The estimate*; the
    estimate came out up to 9% under the film): asked where Low already fits - greyed in the dialog, or by a command or
    the switch - it is made as Low. `--video-discord-limit=` lowers the limit, in bytes, to try the packing on a short
    film.

  `--video-estimate` prints the estimate by samples (section 8, *The estimate*) before the film is made, and
  `--video-estimate-only` prints it and makes none; the Discord preset always samples first, Low's estimate deciding it.
  `--video-estimate-only` for a film that is not ffmpeg's MP4 - a WebM, the pictures, or an MP4 with no ffmpeg - is
  refused with 1 and makes nothing: there is no estimate by samples for it, and until 12 December 2026 the whole film
  was made instead.

  The writer, the dialog, the switch and the " (2)" below all ask the one rule (`CWikiVideoPlan.FormatOf`). **The
  switch keeps the dialog's guards** (section 8; `CWikiVideoPlan.Switched`, 2026-12-04): a path inside the
  install is refused, its links followed both ways, and the game quits with 1; a film there, or a folder of frames with
  anything in it, is given " (2)" and on - `war (2).mp4`, `frames (2)/` - and the name written is printed. ffmpeg is
  still told never to write over a film (`-n`, where it once had `-y`), should one appear meanwhile, and a WebM's file
  is made only where none is (`FileMode.CreateNew`). Its arguments are
  given one by one (`CWikiVideoPlan.FfmpegArguments`, `ProcessStartInfo.ArgumentList`), never as a line split again, so
  a path with quotes or spaces in it is one path. Each frame's picture is disposed of once written, as is the wash's
  picture once in its texture and ffmpeg's process once the film is closed - native memory is not left to the collector.

## 2. Why not Godot's Movie Maker

Godot 4.7.1's Movie Maker (`--write-movie`) writes what the window shows, at the window's size and at a fixed step of
the engine's clock. A video here is not the window: it is one off-screen view the size of the film, made a frame at a
time as fast as it can be drawn and read back, and a tiling window manager sets the window's size whatever is
asked. So each frame is drawn off-screen and read back by the export itself, and handed to the writer on other threads
(`CWikiVideoWriter`: four WebP or PNG packers, the WebM's frames put in the film in their order; or one thread feeding
ffmpeg's pipe or Windows' encoder; six frames held at most). Its encoders are no help either: the MJPEG one makes AVIs
that browsers do not play, and the Theora one is in the editor's builds only, not in a player's export - but Godot's
WebP encoder is libwebp's, and a lossy WebP is a VP8 key frame (section 1).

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

`CWikiWarVideo.Next`, a frame at a time; a frame shows **the last hour of its share of the war** (*The frames*, below) -
with a frame a day, the day's last hour.
- **Each province's holder** (exact): the game's controller now with every later `province_controller` undone, then
  each change made as its hour passes - the frame shows the land as it stood at its hour.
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
- **The land: the game's own map seen close, at any height** (8 December 2026; `CMapMirror.AlwaysNear`, `mapdraw.md`,
  section 7). The film is drawn through the map's surface in its **near look whatever the view's height**: the land in
  the political style's General way - its terrain sheet greyed, the shading's colours laid over it as the game's political
  map lays a country's (terrain_2_0.fx: `lerp(grey terrain, colour − 0.7, 0.3) × 1.5`) - the near sea, the beaches that
  round the coast off, the rivers, and the land borders: grey province lines and the red dashes of a country's, each
  with the border picture of the height (`borders.tga` under 150, `borders2.tga` to 500, `borders3.tga` above, which
  holds a country's dashes alone). Where the game would draw its far paper - a view over 414 map rows high, the Europe
  preset's 858 on BlackICE's map - the film keeps the near look, **drawn at twice its size each way and averaged down**
  where a map pixel is less than 2.5 of the picture's, as the terrain sheet sparkled and the borders' dashes broke
  at 1.26. Every shading is laid on the same way: the political's colours are the game's political map's, the factions'
  and the mixed's their own colours tinted over the terrain. **Until 8 December 2026 a wash** (`CWikiVideoWash`) laid each
  land texel's colour in the shading over the map at 0.88 and the sea a dark blue at 0.78, since a wide view was drawn in
  the far look, whose paper muted the colours; it turned a campaign's close view - near already, its terrain and borders
  the game's - into flat colour with pixel-stepped coasts. The Wiki window's own maps still wash in the factions' mode
  (`wiki.md`, section 5a).
- **The lines** (`CWikiVideoEdges`, `CWikiVideoChains`, `src/Screens/CWikiVideoFronts`): the countries' borders are the
  surface's own; the video adds **the front**, dark, 2.8 pixels of 1080 on a light edge of 5.5, along the edges between
  each stressed pair of provinces as the view's raster cuts them - **as smooth curves, never the raster's pixel steps**
  (8 December 2026): each pair's edges cut into unit steps and chained end to end, a chain ending where three or more steps
  meet or where the pair's edges stop and a ring where they close; each chain run through the middles of its steps, which
  turns a staircase into its diagonal, its two ends kept, and its corners cut twice (Chaikin's quarter points), so that
  chains meeting at a corner still meet; worked out the first time a pair is asked for and kept for the film. Drawn flat
  (no surface), each country's border thin, 1.1, faint, smoothed the same.
- **The armies' men** (below), as labels: white edged dark, Liberation Sans Bold, through the Wiki's own overlay
  (`CWikiMapOverlay`), their capitals 1/38 of the view's height tall, from 0.75 to 1.3 times that as an army's men go
  from fewer to more than a million (the fifth root) - by default; or the divisions' counters, or nothing (*The
  choices*, below).
- **Over all** (`CWikiVideoTitles`): the date in the top left corner, large; the caption on a dark band at the top's
  middle, clear of the date, the day it tells of over it in small; the legend in the bottom left corner, a swatch and a
  name for each side and for the neutral (`CWikiWarVideo.Legend`, the scene's legend in its shading); and **the credit**
  in the bottom right corner (section 6, *The credit*).

**The frames** (8 December 2026; `CWikiVideoTiming`): the war runs so many **days a second** and the film so many
**frames a second**, chosen apart, so a frame is `24 × days a second / frames a second` hours of the war - 6.4 at the
usual 8 days and 30 frames, 3.2 at 4 and 30, three days at 60 and 20. Frame *n*, counted from 0, shows the hour
`from + (n + 1) × hours a frame − 1`, **rounded up to a whole hour** - the last whole hour its share of the war reaches,
`from` the first day's first hour - and the last frame no later than the video's last hour, the game's where it ends
today. The frames are as many as it takes to reach that last hour: `ceil(hours × frames a second / (24 × days a
second))`, the hours from the first day's first to the last. So **as many frames a second as days is a frame a day**,
each at its day's last hour, every frame as a video made it before the two were apart - the tests set the frames'
hours, dates, captions and holders beside the old walk's, and the tool's text and painted frames came out the same to
the byte (section 7). At 4 days and 30 frames a day's frames show its 3rd, 6th, 9th, 12th, 15th, 19th and 22nd hours
(counted from 0) and the next day's from its 1st; at a day a second and 60 frames, 0.4 hours a frame, each hour is
shown by two or three frames in a row, and the first frame never shows an hour before the first day's. **Every table a frame is
made from is stamped with its hour** - `province_controller`, `faction`, `war_side`, `unit_moved`, `unit_owner`, the
months' strengths and the battles' losses - so the walk that made a day's moment makes any hour's as it is: a frame in
a day's middle shows the war at that hour, a front at noon where it was declared at eleven. **The frame's exact moment**
(`CWikiVideoTiming.ExactMoment`), `from + (n + 1) × hours a frame − 1` with its fraction kept - at or before the whole hour
the record is walked to and less than an hour before it - is what moves between hours is drawn at: the divisions'
counters on their way (*Moving*, below), so that frames shorter than an hour still move. What follows the frame:
- **The caption** is held its seconds - `seconds × frames a second` frames - and dropped after waiting **ten days of the
  war**, so many frames as those days take (section 5).
- **The labels glide** `1 − 0.82^(hours a frame / 24)` of the way a frame, so as far in a day of the war as 0.18 a day
  however many frames the day takes; a frame a day 0.18 to the last bit, so that its films are the same.
- **The dialog's length and size** are counted in frames (section 8).

**Borders that move** (8 December 2026; `CWikiVideoSweeps`, `CWikiVideoSweepField`, `CWikiVideoSweepLines`,
`src/Screens/CWikiVideoSweepPicture`, `WikiVideoSweep.gdshader`): every change of hands of land in view is drawn as a
**sweep** - the taker's colour crossing the province from the side it came from, so that the front visibly advances.
**No fade, no cross-fade**: every point of the land is its holder's colour before or its taker's after, the edge between
them hard and antialiased over one pixel of the picture. Drawn wherever the film goes through the map's surface; a map
drawn flat (no surface) still turns a province whole at its hour.
- **What sweeps** (`CWikiVideoSweeps.FromRecord`, `Plan`): each `province_controller` row of a land province in view,
  from three days before the film's first hour - a handover's longest window - to four days after its last, a march's,
  so that one under way as the film begins or ends is drawn so; each the least window before and after where that is
  longer (`LongestHandover`, below).
- **Taken by divisions.** The **takers** are the divisions arriving in the province (`unit_moved`) at the hour of the
  change or the hour before; each gives the province it came from (its arrival before, else where it was made) and the
  hour it **set out** - **its counter's leg's** (*Moving*, above; `CWikiVideoMotion`), so that the province turns as
  the counter that takes it glides in and is whole the taker's as it arrives: `unit_set_out`'s heading where the record
  keeps one, else its arrival before where the march went straight on, else the later of that arrival and 96 hours
  before this one (a hop, two hours). A leg the motion keeps not - arriving before the film's first hour - is set out by
  the same rule (`CWikiVideoMotion.SetOutOf`). The sweep's **window** runs from the earliest taker's set-out to the
  change, at least **the least window** (`LeastWindow`): the province turns while its takers march in and is the
  taker's as the record makes it so. Measured in the research on BlackICE 1939: 132 of 134 land
  changes of hands had a taker's division arriving that hour from a neighbouring province.
- **The least window** (9 December 2026; `CWikiVideoSweeps.LeastWindow`, `LeastFrames`): **three frames' hours**, at
  least 6 - 19.2 hours at 8 days a second and 30 frames, 144 at 60 and 30, 6 at a frame of two hours or less. Every
  window, a march's, a handover's and one lengthened after another (*One after another*), is at least that long, so
  every sweep is drawn part of the way in two frames at the least. **Until then it was 6 hours** whatever the frames, and
  a frame is 6.4 hours at the default 8 days and 30 frames: a sweep that began and ended between two frames' moments
  was passed over by the walk, and its province turned whole at a frame - a snap, which the window was there to prevent.
  On the base game's 1940 save over Europe, 1 September to 31 December 1939 (`savecheck.md`, `video`, `sweeps=1`), the
  232 sweeps' windows are 19.2 to 96 hours at 8 days and 30 frames, and 144 hours each at 60 and 30.
- **Its seeds** - where the sweep starts: the province's texels beside (four ways) the provinces its takers came from,
  several takers' together, so that two sweeps from two sides meet in the middle; a landing's the coast on the sea zone
  it came from (*Origin*); where none of those meets it in the view - an encirclement, a taker from afar - its texels
  beside land held by the taker's side then (one country, or one faction or war side but the others at war), so that a
  pocket closes in from all round (*TakerLand*); and with none of that either - a drop from the air - its texel nearest
  its middle (*Middle*).
- **Handed over with no taker** - a peace, an annexation, a province left: the provinces of one hour and one taker that
  meet are **one region** with one field, swept from the region's texels beside the taker's side's land (else its
  middle) **after** the change, over `24 × (1 + log10(provinces))` hours, at most 72 (`HandoverHours`): a day for one,
  two for ten, three for a hundred and more - BlackICE's peace deals hand over up to 2,072 provinces in one hour.
- **The field** (`CWikiVideoSweepField.Of`): each texel's distance from the nearest seed walked inside the province or
  region alone - the four sides, the corners (√2) and the knight's moves (√5) where both texels beside are inside, so
  that it is round within a few percent and goes round a lake or a neck of land rather than over it; then averaged
  three times with its neighbours inside (3 by 3), so that the lines near the seeds do not follow the raster's steps
  along the province's edge; then stretched from 0 to 1. A part no walk reaches is 1.
- **One after another**: a province's newer sweep starts no earlier than its older one ends, so nothing snaps; a
  region's starts as the last of its provinces' does.
- **A frame** (`CWikiVideoSweeps.At`) is drawn at its moment to the fraction of an hour, as the counters on their way
  are (`CWikiVideoTiming.ExactMoment`, `CWikiWarVideo.Exact`), so the frames between two hours move the edge too. A sweep's
  **level** is how far through its window the moment is, 0 to 1; a texel has turned where the level reaches its field.
  The frame's own moment holds each sweeping province's holder **before** its sweep, a second moment its **taker** -
  each moment's sides, front and land borders as any frame's (`CWikiVideoSweepFrame.After`).
- **Never the taker before the sweep** (9 December 2026; `CWikiVideoSweeps.At`'s `known`, `Before`): the holders are
  walked to the frame's whole hour and the sweeps to its moment, up to an hour before it. A sweep whose change that hour
  tells but which has not begun - a handover's begins at its change, so a frame whose whole hour is the change's and
  whose moment falls before it; a region waiting for one of its provinces' sweeps before (*One after another*) - keeps
  its provinces their holder's before it, in both moments and along the lines, until it begins. **Until then** such a
  province was drawn its taker's for a frame, or for as long as the region waited, then its holder's again as the sweep
  began and turned it: a flash of the taker's colour. On the base game's 1940 save over Europe, 1 September to 31
  December 1939, 804 provinces in 10 frames were kept so at 8 days a second and 30 frames, 2,946 in 36 at 2 days, 270 in
  6 at 60 days - mostly the regions of the peace in Poland.
- **Slots** (9 December 2026; `CWikiVideoSweep.Slot`, `CWikiVideoSweeps.Slots`): the raster and the levels number a
  sweep under way by its slot, not by its place among the film's sweeps - the lowest no sweep under way has as it
  begins, given back as it ends, one ending as another begins giving it up first - so a film needs as many as the most
  sweeps under way at once: 22 on the base game's 1939 above at 8 days and 30 frames, 42 at 60 days. The picture keeps a
  slot in two bytes a texel, 65,535 at most (`MostSlots`); a film needing more is refused before its first frame
  (`WIKI_VIDEO_FAILED_SLOTS`), none being near it. **Until then** the sweeps were numbered through the film and clamped
  to two bytes in the picture, so past the 65,535th sweep - a long war over a wide view - every later one aliased to the
  last number, silently.
- **Drawn** (`CWikiVideoSweepPicture`): the map's surface drawn **twice**, each its own off-screen view in the near look
  (`mapdraw.md`, section 7) - the frame's moment and the takers' - and a view of the film's size laying the second over
  the first wherever a sweep has come (`WikiVideoSweep.gdshader`): so **a swept part is exactly the game's tint of its
  taker over the terrain**, with the land borders the game draws for it. Read per pixel of the picture: the view's
  texel under it, the sweep it turns with, the field between the four texel middles about it that turn with that sweep
  (bilinear, a neighbour of another sweep left out), turned by `clamp((level − field) / fwidth(field) + 0.5, 0, 1)` - a
  pixel's width of edge. Where no sweep is under way the second view is not drawn. Each sweep has a **ring** two texels
  deep about it, given its nearest texel's field (`CWikiVideoSweepField.Ring`), so that the land borders along its edge
  turn with it; a ring's texels go to the sweep under way longest where two meet, and back to one still under way when
  the other ends. The two views each work their border junctions out on **corners of their own**
  (`CMapSurface.Mirror(..., ownCorners: true)`), each carrying its own from one frame to its next as the game's view
  does, not starting from the other's. **Until the rings were given back** as a sweep beside them ended, a texel there
  kept the ended sweep's number, chose the first view, and its country dashes stood in land already swept - short red
  lines inside the taker's colour where a border had been. A frame with a sweep under way is drawn only once **both**
  views are ready - each waits for its own copy of the corners - so the first swept frame never lays a second view not
  yet drawn over the first (until 9 December 2026 only the first view was waited for).
- **The raster sent in tiles** (9 December 2026; `CWikiVideoSweepPicture.TileSide`, `CWikiVideoSweeps.TakeChanged`):
  the slots and the fields are layers of square tiles, 256 texels a side - doubled where a view would need more than
  1,024 - sent whole with the first swept frame, then only the tiles under the rectangles of the sweeps begun and ended
  since (`CWikiVideoSweep.Box`, its texels and ring), the frames between with no sweep under way included; the levels,
  four bytes a slot, every frame. **Until then** the whole raster - six bytes a texel of the view, tens of megabytes
  at a continent's or the world's - was built again and sent twice over on every frame a sweep began or ended. Not yet timed in the window.
- **The lines** (`CWikiVideoSweepLines`): every pair of provinces with a sweeping one among them is drawn from here, not
  from who holds each whole. Its smooth chains (*The lines*, above) are cut where a sweep's edge crosses them - the
  crossing where the sweeping side's level less its field is nought, between two points - and drawn as **the front**
  where the two sides' holders there, as far as each sweep has come, are enemies. **The moving edge** inside each sweep
  is the field's line at its level by marching squares over the texel middles that turn with it (a saddle settled by
  its middle), the pieces whose middle lies in a province of the sweep, chained, relaxed and corner-cut as the chains
  are; drawn as the front where the province's holder before and its taker are enemies, else not at all - the colour's
  edge says it.
- **Smoother chains** the same day (`CWikiVideoChains.Relaxations`): before its corners are cut, each inner point of a
  chain is moved halfway to the middle of its neighbours three times, an open chain's ends kept; a province's edge
  turning a corner every two or three texels showed as a step at a campaign's scale, two cuts of Chaikin's rounding only
  the last texel of it. Every front of every film is drawn so, swept or not.
- **Cost**: planned once a film, on a worker, after the record is read (section 7, *Borders that move*).

**The choices** (8 December 2026; `CWikiVideoPlan.Shading`, `Overlay`): how the land is coloured and what is drawn over
it, the same from the dialog (section 8), the switch (section 1) and a command (`wiki.md`, section 5, *URL commands*).
**The defaults are the factions' shading and the armies' men**, as before the choices - on the BlackICE master game's 1952
save, 20 June to 5 July 1941 over Europe, the savegame tool's walk (`savecheck.md`, `video`) wrote the same text and the
same four painted frames to the byte before and after the choices were added. **The look of every frame changed on
purpose on 8 December 2026** - the land, the lines and the counters above and below - so a film made since is not the
same to the byte as one made before, in the defaults too; the tool's walk and its painted frames are unchanged but for
the counters, now merged.
- **The shading** is one of the three modes a reader chooses between over a Wiki map (`CWikiMapColouring.Offered`), named
  as the window's mode buttons name them (`WIKI_MAP_MODE_...`), the scene's own mode (`CWikiMapScene.Mode`) and the mode
  every frame, its wash and its legend are drawn in:
  - **Factions** (`factions`, the default): as above, with the video's tint and fade; the legend each side and the
    neutrals' paper.
  - **Political** (`political`): each land province its holder's colour (`CWikiMapScene.Countries`), the game's grey
    where it has none. **No legend**: a Wiki map in the political mode lists no side, as none of its shades is a side's
    (`CWikiMapScene.LegendIn`), and a legend of every country would fill the corner.
  - **Mixed** (`mixed`): a Wiki map's mixed mode fades its holders' colours toward the others' light shade - its two sides'
    land by 0.4, the rest by 0.75 - with the page's own subject, a pocket or a battle, in its own shade over them. A film
    has no subject, so its mixed is the political colours, paler, by the same rule: **the land of a side** - a country
    in a faction, or at war (section 3) - given a side's role (`CWikiWarVideo.SideRole`, a fill of the frame's own) and
    faded 0.4, **a neutral's** faded 0.75. So the countries at war stand out a little from the neutrals, every country in
    its own colour - neither the political's full colours nor the factions' one colour a side. No legend, as a war map's
    in the mixed mode lists neither of its sides.
  Each shading's colours are laid over the terrain as the game's political map lays its own (*The land*, above); the
  front is drawn in every shading.
- **The overlay** (`EWikiVideoOverlay`), what is drawn over the land, under the date, the caption, the legend and the
  credit, which every frame has:
  - **Numbers** (`numbers`, the default): the armies' men, below.
  - **Counters** (`counters`): a counter for each side's divisions in a province in view, where they stand
    (`CMap.Positions`) - the same divisions the armies' figures count, a neutral's none, and none at sea, aboard a fleet
    (until 8 December 2026 drawn there too) - and for those on their way, gliding from one province to the next
    (*Moving*, below) - through the Wiki's
    overlay as its battle maps draw theirs: the game's own far counter through `counter.fx` where the map has one, else
    the unit type's sprite on a plate, else a dot (`CWikiMapOverlay`). **Its height is the view's** (8 December 2026;
    `CWikiVideoCounters.Height`): 17 pixels of 1080 in a view up to 700 map rows high - a campaign's - down in a straight
    line to 13 at 1,400 rows and more; 16 over BlackICE's Europe, 858 rows. From that morning until the evening of 8
    December 2026 it was 26 to 20 pixels, 23 over Europe - a counter as large as a province in a campaign's film - and
    before then nine map pixels at the film's scale but no more than half the way to the nearest other, from 13 to 24
    pixels - 13 over Europe, too small and too faint over the terrain. **Drawn bold** (`CWikiMapOverlay.Bold`): its plate
    0.18 of the way to white from its colour, a dark edge of 0.07 of its height about it, and a soft shadow down and to
    the right. **A counter standing for several divisions is drawn as a stack** (8 December 2026; `CWikiMapMarker.Count`,
    `CWikiVideoCounters.Plates`, `PlateShift`, `Badge`), as the game's stacked counters show their edges: behind it one
    plate for two divisions and two for more, each shifted a fifth of its height down and to the right - three pixels of
    1080 at the least - each a fifth darker than the one before, edged dark, the shadow under the whole stack; and in its
    top right corner **the figure of how many**, white bold figures 0.72 of its height (ten pixels at the least) in a
    near-black pill edged light, drawn over every counter so that it reads over any counter, plate and shading. One
    division, standing or on its way, has no plate and no figure; a counter merged or on its way of several follows the
    same rule. The size mark alone, a few pixels of crosses, could not be read. **A side's stacks that
    would cover each other are one counter** (`CWikiVideoCounters.Merge`) - the stacks standing and the counters on their
    way alike, at the frame's moment: the largest first - the earlier in the provinces' order where as large, the
    standing before those on their way - each joins the counter of its side whose place it would cover, by a counter's width
    (its height times the game's counter's aspect) across and its height up and down, each with its two plates' shift
    added (`CWikiVideoCounters.Footprint`), the nearest where several, and else
    stands as one of its own; the counter is drawn at its largest stack's place, of that stack's colour and picture, its
    size mark by the divisions summed. So no two counters of a side overlap, those of two sides may (a front), and stacks
    merged at a continent's scale stand apart in a campaign's view, and again on a day they move apart. **A side here is
    a camp**, as the armies' labels group them (`CWikiWarVideo.Camp`): a faction's side, or each of the others at war
    alone, since two of those may be enemies. In the factions' shading a counter is its side's colour, in the others its
    owner's - the largest stack's where owners of a side are merged - and **an other at war's in its owner's colour in
    the factions' shading too** (`CounterShade`; the amber where it has none), as all their land is the one amber and
    two of them at war with each other would otherwise be told apart by nothing. **Until 9 December 2026** the stacks
    were merged by the legend's side alone, so two others at war - Japan and China before either joined a faction -
    standing within a counter of each other across the front were one counter, their divisions summed, in the amber;
    and in the factions' shading those in one province were one stack. Its picture the unit type of its division with the most men (`CWikiRecord.CounterTypeNow`,
    the first in the record's order where as many); its **size mark** by how many divisions it stands for
    (`CWikiWarVideo.CounterSize`): one a division's, XX; up to 5 a corps', XXX; up to 25 an army's, XXXX; up to 125 an
    army group's, XXXXX; more a theatre's, XXXXXX - fives, as the game's chain of command takes five of the rank below. No
    figure under it: the numbers are the other choice. **A visualisation**, as the armies' men are: one counter a stack,
    not a counter a division. On the BlackICE 1952 save's Europe, 20 June 1941, in the factions' shading, 684 counters
    before stacks were merged (388 of a division, 216 of a corps, 80 of an army), 882 by 5 July; merged, as the savegame
    tool counts them with a counter 1.4 times as wide as high, 265 (71 of a division, 123 of a corps, 53 of an army, 18
    of an army group), 281 by 5 July - with the counters of 23 pixels, before the smaller ones and their plates; with
    those of 16 pixels and their plates' footprint (the savegame tool, the evening of 8 December 2026), 294 (39 on their
    way; 81 of a division, 145 of a corps, 50 of an army, 18 of an army group), 310 by 5 July.
  - **Counters and numbers** (`counters-and-numbers`, 8 December 2026): the counters as above, and under them - under
    the front and the lines of the sweeps, over the land - each army's men **lettered onto the land it holds**, as a
    printed atlas or the game's own map names a country (*Lettered*, below).
  - **Nothing** (`nothing`): the land, the countries' borders and the front alone, with the date, the caption, the legend
    and the credit.

**Moving** (8 December 2026; `CWikiVideoMotion`, `CWikiVideoLeg`): the counters move from one province to the next,
frame by frame, rather than standing in one until the hour the record has them in the next. **A visualisation**, as the
counters are: where a division is at the hour is exact, where it is drawn between two hours is not.
- **A leg** is a division's move from the province it was in to the one `unit_moved` has it arrive in, at that row's
  hour. The legs are worked out once for a film, the first time its counters are drawn: those arriving after its first
  hour and up to 31 days after its last, the rows walked from the record's start for where each division was. Measured:
  BlackICE's game to 1952, 901,218 legs of 1 September 1939 to 8 May 1945 in 0.3 s.
- **Its setting out.** Where the record keeps the headings (`unit_set_out`, `playthrough.md`, section 2; a record from
  2026-12-08): the **last heading set toward the province it arrived in** after its arrival where it was, as the record
  has it; with none set after that arrival, the arrival itself, a march going straight on from it being no row. Else
  **estimated**: the later of its arrival where it was and **96 hours** before this arrival
  (`CWikiVideoMotion.EstimateHours`) - for a record from before the table, or a stay the record kept no headings over
  (from the table's first row, `SetOutKeptFrom`), or one whose headings set none toward where it arrived - turned
  there in the hour it arrived, which a look never sees. *Measured* on the base game's record of 1 September to 31
  December 1939 (the savegame tool's `video ... overlay=counters`): 14,678 legs, 13,105 glided, of which 12,196 set out
  as the record has it - 10,919 straight on from an arrival - and 909 estimated; set beside the record's 12,196, the
  estimate would be exact for 82% and within 28 hours for 89%. A glide takes 14, 32 and 62 hours at its quarters.
  BlackICE's 1952 save keeps no headings: every glide's setting out is estimated.
- **How it goes** (`EWikiVideoLeg`): between two land provinces that touch (`CMap.Neighbours`, the adjacencies too),
  **glided**; to or from the sea, **at sea** - a division aboard a fleet follows it through the sea provinces and is not
  drawn there, gone at the hour it is in the sea and back at its landing; between two land provinces that do not touch -
  a strategic redeployment's several provinces in an hour, which the hour's look sees only the ends of - a **hop**, glided
  fast over the two hours before its arrival (`HopHours`), where their unit points stand at most 120 map pixels apart
  (`HopReach`), else **jumped**: standing where it was until the hour it arrives and there from then. A long straight
  glide across a continent would read as a march that never was, over seas and the enemy's land. In the base game's
  record no move is between provinces that do not touch; in BlackICE's game to 1952, 4,999 of 901,218 legs, their units'
  points 93 map pixels apart at the median and 271 at the ninth tenth - 3,008 within 120 glided, the rest jumped.
- **Where a counter is**, at the frame's exact moment (*The frames*, above): a division on a glided leg - set out at or
  before the moment and not yet arrived - stands on the straight line from the unit point it left (`CMap.Positions`) to
  the next, so far along as its share of the leg's hours, **eased**: from a stand, its pace rising from nought, and into a
  stand, falling to nought; a march going straight on through a province keeps its pace there - not eased into an
  arrival the next leg sets out from, nor out of a setting out that is an arrival of a glided leg. `3u² − 2u³` eased at both
  ends, `2u² − u³` at its start alone, its mirror at its end alone, `u` at neither, `u` the share of the hours. A
  division standing - not yet set out, or arrived - is in its province's stack.
- **One leg, one counter**: the divisions of a side - of an owner, but in the factions' shading - on one leg, from one
  province to the same next, set out and arriving within an hour of each other (`CWikiWarVideo.SameLeg`), are one
  counter, its picture its division with the most men's and its size mark by them all. It leaves its stack where it set out
  - the stack's mark smaller from that frame - and joins the stack where it arrives. A side's counters that would cover
  each other, on their way or standing, are one as above; so at a continent's scale a counter on its way may join a stack
  it passes over and part from it again a few frames on, and two moving apart part.
- **A march stopped** before its arrival - a heading set and then none (0), or turned back - is no leg: the record has the
  division in its province throughout, and so does the film. **A division made, removed or changing owner** comes, goes or
  changes colour at the frame its hour is walked to, with no glide.
- **Drawn** as a counter standing is - bold and of the view's height - at its place with its fraction of a map pixel
  kept (`CWikiMapMarker.Between`); the overlay (`CWikiMapOverlay`) stacks markers by their place in the picture, so a
  counter on its way is a stack of its own.
- **Measured** (8 December 2026, the debug build, MP4): a frame of the counters over Poland, 360 by 203 map pixels, 30
  frames and a day a second, 13 ms on the base game's 1940 save and 23 ms on BlackICE's 1952 - 450 frames in 6 and 11 s;
  Europe on BlackICE's at 4 days and 30 frames a second, 37 ms a frame over September 1939 (225 frames, the record's
  walk 5 ms of it) and 48 ms over 22 June to 22 July 1941 (233 frames, 8 ms) - so the whole war over Europe, 1 September
  1939 to 8 May 1945, 15,563 frames, some 10 to 13 minutes after the save's load.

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
  its divisions' middle is in the view; on its own land beside the front (*Behind the front*, below; until 17 December
  2026 at the middle of its divisions weighted by their men, which is mostly on the front), gliding there from
  the last frame's place 0.18 of the way a day, less a frame where a frame is less than a day (*The frames*; the same
  army: of its side and front, the one whose divisions' middle was nearest, within 160 map pixels of it); kept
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
  - the largest first, each where it would be if that is free, or else **nudged** to the nearest free place clear of the
    fronts, about there or about where it belongs, and failing that on its own
    stretch of land - steps of 0.6 of its capitals' height across and 0.4 up, seven each way, the nearest first;
  - one with no such place that would cover an army of its side is **merged** into it, and the frame's placing begun
    again;
  - else nudged to the nearest free place over the sea or its side's other land - never over an enemy's or a
    neutral's, where it would read as theirs;
  - and only else **left out**; then at most nine, the largest first.
  A nudged place is where it glides from the next frame, so that a figure stays where it was put rather than jumping.
- **Behind the front** (17 December 2026; `CWikiVideoGround`, `CWikiVideoCellSums`): most of an army's divisions stand on
  its front, so their middle is on it too, and a figure written there covered the very provinces a film is watched for.
  Each army's figure therefore **belongs** at the place in view that costs least, its cost counted in its capitals'
  heights: the way from its divisions' middle, and half the way from where it belonged the frame before, so that it goes
  with its army and changes places only for a better one; 10 for a front under it or within 0.6 of a capital of it, and
  as much again for every five capitals of the front's line there; and by the share of its box over each, 12 for land
  changing hands, 24 for another camp's land, 14 for a neutral's and 2 for the sea. Its middle is on its side's land -
  3 more off its army's own stretch - or at sea, 5 more; never on another's or a neutral's. **Land changing hands** is
  every province whose colour in the film's shading changes from two days before the frame to twelve after it, as the
  record has it and never past the film's last day: told ahead, so that a figure has glided away by the time its
  province is taken. The largest army first, each clear of the larger's places, the legend and the credit. The view is
  cut into 135 rows of cells for it, eight pixels of 1080 a cell. On its way from one place to another a figure may
  cross a front. The weights are ours, set by looking; a page's map keeps its own placing
  (`CWikiCampaignMap.Labels`, `wiki.md`, section 5a).

**Lettered** (8 December 2026; `CWikiWarVideo.Letters`, `CWikiVideoLetters`, `CWikiVideoLetterGrid`,
`CWikiVideoLetterShape`, `CWikiVideoLetterFitter`, `src/Screens/CWikiVideoLetterInk`) - the overlay *Counters and
numbers*: each army's men printed into its land, large, along the land's shape, the terrain showing through. **A
visualisation**, as the figures are.
- **Which armies**: the same as the figures (*Grouped*, above) and the same men - a group facing an enemy from 30,000,
  one facing none from 250,000, its divisions' middle in view - but none merged, nudged or left out: their land does not
  overlap, so neither do their lines.
- **Its land** - its **area**: the provinces in view of its side's stretch nearest its front's enemy - the stretch's
  land as the grouping divides it among its fronts, each province with the enemy whose front is nearest it - so its
  side's own held land alone, and two sides' lines at a front never cross into each other. Not the provinces its
  divisions stand in: those are dots that change every frame, and the land it holds changes only as land changes hands,
  which keeps a line still. **Land being swept** (*Borders that move*) is no army's until its sweep ends: its colour turns
  as the takers march in, before the record hands it over, and a line on it stood over the taker's colour (seen over
  Poland's east on 17 September 1939 before it was left out). Kept off the date's and the caption's band, the legend's
  and the credit's corners and a letterboxed film's bands, as the figures are (`CWikiVideoLabels.Clear`).
- **The cells**: the view cut into 270 rows of square cells whatever its scale - four pixels of 1080 a cell - each the
  province at its middle, cut once a film; each frame the areas are laid over them.
- **The fit** (`CWikiVideoLetterFitter`): the line's box - its capitals with 0.12 of their height above and below and
  0.3 before and after, its length Liberation Sans Bold's advances spaced their most - **as large as the area holds**,
  tried level, every 15 degrees to **60 either way** - never steeper, so never upside down - along the area's principal
  axis (of its cells) and at the last frame's angle. At each angle the area is sampled in the box's own frame, a cell
  across and the box's length over height a cell along, so that the box is a square of samples and the largest square
  inside is found in one pass (each sample the side of the largest square ending at it); of the places as large, the
  nearest the last frame's place, or the area's middle for a new line. So the line runs along the land's length as far
  as the land is thick there. A turned line is scored lower, by 0.3 of its size at 60 degrees, so that land as long
  every way is lettered level. **The capitals at most 12% of the view's height** - 130 pixels of 1080 - and **hidden
  under 16 pixels of 1080**. Where the last frame's angle and place still hold 0.85 of the best size, they are kept: a
  line does not jump between two places alike.
- **The figure** rounded to **three figures** - "870,000", and from a million "1.24M" (`WIKI_VIDEO_MILLIONS`, "$N$M";
  "10.2M", "124M") - and **held**: written again only once the men have moved three quarters of a unit of its third
  figure from it (7,500 from 1,240,000), so that men going up and down about a rounding do not flicker.
- **Calm in motion**: each line is kept from frame to frame as the **same army's** - of its camp, the last frame's line
  whose area shares the most provinces with its own, the largest overlaps matched first - and **glides** to its new
  place, size and angle 0.3 of the way a day of the war (`1 − 0.7^(days a frame)`). A new line is put at its place and
  **fades in** over half a second of film; a line no army matches, or one grown too small, fades out where it stands; on
  the film's first frame every line is whole at once.
- **The look** (`CWikiVideoLetterInk`): drawn over the land and under the front, the sweeps' lines, the counters and the
  titles. The ink is the colour the most of its area is shaded in - its side's in the factions' shading, its holder's in
  the political and the mixed - times 0.55, and **multiplied into the land** 0.62 of the way (a `blend_mul` shader: the
  land under a letter times `mix(1, ink, coverage × 0.62)`), so the terrain, the province lines and the rivers show
  through it as through a printed name. Liberation Sans Bold as a multichannel distance field, so that a line of any
  size and angle is sharp and grows or shrinks smoothly; laid letter by letter with **spacing growing to 0.06 of its size**
  by capitals of 60 pixels of 1080, none at 16.
- **Curved text, later**: a line is straight, its middle and angle given. The letters are already placed one by one by
  their middles' distance along the line, so a curve needs only the area's spine - a smoothed line along its length
  (the medial axis of its cells, or a principal curve) - fitted with the box's height along it, and each letter turned
  to the spine's direction at its distance; the matching, the rounding and the gliding (of the spine's points) stay.
- **Measured** (the debug build, BlackICE's 1952 save, Europe, 22 June to 22 July 1941, 4 days and 30 frames a second,
  233 frames): the savegame tool's walk 20.5 ms a frame with the letters, 7.7 with the counters alone - some 13 ms a
  frame for the letters, most of it the fitting at ten angles; the film from the switch 89 ms a frame in all, the
  record's walk with the sweeps' lines 25 ms of it.

## 5. Captions

From the record's own events, as plain sentences in the Wiki's words (`w.Text`, English; a country "the United Kingdom"
as `TakesThe` writes it, capitalised at a sentence's start):
- a war begun (`war_started`): "Germany declares war on Poland";
- countries joining a war at one hour on one side (`war_side`), the war's opening two left to its declaration: "The
  United Kingdom and France join the war against Germany" - three named at most, then "and 4 others"; the enemy is the
  other side as it stood at that hour (`CWikiWarSide`, as the Wiki's pages and papers name a side): its leader's
  faction then, "against the Allies", where it was in one; else the country the war began by or against while it was
  still in it and held land, else the first of that side still in it - never "against Poland" after Poland has gone
  (until 4 December 2026 the declaration's country was named for
  the whole war); "joins the war" alone where the record holds none of the side;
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
the earliest of as weighty; one waiting longer than half the caption seconds, and never more than ten days of the war - so many frames
as they take (section 4, *The frames*) - dropped, the war having moved on; one held two thirds of its time giving way to one half again as weighty. So a caption may come up
to ten days after its event, the weightiest of those days, and says the day it tells of.

## 6. Drawing

`src/Screens/CWikiVideoExport`: the record read (`CWikiRecord`), the view and the video made, then a picture of the
Wiki's renderer at the film's size - through the map's own surface (`CWikiMapMirror`, `mapdraw.md`, section 7), or flat
where the map has none (`CWikiMapCanvas`) - the surface's view kept in its near look (section 4, *The land*) - with four
layers drawn into its own off-screen view: the armies' men lettered onto the land (`CWikiVideoLetterInk`, empty but for
*Counters and numbers*; section 4, *Lettered*), the lines, the Wiki's overlay (the labels or the counters, section 4, *The
choices*; given the session's far counter and sprites, `CWikiVideoExport.Counters`, `Picture`) and the titles. Each frame: the next frame's moment (section 4, *The frames*) shown in
the video's shading (`CWikiWarVideo.Mode`, the factions' by default: its colours and the
mirror's borders), the layers given it, one frame of Godot drawn, the view's texture read back, handed to the writer.
Vsync is off while it runs. The first frame waits for the surface's copy of the borders' corners.
- **Bounded waits** (9 December 2026): the making never waits for ever, so a film from a save always ends and quits
  (section 1). A frame is drawn within 600 frames (`CWikiVideoExport.MostTries`) or the making stops
  (`WIKI_VIDEO_FAILED_UNDRAWN`) - until then it carried on past them and read back a picture never drawn, one pixel
  square. The game busy beside the frames (`Busy`) is waited for two minutes at most (`MostBusySeconds`,
  `WIKI_VIDEO_FAILED_BUSY`); the writer waits two minutes at most for room for a frame, for the frames in hand once the
  film is closed and for ffmpeg to finish it (`CWikiVideoWriter.MostWaitSeconds`), and past that ffmpeg's process is
  ended and the making fails (`WIKI_VIDEO_FAILED_WRITE`, ffmpeg's or the writer's detail inside). These were the waits
  left after a making that failed was seen not to quit (*The quit*, below); which of them held it then is not
  established.
- **Why it stopped**, in the Wiki's words (`CWikiVideoExport.Failure`), each a key of its own: no record
  (`WIKI_VIDEO_FAILED_NO_RECORD`), no such area (`..._AREA`), nothing between the days (`..._NOTHING`), the film not
  begun (`..._OPEN`), the map's surface given back (`..._SURFACE`), copies from the GPU lost or wrong (`..._COPIES`,
  `..._COPY`), the film not written (`..._WRITE`), too many sweeps at once (`..._SLOTS`), the two waits above. Until
  9 December 2026 these were English written in the code, shown so after the dialog's "Not saved:".
- **Read back without a stall** (`CWikiVideoReadback`): where the renderer has a rendering device and the view's texture
  is eight-bit RGBA at the film's size, each frame is copied back with `RenderingDevice.TextureGetDataAsync` as soon as it
  is drawn - the copy ordered before anything drawn into the texture after it - and handed to the writer when it comes,
  a few frames later and in order, while the next frames are drawn; those still coming are waited for before the film is
  closed, cancelled or not. The wait is 600 frames at most: copies still not back then are dropped as they come and the
  making fails, the film ending at the last frame in order - never a late frame after a newer one (until 4 December 2026
  a late copy was still handed over). Otherwise - the compatibility renderer - `Texture.GetImage`, which waits for the GPU to
  finish everything it was given, as every frame once did.
- **The land borders kept on a quiet day** (`CWikiMapMirror.Border`): the mirror's border lookup hangs only on which
  provinces are alike in shade and holder and on the pairs stressed (`CWikiMapColouring.LinesAsIn`); a frame on which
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
- **Behind the front** (17 December 2026; section 4). `WikiVideoGroundTests.cs`: two armies on one front each written
  on its own side of it, beside it and no further off than needed; a figure off land about to change hands; one going
  with a front that moves, never over it, no more than two capitals a day; one on a beachhead too small for it over the
  sea beside it; the cells counted. **Counted** by the savegame tool (`savecheck.md`, `video`) on BlackICE's nine-year
  game, September 1939 to 1945, 7,302 frames of Europe: 41.0% of the figures over a front's line before and 0.8% after,
  over a province as it changed hands 2.3% and 0.1%, their way a frame 1.1 map pixels and 0.7; the walk 2.9 ms a frame
  and 5.5. **Looked at** in the client on the same game, frames of September 1939, June 1941 to January 1942 and April
  and September 1944: the eastern front, Poland's and the Low Countries' clear, a figure on each side. Two things seen
  and left: an army whose whole land is taken within twelve days - Poland's from 14 September 1939 - is written over
  the sea beside it, some way off; and over the whole world, where a figure is as large as a country, 6.1% still lie
  over a front (70.7% before).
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
- `OpenHOI3.SaveCheck video <install> <save> [from=] [to=] [area=] [every=7] [speed=] [fps=] [shading=] [overlay=] [frames=FOLDER]`:
  the walk as text without the client - every so many frames the provinces a side, the front's pairs and the armies
  written, or the counters by size mark, each caption as it comes, the walk's time, and the legend - and with `frames=`
  those frames' land painted flat in the shading, the overlays not drawn. `speed=` and `fps=` each the other by default,
  10 where neither is given: a frame a day, as the tool walked before they were apart; given apart, each frame's hour
  is written after its date.
- **The frames** (8 December 2026; section 4, *The frames*). `WikiVideoTimingTests.cs`: as many frames a second as
  days, from 1 to 120, the frames each day's last hour, the last cut to a game's hour in a day's middle, the glide 0.18
  and the wait ten frames, exactly; at 4 days and 30 frames the hours 3, 6, 9, 12, 15, 19, 22, 25 and on, at 8 and 30
  fifteen frames for four days, at 60 and 30 a frame every two days and a last share less than whole; at 1 and 60 the
  first frame the first hour, never before it; a label gliding over four frames of a day as far as over one.
  `WikiVideoTests.cs`: the frames at 1, 2 and 8 days and frames a second those of the walk with the days left out -
  hours, dates, captions and holders; at a day and 8 frames a second a frame every three hours, no front at eleven on
  the day war was declared at noon and the front and the caption at two, Mlawa Poland's at eight and Germany's at
  eleven on the day it was taken at ten, and each day's last frame's holders those of a frame a day.
  `WikiVideoPlanTests.cs`: the plan's frames at 30 a second, 147 for 39 days and an hour at 8 days a second, 40 at 8;
  the frames a second refused at 0 and 121; "one a day", "one every 6.4 hours", "one every 1.5 days" and the length's
  sentence; a WebM warned of past 500 MB, no other format; the switch's figures. `WikiCommandsTests.cs`: `fps=` read,
  121 and 0 refused with their bounds. **Run** with the tool on the BlackICE master game's 1952 save (`mod=BlackICE
  GitHub`), Europe, 20 June to 5 July 1941, `every=5`, the frames: `fps=8` alone and `speed=8 fps=8` with the counters
  wrote the same text and the same four PNGs to the byte as the tool built before the frames a second were apart, and
  the same text over 25 August 1939 to 1 July 1940; at `speed=4 fps=30`, 120 frames, a frame every 3.2 hours, the
  front of 22 June 1941 going from 30 pairs at 15:00 to 97 at 19:00 as Germany's war on the Soviet Union is declared,
  its caption at 19:00, and the largest army's figure moving by some hundred men a frame on a quiet day (8,445,811, 8,445,904, 8,446,009). **Not made in the client**: no film
  at 30 frames a second was drawn through the map's surface - its time a frame, the labels' glide and the counters'
  jumps from province to province as they look are for the window (the worklist's *Next up*).
- **The choices** (8 December 2026; section 4, *The choices*). `WikiVideoTests.cs`: by default the factions' shading,
  each frame's layers the borders and the armies' figures alone, the legend the sides and the neutrals' paper, a side's
  land its side's colour with the video's tint, and the frames the same when the defaults are named; the political
  shading's land its holder's, Mlawa Germany's once taken, and no legend; the mixed's a neutral faded 0.75 and, once at
  war, a side's 0.4, its land given the side's role, and no legend; *nothing* nothing but the borders; the counters -
  none at peace for a country in no faction, a division's counter each on the war's second day - in the others' amber until 9 December 2026, in each owner's colour since,
  the Polish one moved with its division, each in its owner's colour in the political; a counter's size mark by fives.
  `WikiVideoPlanTests.cs`: a page's plan in the factions' shading with the numbers; the shadings and overlays by name,
  case aside, "roles" no film's. `WikiCommandsTests.cs`: `shading=` and `overlay=` read, a bad one answered with the
  choices. **Run** with the tool on the BlackICE master game's 1952 save (`mod=BlackICE GitHub`), Europe, 20 June to 5
  July 1941, every five days: the defaults wrote the same text and the same four PNGs to the byte as the tool built
  before the choices; the political painted every country its own colour, the Soviet Union dark red and Germany
  grey-green; the mixed the same paler, Germany, Italy and the Soviet Union less faded than Sweden, Turkey and Iran; the
  counters 684 to 882 a frame in the factions' shading, 721 to 947 in the mixed (before the merging of 8 December).
  Not seen in the client that day; seen since (below).
- **The look** (8 December 2026; section 4, *The land*, *The lines*, the counters). `WikiVideoLookTests.cs`: a staircase
  of one-texel steps chained into one line whose inner points all lie on the diagonal through the steps' middles, its
  ends kept; an island a closed ring inside its texels, its corners cut; three provinces' lines ending on the one point
  where they meet, and a pair's lines kept once made; a counter 26 pixels in a close view, 23 at 1,050 rows, 20 over
  the world; a side's stacks that would cover each other one counter at the largest's place, its divisions summed,
  another side's never merged, one a counter's width away its own, and no two of a side closer than a counter; stacks
  with room apart, and one at three times the scale. **Looked at in the client** (the BlackICE master game's 1952 save,
  through the Wiki's dialog on the Invasion of Poland's page and its Europe preset; frames read as PNGs beside the game's
  own map of the place, `--mode=political --centre= --zoom=`): Poland on 17 September 1939, the campaign's view 544 by
  306 map pixels - the political map's terrain, its tints, its red country dashes and grey province lines and its
  beaches as the game's own at that zoom, the front a smooth dark curve about Poland, the counters 26 pixels and
  apart; Europe on 22 June 1941, 1,526 by 858 - the near look where the game draws its far paper and country names,
  sharp once drawn at twice its size, and the counters 23 pixels, merged and apart. **Measured** (the debug build, the game's window
  drawing beside): a film's frame 87 to 92 ms in a clip of 15 days of either view to MP4, the Europe frame drawn at
  twice its size included.
- **Moving** (8 December 2026; section 4, *Moving*). `WikiVideoMotionTests.cs`, on a strip of three land provinces, a
  sea, a fourth land fifty pixels on and a fifth two hundred and ten: a leg set out at the heading the record has, then
  straight on from its arrival, eased from its stand and into its last and not through the province between; the record
  keeping none, set out at its arrival before or 96 hours before its own, and the rule's three other cases - the last
  heading toward it, none set after the arrival, others set but none toward it; a counter's share of the way at a mid
  hour, and in a film of a frame every half hour drawn at the frame's exact moment, half an hour before the hour the
  record is walked to, on the line between the unit points and quickening; two divisions on one leg one counter of two
  and a third arriving three hours after one of its own, a stack of two once it arrives; a march stopped never leaving its
  province; a hop between provinces that do not touch glided over its last two hours, a farther move jumped, and a
  division at sea never drawn. `WikiVideoTests.cs`: the Polish division of its record, which arrives on the 4th, on its
  way on the 3rd, its setting out estimated. `WikiVideoTimingTests.cs` is unchanged: the exact moment is only added.
  **Looked at** (the debug build; frames read as PNGs from the MP4s): Poland, 10 to 24 September 1939, a day and 30
  frames a second, the political shading and the counters, `--video-area=2900,1615,360,203`, on the base game's 1940
  save and BlackICE master's 1952 (`--mod=BlackICE GitHub`, no headings, so estimated): four frames in a row moving
  their counters a few pixels each, a stack's mark falling as a counter leaves it, no counter at sea; Europe on
  BlackICE's, 22 June to 22 July 1941, 4 days and 30 frames a second, the factions' shading - before the counters on
  their way were merged with the stacks, the eastern front a heap of hundreds of counters over each other; after, apart
  as the stacks were.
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
- **The three formats, measured** (4 December 2026, the debug build, the vanilla 1942 save, Europe, 1 September to 31
  October 1939, 61 frames at 8 a second, 7.6 s): the **WebM** 6,338,799 bytes, **104 KB a frame**, 47 ms a frame -
  the four threads packing the WebPs beside the drawing, which is what a frame costs anyway; the **MP4** by ffmpeg
  689,928 bytes, **11 KB a frame**, 51 ms; the **PNGs** 66.9 MB, **1.1 MB a frame**, 57 ms. A minute of WebM at 8 a
  second is so some 50 MB, of ffmpeg's MP4 about 5 MB (12 to 13 KB a frame over a whole war, above). Until 11
  December 2026 the dialog's estimate was these figures times the frames; it was far out - BlackICE's Poland at 30
  frames a second came to 35 KB an MP4 frame, three times the figure, and a PNG to 4.5 MB - and is now the encoder's
  own (section 8, *The estimate*), the WebM's and the pictures' not estimated at all.
- **The presets, measured** (11 December 2026, the debug build, BlackICE's 1952 save from the switch; the Poland clip:
  `--video-area=campaign:5336`, 10 to 24 September 1939, 2 days and 30 frames a second, political shading, counters and
  numbers, 225 frames, 7.5 s):

  | preset | film | bytes | made in | estimate by samples |
  | --- | --- | --- | --- | --- |
  | Normal | 1920 by 1080 | 7,906,005 | 13.1 s | 7,220,680 (-8.7%) |
  | Quality | 3840 by 2160 | 18,119,369 | 20.5 s | 16,569,342 (-8.6%) |
  | Low | 1920 by 1080 | 3,340,346 | 14.2 s | 3,174,631 (-5.0%) |
  | Discord, limit lowered to 2,000,000 | 1600 by 900, 30 a second | 1,739,522 | 13.2 s | - |

  The Discord trial (`--video-discord-limit=2000000`): Low's estimate 3.17 MB was over it, the ladder's 900 lines left
  0.045 bits a pixel at 1,958,826 bits a second, and the file came out at 87% of the limit in one packing. Europe, 15 June
  to 15 August 1941 at 4 days and 30 frames a second, the same shading and overlay, 465 frames: Normal 9,258,579 bytes,
  estimated 8,644,254 (-6.6%). Sampling took 1.6 to 3.4 s. Low's estimate from frames drawn at Quality's size came out
  at 2.30 MB against 3.17 MB from its own, so Quality's and Low's samples are drawn apart (`CWikiVideoSampling.Samplings`).
  The clips and a still of each, cropped close at frame 150, were kept outside the repository.
  `WikiVideoPresetTests.cs`: the presets by name and Normal the default; Normal's arguments the list they were, Quality's
  and Low's other only in CRF and speed; Discord offered past nine tenths of the limit and made as Low under it; the
  ladder's film for 7.5 s and for 519 s (960 by 540 at 15), its bit rate, retry and fit, a lower limit carried; its part's
  and passes' arguments; the windows of a short and a long span; the estimate from key and other frames, a cut counted
  at its rate, a span sampled whole its own file; Quality's samples drawn apart from Low's; an MP4's frames read from
  `stsz` and `stss` in either order, a fixed size, no `stss`, and nothing from a file that is none or cut short.
  `WikiCommandsTests.cs`: `preset=` read, a bad one answered with the four.
- **The WebM played** (4 December 2026, that file): ffprobe reads it as `matroska,webm`, VP8, 1920 by 1080, 8 frames a
  second, 7.625 s; `ffmpeg -v error -i x.webm -f null -` decodes its 61 frames with no error, and a frame sought at 5 s
  decodes; mpv plays it through and from 4 s; headless Chromium 158 says `canPlayType` "probably", loads it at 1920 by
  1080 and 7.625 s, seeks to its middle and plays on from there. The MP4 of the same days the same in all four. A frame
  of the WebM looked at: the colours as the MP4's and the PNGs', not turned about. `mkvalidator` is not on this machine.
- **The quit.** A BlackICE game was once seen not to leave after its quit, and the switch then ended the process itself
  20 seconds after it, from a thread of the pool while the engine might still be closing - which could crash at the exit
  and lose its code. That is gone: the quit is the ordinary one. The hang was not seen again in seven BlackICE and vanilla
  exports of 1 to 1,947 frames (4 December 2026), each leaving 0.6 to 0.8 s after the film was written, with that exit
  in place and without it. What once held the process is not established. Since then ffmpeg's process is disposed of
  once the film is closed, and the wash's picture, 5 MB a frame, is let go at once rather than left by the thousand to
  the collector, which runs their finalizers into the engine as it closes. Should it come back, the worklist's *Loose
  ends* says how to look. **Seen again on 8 December 2026 after a making that failed**: a BlackICE export that threw
  out of its frames (an error since mended, a holder asked of province 0) printed *FAILED* and its process did not
  leave; one that wrote its film left as ever. Not looked into; since 9 December 2026 every wait of the making is
  bounded (section 7, *Bounded waits*), and whether that was the hold is not yet seen.
- **Borders that move** (8 December 2026; section 4). `tests/OpenHOI3.Tests/Interface/WikiVideoSweepTests.cs`: a
  province taken from the west swept from its western edge over the march, its field 0 there and 1 at the far side and
  rising across every row, half of it the taker's halfway through, its ring two texels deep, none before and after;
  the field going round a lake; the window from the record - 96 hours before the arrival without `unit_set_out`, the
  hour it set out with it - and, with the film's legs, its counter's leg's set-out and arrival; an encircled province
  closing in from all round; two takers from two sides meeting in the middle; a landing swept from the coast; a drop
  from its middle; a province retaken swept again only once the first sweep ends, never both under way; a window too
  short lengthened to six hours, and a province changing hands with no taker swept for a day after; a handover of four
  provinces of two holders one region swept from the taker's land over `HandoverHours(4)`; a ring taken back where a
  neighbour's sweep ends first; the moving edge one line halfway across, no turn of it over 45 degrees, the line along a
  sweeping province's northern neighbour a front over its taken half alone and none along the taker's own land.
  `WikiVideoLookTests.cs`: the staircase's line on its diagonal but within the relaxing's reach of its ends.
  9 December 2026: the rectangle a sweep sends taken once as it begins and once as it ends; slots taken lowest first
  and given back, four sweeps in two slots; a handover told before its moment, and a region waiting for one of its
  provinces' sweeps, kept their holder's before; the least window three frames' hours, every sweep part-way in two
  frames from every offset. `WikiVideoTests.cs`: Mlawa handed over at a frame whose whole hour is the change's and whose
  moment is before it Poland's, never Germany's and then Poland's again; two others at war in one province two
  counters in their owners' colours in both shadings. `WikiCommandsTests.cs`: `zoom=150%` and `zoom=150%25` taken.
- **Lettered** (8 December 2026; section 4, *Lettered*). `tests/OpenHOI3.Tests/Interface/WikiVideoLettersTests.cs`: men
  rounded to three figures and written short from a million ("1.24M", "1.00M", "10.2M", "124M"); a figure held while the
  men are within three quarters of a unit of it, never flickering about a rounding; a band of land lettered level, as
  high as it is thick less its margins and inside it, and capped at the most, the place nearest its middle kept; a band
  at 30 degrees lettered at 30, a level line there under half its size; an upright strip turned 60 degrees, no more; a
  round land lettered level, and a province too small for 16 pixels of 1080 not at all; a line kept from frame to frame
  by the land it shares, gliding half way to its new place, the first frame's whole and a new one faded in at its
  place, one no army matches faded out where it was and let go; two of a side each matched to the land it keeps as
  their sizes swap; nothing lettered over the land kept clear; the ink a darker shade and the spacing growing with the
  size. `WikiVideoTests.cs`: the counters the counters' overlay's, no figures, and on the war's third day the two armies'
  men rounded, "51,500" and "40,000", in the others' amber. `WikiVideoPlanTests.cs` and `WikiCommandsTests.cs`: the
  overlay named `counters-and-numbers`, and so offered. **Looked at** (the debug build, the BlackICE master game's 1952
  save from the switch, frames read as PNGs and an MP4's frames): the Invasion of Poland (`campaign:5336`), 3 to 17
  September 1939 a frame a day, in the political and the factions' shadings - Poland's "1.08M" across the country under
  its counters, Germany's "2.02M" over its west and East Prussia's "599,000"; by the 17th Poland split into "620,000"
  facing Germany and "91,000" facing the Soviet Union, turned along their land, and Germany's "3.31M". Europe, 22 June
  to 15 August 1941 a frame a day and 22 June to 22 July at 4 days and 30 frames a second, the factions' shading: the
  Soviet Union's "8.73M" across Russia, the Axis's "8.48M" to "9.41M" over Germany and Poland - read through the
  densest counters only with care - Spain's "365,000" turned 24 degrees, the Axis in Libya's "679,000"; every line still
  from frame to frame, its figure changing by its third figure.
- **Looked at** (8 December 2026, the BlackICE master game's 1952 save, `--mod=BlackICE GitHub`, 30 frames and a day a
  second, MP4): Poland, `--video-area=2810,1560,544,306`, 10 to 24 September 1939, in the political shading with nothing
  over the land and in the factions' with the armies' men - 136 sweeps; the German front eating into Poland's west a
  little every frame and the Soviet red coming in from the east after the 17th, the edges smooth curves with the front
  drawn along them, the borders of land swept the taker's. The east, `--video-area=2900,1560,600,338`, 22 June to 6
  July 1941, both ways - 95 sweeps; the Axis grey moving into the Soviet Union frame by frame. Frames read as PNGs,
  enlarged: the front's curves smoother than the day before's chains (the relaxing), and short red country dashes, seen
  inside land just swept, gone once the rings were given back. **Measured** (the debug build, the game's window not
  drawing): 26 to 34 ms a frame in all, of which the land's colours and borders put into the surface's views 13 to 14 ms
  - the second view's colours, borders and the sweeps' raster 6.4 to 7.2 ms of that - and the record's walk with the
  sweeps' lines 1 ms, 6 to 7 with the armies' men; planned in 20 to 28 ms. A whole war's planning in the tool
  (`savecheck.md`, `video`, `sweeps=1`): BlackICE's Europe, 1 September 1939 to 8 May 1945, 6,440 sweeps in 447 ms,
  11.7 MB of fields and rings, at most 49 under way at once.

## 8. In the game

Proposed here on 4 December 2026, for a campaign, a region or the whole war: the same film, made from the Wiki while a
game is played. The windows are the Wiki's own, drawn with Dear ImGui, their words through `w.Text` (`WIKI_VIDEO_...`).

**Where.** *Share* in the Wiki's menu, after the cards (`CWikiWindow.DrawVideoItems`): **one item on every page**, *Save map
video…* (`WIKI_VIDEO_MENU`), which opens the dialog filled for the page (*Filled for the page*, below). Its tooltip
says what it opens with - "The map as a film, a frame every few hours of the war, over this war's area and days, made from the record with the game
paused. Region and days can be changed before saving." on a war's page with a map, the same with "this campaign's" on
a campaign's, "over Europe and the whole playthrough … ; this page's map can be chosen as the region" on another page
with a map, and the plain Europe sentence on the rest - and while it is greyed, why: a video being made, a game
between several machines, which a film would stop for everyone, or nothing a restricted reader may be shown (below).
Until 4 December 2026 there were two items, *Export this war (or campaign) as a video* and *Export a video of a
region…*, opening the same dialog filled two ways, the tooltip read by the last item only.

**Under the Wiki's rule on intelligence** (12 December 2026; `wiki.md`, section 10). A film draws every division and every
change of hands from the record, whoever's; so where the rule restricts the reader - fog of war on, a
country played, not the end-of-game screen (`CWikiAccess.FullAccess`) - a film ends **a year before the game's day**, the
longest the espionage's lag holds foreign history back, and shows only what the reader would know in full.
- The last hour is that day's last (`CWikiVideoPlan.LastHourFor`, `RestrictedDays`, 365 days, the game's year): on
  10 October 1940, 10 October 1939 to its 23rd hour. The plan's `RecordTo` is cut to it, so the day boxes' *Whole
  playthrough* and a war's or a campaign's own days end there, and a day typed past it is cut to it as a day past the
  record's end is. A war or a campaign begun after it is filmed as any other page, over Europe.
- The dialog says it where the record's span was said: "The record runs from $FROM$; the game's rule on the Wiki's
  intelligence shows a video of it only up to $TO$, a year before today." (`WIKI_VIDEO_RECORD_SPAN_INTEL`).
- **With nothing left to show** - a record younger than a year, the cut before its first day (`CWikiVideoPlan.HasDays`) -
  the menu's item is greyed, its tooltip "The game's rule on the Wiki's intelligence shows a video of the war only up to
  a year before today, and the record is not yet a year old." (`WIKI_VIDEO_NO_DAYS_INTEL`), the dialog is not opened,
  and a URL command's `video` answers with the same sentence.
- The making is cut again whatever asks for it: `CWikiVideoExport.Until`, a required property, is the plan's for the
  dialog, a command and the estimate's samples, and for `--export-video` worked out for the save's country played (none
  for a game nobody plays); one with nothing to show fails, "the game's rule on the Wiki's intelligence shows a video only
  up to $DATE$, a year before the game's day, and the record begins after it" (`WIKI_VIDEO_FAILED_INTEL`), and one cut
  prints the day it ends by.
- **What is not cut**: the area of a war's or a campaign's own fighting (`CWikiVideoFit`) is fitted to all of it, after
  the cut too; and the sweeps of a change of hands are planned up to `CWikiVideoMotion.EstimateHours` (four days) past
  the film's last hour, so a border moving on the last frames may be drawn from up to four days beyond the cut.

**The dialog**, *Map video* (`src/Screens/CWikiVideoDialog`; what it holds and checks, `CWikiVideoPlan`):
- **Of:** what the film is called, on a war's or a campaign's page: the page's title while its own area or a custom one is
  the region, else the preset's name. There whatever the region (16 December 2026; until then only with the page's own
  area): a line come or gone moved the map under a pointer drawing on it;
- **the region**: the page's own map - *This campaign's area*, *This war's area*, or *Around this page's map* - where it
  has one, then the presets of section 1 (Europe, Eastern Europe, the Mediterranean, Asia, the Pacific, the world), and
  *Custom area…* (*The picker*, below);
- **the zoom** (`WIKI_VIDEO_ZOOM`, "Zoom"; 8 December 2026, section 1), a slider from 50% to 200%, 100% at first, the
  region zoomed about its middle (`CWikiVideoPlan.Zoom`); its tooltip (`WIKI_VIDEO_ZOOM_TIP`) "Closer or wider about the
  region's middle: 200% shows half its width, 50% twice. 100% is the region as chosen." Filled afresh for each page, as
  the region is; one out of bounds (typed with Ctrl+click) refused by Save, "The zoom is from 50% to 200%."
  (`WIKI_VIDEO_BAD_ZOOM`);
- **the map** of what the two give, on which an area is drawn (*The picker*, below);
- **the first and last day**, written `1939-09-01` (or `1939.9.1`), with *This war's days* (or *This campaign's
  days*), on such a page, putting back its own span and speed (`CWikiVideoPlan.SubjectSpan`), and *Whole playthrough*
  the record's first day and the game's; the record's span is said under them, and a film is cut to it;
- **the days a second** (`WIKI_VIDEO_SPEED`), 1 to 30 on the slider (to 60 typed);
- **the frames a second** (`WIKI_VIDEO_FPS`, "Frames a second"; 8 December 2026, section 4, *The frames*), 1 to 60 on
  the slider and to 120 typed (Ctrl+click), 30 at first; its tooltip (`WIKI_VIDEO_FPS_TIP`) "Each frame shows the war
  some hours after the last: 24 × days a second ÷ frames a second. As many frames as days a second makes a frame a day.
  Ctrl+click to type up to 120." Kept for the session as the shading and the overlay are; and the length worked out
  under the two (`CWikiVideoPlan.LengthText`, `WIKI_VIDEO_LENGTH`): "229 frames, one every 6.4 hours: 0:08 of video,
  1920 by 1080, without sound." - "one a day" where the two are alike, "one every 1.5 days" where a frame is longer
  (`WIKI_VIDEO_EVERY_DAY`, `_DAYS`, `_HOURS`); for the pictures (`WIKI_VIDEO_LENGTH_FRAMES`) "229 pictures, one every
  6.4 hours, 1920 by 1080.". Until 8 December 2026 the days a second were the frames a second, and the line said "A
  frame a day, 61 in all: 0:08 of video at 8 days a second, …";
- **the shading** (`WIKI_VIDEO_SHADING`, "Shading"): *Mixed*, *Political* and *Factions*, the Wiki window's own mode
  buttons' words and tooltips (`WIKI_MAP_MODE_MIXED`, `WIKI_MAP_MODE_POLITICAL`, `WIKI_MAP_MODE_FACTIONS` and their
  `_TIP`s) - but the mixed one's, whose "the page's own in red" a film has none of: `WIKI_VIDEO_SHADING_MIXED_TIP`, "The
  political colours, paler: a country in a faction or at war a little, a neutral more." It starts on *Factions*;
- **what is drawn over the land** (`WIKI_VIDEO_OVERLAY`, "Over the land"): *Numbers* (`WIKI_VIDEO_OVERLAY_NUMBERS`,
  "Each army's men written large over its land."), *Counters* (`WIKI_VIDEO_OVERLAY_COUNTERS`, "A counter where each
  side's divisions stand in a province, its size mark by how many there are."), *Counters and numbers*
  (`WIKI_VIDEO_OVERLAY_COUNTERS_AND_NUMBERS`, "The counters, and under them each army's men lettered large onto the
  land it holds, as an atlas names a country."; 8 December 2026) and *Nothing*
  (`WIKI_VIDEO_OVERLAY_NOTHING`, "The land, its borders and the front alone, with the date, the caption and the
  legend."), each with its tooltip (`..._TIP`), over the list and the box. It starts on *Numbers*. The two, and the frames a
  second, are kept for the session, the last chosen offered when the dialog is opened again, on any page - they hang on
  none, where the region, the days, the days a second and the format are filled afresh for each page;
- **the format**: *WebM video (built in; plays in browsers, Discord, YouTube, VLC)*; *MP4 video, H.264 (ffmpeg;
  smaller file)*, or *(Windows' encoder; smaller file)*, or, with neither, greyed as *MP4 video, H.264 (needs ffmpeg)*;
  and *PNG pictures in a folder, one a frame (for editing; not a video)* ("one a day" until the frames a second). It starts on the MP4 where ffmpeg makes it,
  else on the WebM - Windows' encoder, not yet run on Windows, only where it is chosen (`CWikiVideoEncoders.Default`).
  For an MP4 by ffmpeg, **the compression** under it (`WIKI_VIDEO_PRESET`, "Compression"; 11 December 2026, section 1,
  *The presets*): *Quality*, *Normal*, *Low* and *Discord (under 20 MB)*, each with a tooltip of what it gives and what
  it costs (`WIKI_VIDEO_PRESET_..._TIP`), kept for the session as the shading is, *Normal* at first; *Discord* greyed
  where Low's estimate already fits, its tooltip "Low already fits under Discord's 20 MB - about 3.2 MB - and looks
  better: choose Low." (`WIKI_VIDEO_PRESET_DISCORD_FITS`), and offered while Low's estimate is not known yet. With
  Quality the length's line names 3840 by 2160; with Discord a line says its film, "For Discord: 960 by 540, 15 frames a
  second, 280 kilobits a second." (`WIKI_VIDEO_DISCORD_FILM`). While a Discord film is packed after its frames the
  making's window says "Packing for Discord: pass 1 of 2." (`WIKI_VIDEO_DISCORD_PASS`, `_AGAIN` for a second packing),
  and one cancelled "Cancelled: a film for Discord is packed only once every frame is drawn, so nothing was made."
  (`WIKI_VIDEO_CANCELLED_DISCORD`).

  **The estimate** (11 December 2026; `CWikiVideoEstimator`, `CWikiVideoSampling`, `CMp4Frames`): for an MP4 by ffmpeg,
  "About 7.2 MB." for the preset chosen, measured by the encoder itself. Once the dialog's choices have stood still 0.6
  s and no hours run, eight windows of half a second's frames (4 to 30), spread evenly over the span - the whole span as
  one where it is no more than eight windows' worth - are walked from the record, their sweeps planned, drawn off-screen
  as the film's frames are and piped to one ffmpeg packing them with the chosen preset's settings and Low's at once,
  each window a short MP4 in the system's temporary folder; each frame's bytes and kind are read from the MP4's index
  (`stsz`, `stss`) and the files let go. The film's bytes are its key frames - one every 250 frames, x264's own
  interval, and as many more as the windows made beside their first - at the windows' key frames' mean, the rest at
  their other frames' mean, and 16 bytes a frame of index; a span sampled whole is its own file's bytes. Quality's
  windows are drawn at its size and Low's apart at the film's. Meanwhile the dialog draws on and says "Estimating the
  size: packing a few moments of the film…" (`WIKI_VIDEO_ESTIMATING`), and **the clock is held** - the record must not
  change under the windows - and given back as it was after (`CPace.PauseByItself`, `ResumeAfter`); choices changed,
  the dialog closed, another format chosen or Save pressed stop the samples - **and so does any frame the dialog does
  not ask for the estimate** (`CWikiVideoEstimator.EndFrame`; since 12 December 2026): days that are no dates any
  more stopped the asking and not the samples, which then held the clock with nothing to take them in. Each preset's
  estimate is kept for the
  session by the choices it hangs on - region, page's view, zoom, days, speeds, shading and overlay, **and the frames
  they make** - so going back to
  them, or to a preset already sampled beside another, asks nothing (in the client on BlackICE's Poland: Normal's and
  Low's in 16 s, then Low, Discord and Normal again at once). The frames are in the key because a span is cut to the
  record: days that run past the game's own name a longer film as the game goes on, and until 12 December 2026 the
  shorter film's estimate stood for it - and decided whether Discord was made as Low. One that fails says so
  (`WIKI_VIDEO_ESTIMATE_FAILED`), **for the choices and the presets it sampled alone**: Quality's failure does not
  stand for Normal's and Low's under the same choices, as it did. A sampling stopped half way may leave its folder in
  the system's temporary folder while its ffmpeg still holds a sample open; the folder is tried again about once a
  second until it goes. Discord's own estimate is its
  aim, 92% of 20 MB; Windows' encoder's is its bit rate. **A WebM's and the pictures' sizes are not estimated**: a frame
  of either is a whole picture, its bytes as far apart as the land it shows - 64 KB to 104 KB a WebM frame measured
  (section 7), a PNG 1.1 MB on the vanilla map and 4.5 MB on BlackICE's Poland - too wide to choose by. **A WebM of
  more than 7,800 frames** (`CWikiVideoEncoders.LargeWebmFrames`, `WarnsLarge`) - half a gigabyte at the least frame
  measured - has a muted line (`WIKI_VIDEO_WEBM_LARGE`): "A WebM keeps every frame whole, so this many frames make a file
  of hundreds of megabytes or more: an MP4 is many times smaller, or choose fewer frames a second." - a whole war at 8
  days and 30 frames a second is some 8,600 frames. Said, never refused. Until 11 December 2026 every format had a
  figure a frame times the frames (section 7), and the WebM was warned of past 500 MB by it;
- **the file** - *Folder* for the pictures - below the player's folder in `openhoi_wiki/`, beside the Wiki's saved pages:
  the title and the days with the format's extension, `Polish campaign 1939-09-01 to 1939-09-29.webm` - a film with no
  title `Video` (`WIKI_VIDEO_FILE_STEM`), as the save dialog's name where none is typed - " (2)" and on
  where one of the name is there already, so that nothing is written over. A format chosen puts its extension on the
  name, typed or not; a `.webm` or `.mp4` typed chooses its format. On *Save* a name of neither is refused - "A video's
  name ends in .webm or .mp4. For pictures in a folder, choose PNG under Format." - but a name of no extension where
  the pictures are chosen, which is made their folder; and a `.mp4` with no encoder here is refused, "No MP4 encoder
  here: choose WebM, or install ffmpeg." **Nothing becomes a folder unasked**: until 4 December 2026, with no ffmpeg,
  the dialog offered a folder of PNGs, said "ffmpeg was not found, so the frames will be written as PNG pictures into
  a folder", and made a film's name typed that folder. A name typed with no folder goes into
  `openhoi_wiki/`; one inside the install is refused, its links followed both ways - a link to the install from outside
  it, or the install's path reached through one (`CWikiVideoPlan.Inside`, `Real`). **A name typed is never written over
  either** (`CWikiVideoPlan.Free`, 2026-12-04): a film there, or a folder of frames with anything in it, is
  given " (2)" and on as the name offered is, before a film's extension - `war (2).mp4`, `frames (2)/` - and the window
  says where it went; an empty folder is used as it is. **A film chosen in the system's save dialog** (`wiki.md`, section
  5) is written to the path chosen, as every other saving of the Wiki is: the dialog asked before a file there was
  chosen, so that file is taken away as the making begins (`CWikiVideoPlan.Replacing`, 2026-12-06; until then it was
  given " (2)" too).

**The picker** (16 December 2026, asked for that day; `CWikiVideoDialogPicker`, its rules `CWikiVideoPicker` and
`CWikiVideoBox`, its scene `CWikiVideoWorld`). Under the zoom stands a map of the world, the part the film will show clear
and edged, the rest shaded - whatever the region and the zoom, worked out by the one function the export frames its film
by (`CWikiVideoFit.Framed`), so that the two cannot part. A region past the map's edge, the Pacific's, is marked at both
ends (`CWikiVideoBox.Columns`).
- **An area of one's own is drawn on it with the mouse.** Over a preset's or the page's region any drag draws one. Once it
  is the player's own, a drag inside it moves it, one of a corner sizes it - the corner across stays - and one beside it,
  or with Shift anywhere, draws another. A click that is not dragged changes nothing. *Custom area…* in the list of
  regions (`WIKI_VIDEO_AREA_CUSTOM_CHOICE`) gives the one drawn last, kept for the session, or else makes the region there
  is the player's own to move and size.
- **It is always the film's shape**, 16:9 (decided that day), so that the film shows exactly what was drawn; **never
  across the map's edge**, as the counters and the words are placed by the map's own pixels; and no smaller than a fitted
  area, 8% of the map's height (`CWikiVideoFit.LeastShare`).
- **Drawing sets the zoom back to 100%.** Zoomed after, the area shown is the zoomed one, and taking hold of it makes the
  zoom part of it.
- **It is the plan's region as the text a box is typed as** (`Region`, `x,y,width,height`), so the export, the estimate and
  what its figures are kept by take it as they take `--video-area=`'s. A war's or a campaign's film keeps the page's name
  over it; any other is called *Custom area* (`WIKI_VIDEO_AREA_CUSTOM`).
- **The wheel** brings the map closer about the pointer, to eight times, and the right button pulls it. A region chosen
  comes into view: close about one narrower than a fifth of the map, the whole map for a wider.
- **The land is in the political colours as it was held on the film's last day**, never past the film's last hour - so
  under the fog of war a year before the game's day, and the map shows nothing the film would not. Made again as that day
  is changed, in 3 to 4 ms on BlackICE's save of June 1941; drawn once by the Wiki's own map renderer, at 1,080 rows.
- The estimate waits while an area is being drawn.

**Seen in the client** on 16 December 2026 with the mouse's own events (`--click`), BlackICE's save of 14 June 1941: an
area drawn over Eastern Europe, moved, sized by two corners - the corner across the same to the pixel - the wheel, the
Pacific's two ends, the world, a custom area at 150% and 50%, the list; and three frames filmed of the area as drawn, the
film's view the picker's figures. The first such run found the *Of* line's fault, above. **By its tests alone**: the right
button's pull and Shift, which `--click` has no drag for; an MP4's estimate with a custom area, this machine having no
ffmpeg.

**Filled for the page.** A campaign: its area, from its first battle's start to its last's end, or to the game's day
while one is still fought - its page's dates. A war: its area, from its declaration (`war_started`), or the record's
first day where it was under way before, to its end (`war_ended`) or the game's day - its page's. Any other page: Europe,
the whole playthrough, its map offered.

**A campaign's or a war's area hugs its fighting** (8 December 2026; `CWikiVideoFit`). Its **ground**: a campaign's, its
land battles' provinces and every province that passed between its war's sides from its first battle's start to its
last's end (or today), joined into pieces - provinces two steps apart or nearer, by their neighbours, one piece
(`CWikiWarMap.Pieces`) - the pieces holding one of its battles kept, the largest and those at least a quarter of it, so
that ground taken in the same war elsewhere at the time is left out; a war's, its land battles and the provinces passed
between its sides over its days, its main pieces as its own map's (`CWikiWarMap.Ground`, `Main`). The view is the box of
those provinces' shapes grown by **8% of its larger side** on each side, at least **8% of the map's height**, no wider
than the map, and shaped to 16:9 about its middle. *Measured* on BlackICE's 1952 save (the savegame tool,
`area=campaign:5336`): the Invasion of Poland, 109 battles on 89 provinces, fought over 128 provinces from 3,016 to 3,159
across and 1,634 to 1,774 up, framed as 307 by 173 map pixels - the least height - from the Oder to the Bug; the War of
German Aggression (`war:5`), fought from the Atlantic to Asia, 2,866 by 1,612. Until then the area was the page's first
map's view grown by a quarter of its larger side on each side, at least 9% of the map's height: a campaign's map is
drawn about its battles with a margin of its own, and a war's with half its ground's size on each side and 3:2, so a
film showed some twice to three times the fighting's width, and a campaign's could run from the Low Countries to the
Volga. A page with no campaign's or war's ground - any other page's map, *Around this page's map*, or a record with no
map - still frames its first map so (`CWikiVideoPlan.Frame`): its infobox's, else the first strip's or slider's in its
sections. A view that shaping would make taller than the world preset's rows (10% to 93% of the map's height) - a war
fought across the world - is cut to those rows and its sides with them, about its middle, rather than show bands of no
map above and below. The zoom (above) is applied to whichever region is chosen. The speed is 8 days a second, but a film of fewer than 96 days is slowed so that it
lasts about 12 seconds - the days over 12, two at the least: the Polish campaign's 29 days at 2 a second, 14.5 seconds.
The film is 1920 by 1080 with captions held 2.6 seconds, as the switch's are by default, at the frames a second last
chosen - 30 at first.

**Making it.** *Save* checks what was typed (a day that is no date, the last before the first, days outside the record,
a speed or frames a second out of bounds, no file, a name of no format or one nothing here writes) and pauses the clock as a player's pause
does. From then until the video is done or
cancelled the Wiki **holds the clock** (`CWikiWindow.HoldsClock`): the session starts no hour and runs no order
(`CSession.StartHours`), and a player's resume is taken back at once - in a game of one machine only, the one a video is
made in: the hold is asked after no network, so that between machines it could neither stop a client's hours, which
are the host's, nor pause every player from the host. The making begins on the first frame no hours run,
those in flight collected, and each frame is made only while `CSession.GameBusy` is false - a page the Wiki makes
meanwhile, beside the frames, is waited for. It draws as section 6 does, off-screen through `CWikiMapMirror`, while the
game's own window draws on. A window, *Making the video* (*Saving the pictures*), shows the title and the path, a bar
of the frames done of all, the day reached, and *Cancel*; at the end it names what was written, its length and its
size - *Saved: …/Europe 1939-09-01 to 1939-10-31.webm (0:08, 6.3 MB)*, or *Saved 61 pictures in … (67 MB)* - or
*Cancelled after 12 frames. What was made is in …* - a film cancelled is closed as far as it got; one cancelled or
failed before its first frame leaves no empty file (`CWikiVideoPlan.DropEmpty`), and says *Cancelled before its first
frame: nothing was made.*, naming no path (`CWikiVideoPlan.Made`; until 4 December 2026 a 0-byte WebM was left, named
as what was made, and the next was " (2)") - or *Not saved:* and
why, with *Open folder*, *Copy path* and *Close*. **The game is left paused.** Vsync is given back as the player had it. The game left while a video is being made
stops it, the film closed as far as it got: the export's `_ExitTree` gives vsync back and lets ffmpeg finish what it was
handed then and there, since a node freed with the game never comes back from the wait it was in; and after every wait
the making asks whether it was cancelled, left the tree or freed before it touches a picture again - it once read a
freed picture back, left vsync off and ffmpeg waiting. **The off-screen view is let go however the making ends** -
written, cancelled, failed, the game left (in `_ExitTree` too) or an exception thrown out of it: a `CMapMirror` stays
in the surface's list, with its lookups, fog and materials, until it is freed, and one left there was held until the
surface was made again (until 2026-12-04). Nothing of the game is changed and nothing is written into the
install: the record and the game are read, the map's surface lent to an off-screen view of its own.

**Scripted** (`--wikitry=`, `CWikiWindow.Try`): `video:area=2800/1407/745/419` sets a custom area, its figures parted by
slashes; `video` opens the dialog for the page shown; `video:region=east,from=1941-06-22,to=1941-09-30,speed=8,fps=30,format=webm,file=PATH`
sets its boxes (`format=` is `webm`, `mp4` or `png`; `fps=` the frames a second, `shading=` `factions`, `political` or
`mixed`, and `overlay=` `numbers`, `counters`, `counters-and-numbers` or `nothing`, the three kept for the session as the dialog's are; `zoom=`
the zoom in hundredths, `150` or `150%`; a speed, frames a second or zoom out of bounds refused by Save as the dialog's
are; `preset=` `quality`, `normal`, `low` or `discord`, kept for the session), and `video:days` presses *This war's
days*; `video:estimate` prints the estimates the dialog holds for its choices, "not yet" while their samples are drawn
(the steps wait while they are, as the clock is held); `video:export`
presses Save and `video:cancel` Cancel; `video:leave` frees the making's node mid-way, as
leaving the game does, for what it leaves behind to be looked at - it tells how many off-screen views the map's
surface holds then and a quarter of a second after (`CMapSurface.MirrorCount`); `video:snap=PATH` saves a picture of the screen;
`shot:PATH` does so as an ordinary step. While a video is made the steps wait, but `video:snap=`, `video:cancel` and
`video:leave`; a
`--screenshot=` waits for the video too - its ten seconds of settling counted from the last frame the steps or the
video held the game - and gives up after five minutes in all, telling what still held it and quitting with 3, no
picture written.

**Checked.**
- The fitting and the zoom (8 December 2026), `WikiVideoPlanTests.cs`: one province's box grown by 8% of its larger side,
  held to 8% of the map's height and widened to 16:9, two provinces' box grown and widened, a province not drawn no
  fighting and none at all no view; a view zoomed to 200% half as wide and high about its middle, to 50% twice, past the
  map's width held to it and cut to the world's rows; the zoom's bounds, `150%` taken as 150, and Save refusing 201; an
  area naming a campaign or a war, none framed with no map. `WikiCommandsTests.cs`: `zoom=` taken from 50 to 200 and
  refused at 49, 201 and a word. `WikiVideoLookTests.cs`: a counter 17 pixels in a campaign's view, 15 at 1,050 rows,
  13 over the world; no plate and no figure for one division, one plate for two and two for more, the figure as written;
  a plate's shift a fifth of the counter, three pixels at the least. `WikiVideoTests.cs` and `WikiVideoMotionTests.cs`:
  a division's counter alone of one, two on one leg a stack of two.
- **Looked at** (8 December 2026, BlackICE's 1952 save from the switch, `--video-area=campaign:5336`, the political
  and the factions' shadings with the counters): the Invasion of Poland framed from the Oder to the Bug, Poland filling
  the picture where a frame made in a game before showed the Low Countries to the Volga; the counters some
  two thirds of their size before, a province several counters wide; each stack's plates and figure read at the film's
  size, "2" to "13", and a single division's plain; at a zoom of 150, 205 by 115 map pixels; a film of 1 to 20
  September at 2 days and 30 frames a second, 300 frames, the stacks parting and joining as they move; Europe on 22
  June 1941, 16-pixel counters with figures to "48" along the new front, where the figures of stacks side by side
  touch.
- `tests/OpenHOI3.Tests/Interface/WikiVideoPlanTests.cs`: a war's page filled with its own map framed, its declaration
  to its end, slowed as it is short, and to today while it is fought; any other page with Europe and the whole
  playthrough, its map found in a fold; the framing's margin, floor and shape; the checks on what was typed; a film's
  name and " (2)"; ffmpeg found on a path; the install refused. `WikiVideoPathTests.cs`: a film typed over one there
  given " (2)" and " (3)"; one chosen in the save dialog over one there kept, the old file taken away, and a folder of
  its name never taken away; a folder of frames used while empty and given " (2)/" once it holds one; ffmpeg's arguments
  with `-n` and no `-y`, a path of quotes, spaces and a `-y` of its own its last argument whole; the install refused
  through a link to it and when named through a link of its own; the switch's path (`Switched`) refused in the install
  and below it, kept while free, and given " (2)" over a film and " (2)/" over a folder holding a frame. The formats
  (`WikiVideoPlanTests.cs`): `.webm` and `.mp4` by their extensions, a folder only with a slash or where the pictures
  are chosen, `.mkv`, `.gif` and a bare name refused; a `.mp4` with no encoder refused with its reason, made by ffmpeg
  or by Windows' encoder; the dialog starting on the MP4 only where ffmpeg makes it; a typed path given the format
  chosen after; the estimates and the sizes' words; a war's own days kept for *This war's days*.
  `WikiWebmTests.cs`: a film of 20 frames read back element by element - the header's DocType, the Segment's size to
  the file's end, the SeekHead's three places, a Duration of 2,500 ms, the one `V_VP8` track of the frames' size, three
  Clusters of 8, 8 and 4 key frames at their times with the data as handed over, a cue to each; a film never finished
  holding its whole seconds with the Segment's size unknown; frames of another size or not key frames refused; the
  VP8 frame lifted out of a plain WebP and an extended one past an odd chunk, none out of a lossless one or a cut one;
  sizes in the fewest bytes and a Void filling its room; NV12 of white, black, red and blue in BT.601's limited range.
- **Tried, the formats** (4 December 2026, the vanilla 1942 save in the client, `--screen=wiki:wiki://war/1` and
  `--wikitry=` steps; pictures looked at): the Second Italo-Abyssinian War's dialog opened as *Map video*, "Of:" the
  war, its area, 1936-01-01 to 1936-05-03, *This war's days* beside *Whole playthrough*, "0:16 of video at 8 days a
  second", the MP4 by ffmpeg chosen and "About 1.5 MB."; `x.gif` typed and saved - refused with "A video's name ends
  in .webm or .mp4 …", nothing written; the WebM chosen and saved - 123 frames, 39 ms a frame, 7.9 MB (64 KB a frame:
  the Horn of Africa packs smaller than Europe, so the estimate of 104 KB a frame said 13 MB), decoded cleanly, and the
  end "Saved: …dlg.webm (0:16, 7.9 MB)"; the Save menu (`--wikitry=savemenu`) with *Save map video…* its one video
  item. Run again with ffmpeg off the `PATH`: the MP4 chosen shows "MP4 video, H.264 (needs ffmpeg)" and Save says "No
  MP4 encoder here: choose WebM, or install ffmpeg." `--export-video=x.mkv` from the save: refused with the same
  sentence as `x.gif`, exit 1. The hover tooltips and the greyed item in the open list were not seen: the library's
  window does not take `--click=`'s pointer (`wiki.md`, *Trying it*).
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
- The figures are level; the scene's label carries an angle for text laid along a front, which the overlay draws, but
  nothing yet works one out for them. The lettered lines (section 4, *Lettered*) are turned but straight.
- Men a day are interpolated; a daily record table (`wiki.md`, section 5a) would be needed only if it looks wrong.

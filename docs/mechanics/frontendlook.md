# The front end's look: a mod's loading slideshow, title music, main menu scene and lobby's arrival

**Ours, all of it**: an enhanced game's only (`docs/enhanced.md`, *The shape*), asked for by the user on 2026-12-16 for
BlackICE - "a mix of cyberpunk and CoD: World at War", the start of a rework of every screen. Nothing of it is in the
original, and **nothing of it touches the game**: it is drawn and heard, and is in no game state, save, hash or command.
A mod that declares none of it gets the original's loading screen, title theme and main menu exactly as
`loadingscreen.md`, `music.md` and `frontend.md` give them.

Where the features live:

| | |
| --- | --- |
| the file | `interface/openhoi/frontend.txt` of the mod, read in an enhanced game alone (`Content/Frontend/CFrontEndLookReader`) |
| the loading slideshow | `Interface/Loading/CSlideshow` (which pictures and how far a fade is), `src/Loading/CLoadingPicture` |
| the title music | `Interface/Music/CTitleCue` (the parts), `src/Audio/CMusic` |
| the main menu's scene | `Interface/Frontend/CLightning`, `CEntrance`; `src/FrontEnd/CMenuScene`, `MenuSceneLayer.gdshader` |
| button looks | `interface/openhoi/buttons.txt` (`Content/Frontend/CButtonLookReader`); `src/Gui/CButtonLookParts`, `Glass.gdshader` |
| the lobby's arrival | `Interface/Frontend/CLobbyArrival`; `src/FrontEnd/CLobbyEntrance`; the camera's lean `Interface/Map/CMapSurfaceCamera` |

## 1. The file

`interface/openhoi/frontend.txt`, in the folder the original never opens (`reversing/findings/FINDINGS-guifolders.md`).
Four blocks, each optional, **each taken from the frontmost layer whose file has it**, so a submod that only changes the
music writes only `title_music`. A key the engine does not know is reported in the validation log and passed over; a
figure out of its range is reported and held to it. Times are seconds, and may have decimals; places are the `.gui`
files' pixels, on the canvas 1080 high (`interface.md`). A path is relative to the layers, as a `.gfx` file's
`texturefile` is, and looked for through them.

    loading_slideshow = {
        folder = "gfx/loadingscreens/openhoi"   # every .dds, .tga, .png and .jpg in it, over the layers
        hold = 2                                # seconds from one picture's start to the next's
        fade = 0.7                              # seconds of each crossfade, within the hold
        order = shuffled                        # or "name"
        carry_on = yes                          # each loading screen goes on where the last one stopped; no, where not said
        groups = { ... }                        # pictures a shuffled order keeps apart, section 2
        line = { ... }                          # where the line is written, section 2
    }

    title_music = {
        file = "music/openhoi/title.mp3"
        drop = 43                               # where the menu's part begins
        fade_out = 0.6                          # how long the loading's part takes to go
        intro_loop = 0                          # where a loading longer than "drop" goes back to
        hit = 44.56                             # where the menu's entrance begins; the drop where nothing is said
    }

    main_menu = {
        quick_start = no
        hide = { tutorial_button credits_button gg_micro_button toggle_quick_normal }
        scene = { ... }                         # section 4
        entrance = { ... }                      # section 5
    }

    lobby = { ... }                             # the lobby's arrival, section 7

## 2. The loading slideshow

**A theme of the declared interface may have its own** (`uilanguage.md`, section 8): another `loading_slideshow` with `theme = <name>` in it is shown,
whole, in place of the one that says none while that theme is the player's choice, read from his file as the loading screen comes up.

Where `loading_slideshow` is declared, **every loading screen** - the program's start, entering a game, the return to the
menu - shows the folder's pictures one after another by the clock, in place of the original's stepping by lines
(`loadingscreen.md`, sections 1 and 3, which still hold for everything else: the strip, the line and its font).

- **The pictures**: every file of the folder ending `.dds`, `.tga`, `.png`, `.jpg` or `.jpeg`, case aside, over the
  layers, one a name. `order = name` shows them in the order the folder lists them; `shuffled`, the default, in an order
  drawn afresh for each loading screen, never starting with the picture the last loading screen ended on. The draw is the
  process's generator, never the game's (as the music's is, `music.md`, section 2.2).
- **The clock**: each picture holds, then the next fades in over it for `fade` seconds at a share that rises from 0 to
  1, smoothed (3*s*² − 2*s*³), `hold` seconds from one picture's coming to the next's. After the last it goes round to the
  first. `fade` is held to `hold`; `hold` is at least 0.25. A fade is moved on by each frame's time, a frame counted
  at no more than 0.05 s, so that a frame that comes late stops it and never jumps it; a picture's hold goes by the clock,
  a long frame counted whole, so that the next is due on time.
- **Groups kept apart** (`groups`, 2026-12-25; the user of BlackICE's second theme: "it's only one side"): pictures of one kind, by the names
  of their files, with the extension or without, case aside:

      groups = {
          germany = { load_03_german_fw189 load_09_german_ferry }
          japan = { load_05_japanese_zero load_15_japanese_yamato }
      }

  A shuffled order then never puts two of one group beside each other, the last and the first neither, since it goes round: it is
  drawn as ever, and each picture that follows one of its own group is taken out and put at a place drawn among those between two
  pictures of other groups. Only a group of more than half of the pictures cannot be kept apart; what pairs it must have, stand. A picture in no
  group stands anywhere. The groups' names are the mod's own and are shown nowhere. A name no picture has, and a picture in two groups, are
  reported. `order = name` is left as the names give it. With no `groups` the order is drawn exactly as before.
- **A loading that carries on** (`carry_on = yes`, 2026-12-25): the next loading screen of the same run of the program keeps the order of the last and
  begins with the picture after the one it ended on, so that every picture is seen before any comes again - a start of the game shows some
  four, and entering a game began a new order. With another folder's pictures, as after the theme was changed, a new order is drawn. Without it
  each loading screen draws its own.
- **A window over the pictures**: a mod that declares `openhoi_loading` in the interface language (`uilanguage.md`, section
  11.9) has it drawn over the pictures and under the black, before a scene or the `line` block below; BlackICE does. Until
  its files are read, some tenth of a second into the first loading screen, the pictures stand alone.
- **A scene over the pictures** (`scene = "interface/openhoi/scenes/loading.tscn"`, 2026-12-20; the user: "The loading
  doesn't match our new style. It doesn't even feel like it is a tscn"): a Godot scene of the mod's, laid over the
  pictures and under the black the screen fades to, draws the line itself, the `line` block's plate, steps and words left
  out. Its root, a Control, is told `openhoi_ready(screen)` once - the screen answering `ModFile(path)` (a file of the
  game on disk, the mod's first), `SlideShare()` (how far the picture shown has come in) and `SlideIndex()` (how many
  pictures have come) - and `openhoi_line(number, text, share, finished)` as each line is shown and as the load ends:
  the line's number on this screen, its words, the share of the load's lines passed (as the segments count them) and
  whether it is over. The scene is drawn on the main thread like the rest of the screen, so the main thread's work stops
  it as it stops the pictures. A scene that does not load is reported and the screen goes on without it.
  `--loadingshot=` takes its picture a second and a half after the first line.
- **The slideshow carries on through the main thread's work** (the user, 2026-12-20: "08 // CREATING THE WORLD ... the
  slides stop"): between two pieces of work on the main thread - each step of `OnMain`, each way of the map's surface
  made, each country screen drawn unseen - a picture that has held its time is let come in and its fade drawn whole
  before the next piece (`CLoadingScreen.Breathe`), where before the pictures stood still until the main thread's work
  was all done, some 5 s at the program's start. The mod's window scenes are loaded a slice at a time, a frame
  after each 40 ms, the slideshow's fade going on a step a frame (`CGuiContext.LoadScenes`), where in one piece BlackICE's 182 files stopped the frames 3 s. Not on
  Godot's loading threads: tried, the heap was corrupted as the main thread made windows of the same scenes.
- **The next picture is read ahead** on a thread of its own, and made a texture while a picture holds, never in a fade;
  a picture not yet read holds the one before until it is.
- **The size**: each picture **covers the screen** - scaled by the larger of the screen's width over its own and the
  screen's height over its own, centred, the overflow cut - where the original's square of the screen's width is kept for
  its own pictures. So a picture made at 16:9 is seen whole on a 16:9 screen.
- A folder with no picture leaves the original's loading screen.

**The line.** A slideshow may write the loading line where it says instead of on the strip, whose picture,
`gfx/load_textbg.dds`, is then not drawn:

    line = {
        align = left        # or centre, right: the side it is written from
        margin = 60         # in from that side, in the screen's pixels as the strip's are; no use for centre
        bottom = 58         # the line's middle above the screen's foot
        shadow = 0.8        # a soft shadow behind its letters, nought for none
        rule = 70           # a rule beneath it so long, from its start (its end, written from the right); nought for none
        rule_color = { 1 0.62 0.25 }
        plate = "gfx/openhoi/loading/plate.png"   # a picture under it all, flush to the corner on the line's side
        number = yes        # the line written after its step's number: "03 // CREATING THE WORLD..."
        segments = {        # a row lit by the share of the load passed, in rule_color
            count = 24  width = 13  height = 8  gap = 6
            left = 28           # in from the line's side
            bottom = 40         # the row's top above the screen's foot
            off_color = { 0.18 0.19 0.21 }
        }
    }

The line is `Loading_Font` as ever. The shadow is the line drawn again in black about itself, two rings of eight, the
inner a sixth dark and the outer a fourteenth, times `shadow`, a pixel down; the rule 1.5 pixels high, 18 below the line's
middle, on a faint wider band of its colour. The fade to black at the loading's end covers them with the rest. Asked for
the same evening: a band of glass across the foot, built first, "covers the lower part of the image that in many cases is
the most important part" - the user's word, so the whole picture is seen now.

**The plate, the number and the segments** - ours, 2026-12-17, for BlackICE's "iron rails" look (the user's choice of
mock-ups): the plate is drawn first, at its own size, flush to the screen's foot and to the line's side (the right for
`align = right`, the left otherwise). A step is each new line the screen shows (`CLoadingPicture.Line`), counted from 1
for each loading screen; `number` writes it before the line in two figures. **The segments show the share of the load
passed** (since 2026-12-18; the user: a bar of 24 segments ended a load with 4 lit): each kind of load's lines are known
in order (`CLoadingSteps.Orders`, measured - the program's start, 8 lines; a game made or loaded, 4), the order found by
the screen's first line, and the segments lit are the lines passed - the one under way not among them - over the
order's length, rounded; as the screen fades out at the load's end they are all lit. A load whose first line begins no
known order lights one for each step so far, as before, full past its last. No percentage is written.

**The main thread.** A frame is drawn only while the main thread is free, and the steps the loading screen runs there
hold it for seconds: on 2026-12-16 the front end's map 1.5 s and its windows with the first frames of the map 1.9 s, under
`CREATING_THE_WORLD` (`loadingscreen.md`, *Loose ends*). So **a fade begins only while the screen's work runs on a thread
of its own** (`CLoadingScreen.Work`), and **a step on the main thread waits for the fade under way to end**
(`CLoadingScreen.OnMain`, `AtRest`): what stops the frames stops them on a picture that holds, which then holds the
longer, and the settling frames after it are held too. Measured the same day: every fade between the work's steps ran
whole, and both long frames fell in a hold. What still stops a fade for a frame or three, 26 to 50 ms, is the runtime's
collections of young objects while the loading's threads allocate - some 70 of them, 0.77 s in all, from a run of the
editor's binary, which does not read the game's own collector settings (`docs/performance.md`).

## 3. The title music

Where `title_music` is declared, the file stands in for the original's title theme (`music.md`, section 3) in two parts,
split at `drop`:

1. **The loading's part**, from the track's start, as the program's first loading screen is drawn. Should the loading
   reach `drop` before it ends, the track goes back to `intro_loop` and plays on, so the menu's part is never heard
   under the loading screen.
2. **As the first loading ends**, the loading's part fades out over `fade_out` seconds - linearly in loudness, from the
   settings' volume to silence - with the last picture of the loading screen fading to black beside it. Then
   **the drop**: the track from `drop`, at the settings' volume, over the black - the track's own lead-in where `hit`
   is later than `drop` - and **the hit**: when the track reaches `hit`, the loading screen goes and the main menu's
   entrance begins on that frame (section 5). The black is waited on for at most a second past the time it should take.
3. **The whole track, round and round**, from its start each time it ends, through the main menu, the lobby and the
   making of a game, until the game's first frame stops it as it stops the original's theme.

**A return to the menu** - from a game, from the end-of-game screen - shows its loading screen in silence, as the
original does, and starts the track at `drop` with the entrance, unless the track is already playing round.
**The end-of-game screen** plays the track from `drop` in the place of the original's march or dies irae, round and
round as at the menu, and it goes on into the menu, whose entrance then comes at once (decided 2026-12-18).

**The game's start** (`game_start`, decided 2026-12-18): as Play is pressed in the lobby, or a save is loaded - the
same road - the `sound` plays once at the sound effects' volume, and the `music` starts at once in the place of what
plays, at `dim` (0 to 1, default 0.3) of the music's loudness, under the whole loading screen. At the game's first frame
it is not stopped as the title theme is: it comes up to the whole loudness over `fade_in` seconds (default 3, eased),
and plays on as the game's first song - joining the six chosen last where `music/*.txt` declares it, so the rotation
does not pick it again at once. Either key may be left out; with neither the block is reported and left out. A game
joined over the network starts without it.

    game_start = {
    	sound = "sound/openhoi/game_start.wav"
    	music = "music/openhoi/wretched.mp3"
    	dim = 0.3
    	fade_in = 3
    }

The track's volume is the music's (`music.md`, section 5) and follows the settings as they change. Where the master
volume is nought nothing starts, as with the original's theme.

**The lobby's going (ours, 2026-12-19).** `leave` in `game_start` [mod] gives the lobby that many seconds to go once Play
is pressed, before the loading screen comes up (`CFrontEnd.Leave`): the start's sound plays as before; nothing in the
lobby answers the mouse any more and a second press starts nothing; a declared lobby has the fact `leaving` (`uilanguage.md`, section 24, *Found while building the lobby*), the lobby's scene, where it has
`openhoi_leaving(seconds)`, is told; and the map goes down into blur and then black, so that the loading screen comes up
out of the dark, over 1.2 seconds (`CLoadingScreen.FadeFromBlack`), the load going on under it. Nought or missing, the loading screen comes up at once, as before. BlackICE gives 1.4 seconds: lightning
strikes over the lobby with its thunder, PLAY slams down white-hot, and the slabs turn away and slide off, the hung
plate lifting and the nations dropping away.

**The opening event (ours, 2026-12-20).** `opening_event = <id>` in `game_start` [mod] names an event fired for the
player once a **new** game has opened (`CSession.FireOpeningEvent`): after the camera's opening has come down (3.1
seconds), or half a second where there is no opening. A new game is said so by what starts it (`CSession.NewGame`):
Play on a start, not a save - a recorded game too, though it is loaded again from its first frame (until 2026-12-21
it was not fired there, the reload counted as a save's) - and not a session made again around the same game, nor a
playback (`CSimulation.TakesCommands`), which has the event its recording posted. It is posted as the player's
command (`CFireEventCommand`, its trigger not asked), so a recording and a game between machines carry it; the event is
the mod's own, best `is_triggered_only`. The key may stand alone in the block. BlackICE names 59990, its welcome.
**Between machines** (2026-12-21, the user's word that a client post its own): every machine loads the game the host
sends at its first frame, so a host whose new game is sent before its opening was posted says so to every machine
before the offer (`CWire.Opening`, `CNetHost.OpeningOwed`) and posts none itself; each machine's session of the game it
then loads is new (`CNetGame.TakeOpening`) and its primary player posts his own - a client's going to the host as his
order for his own country (`COrderCheck`), and run in the host's order. A machine joining a game already under way is
not shown it.

**Continue's going (ours, 2026-12-19).** Continue on the main menu starts its save through the same start, so `leave`
gives the main menu its going too (`CMainMenu.Leaving`): nothing in the menu answers the mouse any more; the main menu
panel's scene, where it has `openhoi_leaving(seconds)`, is told; and the mod's scene (section 4) strikes its greatest
strike and goes into black over those seconds, the glare dying away with it (`CMenuScene.Leave`), so that the loading
screen comes up out of the dark as from the lobby. BlackICE's menu bar drops away under the strike with Play's thunder,
and its searchlights, guns and snow go into the dark with the scene.

## 4. The main menu's scene

### 4.1 What it replaces

`main_menu`'s keys other than the scene:

- **`quick_start = no`**: the front end never opens on the Quick Start panel, whatever the player's `simple` says, and
  the panel is never shown (`bookmarks.md`, section 4). `simple` itself is left as the file has it.
- **`hide = { ... }`**: elements of the front end's windows hidden, found by name in `country_selection_panel`, as
  `frontend.md`'s own hidden buttons are. A name no element has is reported. A button hidden is hidden for good: nothing
  of the front end shows it again.

### 4.2 The scene

`scene` draws a picture of layers in the place of the backdrop, `frontend_backdrop`, which it hides: over the map, under
every panel. It covers the screen, each layer's picture fitted as the slideshow's are (section 2).

**A theme of the declared interface may have its own** (`uilanguage.md`, section 8): another `scene` with `theme = <name>` is shown in place of the
one that says none under that theme and its children, at once where the theme is chosen over the menu, the entrance and the clock going on. Where
only its pictures are other ones, the theme's `picture = { name file }` is enough: every texture, mask and clip of a layer is asked of it.

    scene = {
        darken = 0.35        # how much darker every layer is drawn than its picture, 0 to 1
        grain = 0.06         # film grain over the whole, 0 to 1
        vignette = 0.6       # the corners darkened, 0 to 1
        push = 1.06          # the layers drawn up to this much larger, slowly, and back: the camera creeping in
        push_time = 40       # the seconds from the push's widest to its deepest
        rise = 0.1           # the whole scene lifted by this share of the screen's height (ours, 2026-12-17)
        layer = {
            texture = "gfx/openhoi/frontend/smoke.png"
            fit = cover          # cover the screen; height: as high as the screen, in its middle (below)
            alpha = 1            # 0 to 1
            lit = 1.5            # how much brighter a full flash draws it: its colour × (1 + lit × flash × lit_tint)
            lit_tint = { 0.75 0.85 1 }   # the colour of the flash's light on it, each part 0 to 1; white unless said
            lit_alpha = 1        # its alpha at a full flash; the alpha moves between the two with the flash
            drift = { 0.004 0 }  # the picture's movement, in its own widths and heights a second; it wraps
            flow = { -0.001 -0.006 }   # the picture flowing on for ever, a second: smoke rising (below)
            flow_cycle = 6       # the seconds of one cycle of the flow
            flow_turbulence = 0.6    # how much the warp's noise turns the flow about
            warp = 0.015         # how far the picture is pushed about by a slow noise, in its widths
            warp_speed = 0.05    # how fast that noise changes, a second
            warp_scale = 3       # the noise's size: how many of its waves across the picture
            mask = "gfx/openhoi/frontend/sky_mask.png"   # where the drift and the warp act: its red, 0 none, 1 all
            clip = "gfx/openhoi/frontend/embers_clip.png"   # the alpha times its red, standing still on the screen
            flicker = 0.3        # how far the alpha dips with a quick noise of time, 0 to 1: a fire's light
            flicker_speed = 3    # how fast that noise changes, a second
            glitch = 0           # 0 to 1: under a flash, its colours split and its rows slip
            blend = mix          # mix, add or screen
        }
        lightning = { ... }
    }

**`fit = height`** is for a name: a picture that covers a wide screen is higher than it, and BlackICE's letters ran off the
top of one ("Wide screen or not the text should stay the same", 2026-12-24). As high as the screen and in its middle, it has
one size and one place on any width. How many times as high as the screen the first layer is, which covers it, the panel's
declaration may ask as the fact `scene_high` - what a material laid on the photograph finds the name in it by.

Layers are drawn in the order written, the first at the back. A layer's drift, flow and warp move the picture *inside*
the layer: where the mask is black, the picture stands still, so smoke can drift over a city that does not. **The picture
is moved whole and the mask blends**: what is drawn is the still picture and the moved one mixed by the mask's red, never
a picture moved by the mask's share, which sheared it into streaks wherever the mask's edge falls off (seen by the user
on 2026-12-16 as "lines moving").

**The flow** moves a still picture on for ever - the smoke of a photograph rising - without stretching it: two copies,
half a cycle apart, are each carried along by the flow × `flow_cycle` as their part of the cycle grows from
0 to 1, and are cross-faded by how far each is through it (the one at the middle of its cycle drawn whole, the one at its
end not at all), so that each copy gives way before it has gone more than a cycle's way. `flow_turbulence` turns the
direction about by the warp's own slow noise - its `warp_scale` and `warp_speed` - by up to that share of the flow's
length. A layer with a flow takes no `glitch`.

**The push** scales the layers - never the grain, the vignette or the black over them - about the screen's middle, from
1 to `push` over `push_time` seconds and back, along a half cosine, so that it is slow at both ends; its clock is the
program's, so it goes on where it was across a return to the menu. **The rise** lifts the layers - not the grain,
the vignette or the black - by `rise` of the screen's height, so that the scene's foot stands clear of a bar a mod lays
along the screen's foot, which covers what is left below (the user's word, 2026-12-17, for BlackICE's foot bar: "the
background has to be pushed up so that it would still be visible"). **The clip** limits where a layer shows, where
the mask limits where its picture moves: sparks flowing up a tiled texture shown only over the fires. **The flicker**
multiplies the alpha by one less `flicker` times a noise of time, 0 to 1, changing `flicker_speed` times a second.

**Added 2026-12-16 at the user's look at the first run**, which found the drifting banks of made smoke "came out of
nothing": BlackICE's photograph now moves its own smoke, and its lightning is cold (`lit_tint`). The push, the clip and the
flicker at the second, which asked for "more punch": embers rising over the fires, the fire's light flickering, the
camera creeping in.

### 4.3 The lightning

    lightning = {
        every = { 5 14 }         # seconds between two strikes, drawn evenly between the two
        flashes = { 1 3 }        # flashes in a strike
        flash = 0.09             # how long one flash takes to rise and fall
        gap = 0.07               # the dark between two flashes of a strike
        afterglow = 0.6          # how long the last flash takes to die away
        sounds = { "sound/openhoi/thunder1.wav" "sound/openhoi/thunder2.wav" }
        sound_delay = { 0.2 1.4 }    # seconds from the strike to its thunder
    }

The flash, 0 to 1, is what the layers' `lit` and `lit_alpha` and `glitch` follow: within a strike each flash rises in a
tenth of `flash` and falls in the rest, the strength of each drawn between 0.55 and 1, and the last dies away over
`afterglow`. A strike's thunder is one of `sounds`, drawn, played after the delay at the sound effects' volume
(`sound.md`, section 4, at a `volume` of 100). The draws are the process's. The first strike is the entrance's (section 5),
**each of its flashes at full strength** (the user's word, 2026-12-16: "just a bright lighting"), **and as many flashes as
`flashes` allows** - the greatest strike the look gives, every time the menu comes on (the user's word, 2026-12-19) - and the
next comes `every` after it. Continue's going strikes the same (section 3).

### 4.4 The map under it

The front end's map is under the backdrop, and makes the ways of drawing itself that a map mode may want a frame at a
time, some 400 ms each, from its first frames (`CMapSurface`'s preparation; `loadingscreen.md`, section 4). Under a
mod's scene that stopped the fade of the title music half way and the entrance after it, so **while the main menu with a
scene is up, the map makes none**; the lobby, where the map is seen, makes them as before, and a game made from Play makes
what is left under its loading screen, which it does whatever was made before. Measured 2026-12-16: a stop of 409 ms
120 ms into the fade before, none over 50 ms through the fade and the menu's first twenty seconds after.

### 4.5 A mod's sections beside the entries

*Ours*, asked for by the user on 2026-12-18 ("a CONTINUE LAST SAVE button on the lower left side ... with a flag of the
player country as well as the date. And on the right side ... a credits button"). Two windows a mod may declare, which
`CMainMenu` makes as parts of the main menu's window - so the entrance (section 5) can name them among its elements - and
shows and hides with its panel (never over the Quick Start panel):

- **`openhoi_menu_continue`** continues the newest save: the newest of the saves the lobby lists (`CSaveFiles.List`,
  newest first, the enhanced folder in an enhanced game), its header read (`CSaveHeader`) and its player's flag written
  into `continue_flag` (`SetCountry`; a key, or an icon, which may be drawn smaller by its `scale`), the country's name into `continue_country` and the save's date and hour into
  `continue_date` - the day alone, no hour (`CLobbyText.Day`; the user, 2026-12-18: "cut the hour ... so that it can be a slimmer button"). `continue_button` and `continue_flag` load the save into the front end's world
  and play it as its player at once - what clicking its row in the lobby and then Play does (`CFrontEnd.ContinueNewest`).
  The save is read behind the loading screen, as the game is prepared (`CFrontEnd.Prepare`), with the lobby's options
  taken from it as its row would - never shown on the lobby's map (the user, 2026-12-18: read before the loading screen
  came up, the menu froze for the whole load).
  **Shown only where there is a save whose player is a country of the world.** Filled once, as the menu is made.
  Where a mod declares the main menu's panel in the interface language and places these windows in it, they are put there
  ([`uilanguage.md`](uilanguage.md), section 11.2 and the last part of 24, with the facts that panel is told).
- **`openhoi_menu_credits`**: its `credits_key` rolls the credits over the main menu as it stands - the panel and its
  bar kept, no credits window and so no Back (`CCreditsScreen.Open(inPlace: true)`) - and puts them away again; while
  they roll its words are the mod's `OPENHOI_MENU_HIDE_CREDITS`, where the mod gives it (the user, 2026-12-18: "clicking
  the credits button just scrolls the credits in the main menu"). The menu going - a panel opened, a game started -
  puts them away too. Named apart from the panel's own `credits_button`, which a mod's look may hide by its name
  (section 4.1) and which still opens the original's credits screen.

The engine words nothing in either: the label is the mod's localisation. Checked on 2026-12-18 by screenshots of
BlackICE's two sections in the foot bar, the continue section under the pointer, and a click on it starting the save.

## 5. The entrance

    entrance = {
        reveal = 0.35        # the backdrop's coming out of black, lit by the first strike
        elements = { single_player_button multi_player_button settings_button exit_button }
        from = { 0 60 }      # where each element starts, from its own place, in .gui pixels
        delay = 0.5          # seconds from the drop to the first element's start
        stagger = 0.12       # seconds between two elements' starts
        time = 0.5           # how long each takes to arrive
    }

On the first front end, the entrance starts with the drop (section 3); on a later one, as the loading screen goes. At its
start the scene is black and the elements hidden. A strike of the lightning comes at once and the scene comes out of black
over `reveal`, eased; element *k* of `elements` starts at `delay` + *k* × `stagger`, moving from `from` to its place and
from clear to solid over `time`, easing out (1 − (1 − *s*)³). An element no window has is reported and passed over. **No
button is pressed before it has arrived**: an element is not clickable until its move ends. The panel's other elements,
the version label among them, are there from the start.

With no `entrance`, the scene is there at once. With no `scene`, an `entrance` still moves its elements, over the
original's backdrop.

## 6. Button looks

`interface/openhoi/buttons.txt`, in the same folder, read in an enhanced game alone: any number of `button_look` blocks,
**each for every button drawn with one sprite**, on every screen - the sprite's name taken as the `.gfx` files take it,
case aside. A sprite given a look by several layers takes the frontmost's; given two in one file, the first, the second
reported. A look is laid over what the button does already - its picture through its effect (`buttonstate.fx`'s `over`
still lightens it a tenth), its words, its sounds - and changes nothing of what it does or where it stands.

    button_look = {
        sprite = "GFX_frontend_button"
        glass = { shape = picture blur = 3.5 darken = 0.45 tint = { 0.03 0.04 0.055 } grain = 0.025 }
        over = "gfx/openhoi/interface/frontend_button_over.png"   # the picture under the mouse
        over_in = 0.12                     # seconds to turn to it
        over_out = 0.3                     # and back
        chosen = "gfx/openhoi/interface/tab_mark.png"   # shown while a screen marks the button chosen
        text_color = { 0.78 0.81 0.85 }    # the words at rest; the font's colour where not written
        over_text_color = { 1 1 1 }        # under the mouse; the rest colour where not written
        chosen_text_color = { 1 1 1 }      # chosen; the over colour where not written
        lightning = 0.9                    # how much of the menu scene's flash the picture catches
        text_align = left                  # where the words sit across the picture: centre (the original's), left, right
        text_inset = 60                    # and how far in from the picture's edge, left or right
    }

- **Glass** is drawn behind the button's picture, where the picture is: the screen as drawn so far behind it, taken each
  frame and blurred by its halvings to the level `blur` (nought sharp, each step twice as soft, at most 8), smoothed by
  five taps; mixed towards `tint` by `darken`; a still grain of `grain`. Its edge follows the picture's alpha - the frame
  shown, for a sheet - eased over the faintest alpha. A picture that is partly see-through dark glass in the original
  so becomes frosted glass here, the scene moving behind it. With **`shape = over`** the glass is shaped by `over`'s
  picture instead, the whole of it, and comes in and goes with it: glass behind the button under the mouse alone. (A
  look whose `over` picture cannot be read has no such glass.) Each glass blurs the screen as it is drawn up to it: the
  screen is copied afresh under it, its rectangle and 48 pixels about it, just before it (`BackBufferCopy`). Godot copies
  the screen once a frame for the first thing that reads it, and a glass drawn later blurred that copy, without what was
  drawn between - the main menu's scene reads it, so the options' glass covered a mod's menu bar under it (2026-12-19).
- **`over`** is a picture of the button's size, drawn over its own and faded in as the mouse comes over it, at a share
  that moves to 1 in `over_in` seconds and back to nought in `over_out`, eased (3*s*² − 2*s*³); a button switched off
  has none of it, and one hidden is back at rest at once. The words go from `text_color` to `over_text_color` with it,
  each channel the font's colour times what makes it the colour asked for.
- **`text_align`** and **`text_inset`** place the button's words across its picture, where the original centres them:
  from the picture's left edge, `text_inset` in, or ending `text_inset` from its right - a list of words down the left of
  a menu, each word's button as wide as the row so the whole row answers the mouse (BlackICE's game menu, 2026-12-17).
  Only a button drawn with a sprite; tested in `FrontEndLookTests`.
- **`chosen`** is a picture shown over the button's own while a screen marks it the chosen one of its kind, and its
  words take `chosen_text_color` then; a chosen button does not turn to `over`. **Two screens mark one**: the game
  options - the tab whose window is shown, from each opening and each tab clicked (`CGameOptionsWindow.MarkTab`) - and
  the top bar - the tab of the country screen open, asked each frame (`CTopBar.OpenScreen`, `topbar.md`, section 15).
  The original marks none (`gameoptions.md`, section 1), and a faithful game shows nothing of it.
- **An icon** drawn with the sprite takes the look's glass and nothing else - a window's background so becomes frosted
  glass, as the game options' is in BlackICE.
- **`lightning`**: the picture is drawn again over itself, added, at the main menu scene's flash (section 4.3) times
  this - so its light edges flare as the sky does. Nought where no scene is shown.

The original reads none of it and draws the sprite's picture, lightened under the mouse as every button of its: so a
mod's picture has to stand alone there. Checked by `FrontEndLookTests` and by screenshots of BlackICE's menu on
2026-12-16, the mouse's look forced on for one of them, a scripted pointer being taken away again by the real one.

## 7. The lobby's arrival

    lobby = {
        fade = 1.24                 # seconds the main menu takes to fade off the map
        camera = {
            tilt = 0.95             # how far the camera leans back from straight down at the start, radians, to 1.1
            height = 260            # how high it starts, in the camera's units (the lobby's own is about 910)
            from = { 0 170 }        # its view's middle at the start, map pixels from the lobby's, east and south positive
            delay = 0
            time = 3.72             # how long it takes to come to the lobby's view
        }
        focus = {
            blur = 5                # the map's blur at the start, in halvings of the screen's detail, to 8
            dark = 0.65             # how much of its light is held back at the start, 0 to 1
            delay = 0.62
            time = 3.1              # how long it takes to come sharp and to its full light
        }
        group = {                   # any number: each as the main menu's entrance (section 5), its reveal not read
            elements = { frontend_tabs_bg newgame_tab ... }
            from = { -320 0 }
            delay = 2.48
            stagger = 0
            time = 0.93
        }
    }

Asked for by the user on 2026-12-17: the map "to fade in and come up", the interface with it, "harmonic"; the camera's
lean was their choice of two. **Single Player opens the lobby as before** - on its start, its view and its options
(`frontend.md`, section 3) - and then, where a mod declares `lobby`:

- **The main menu stays over the map and fades off it** over `fade`, eased (smoothstep), and is hidden once clear. Its
  scene's layers and overlay take the fade by their modulate's alpha, which their shaders otherwise write over.
- **The camera comes up**: from `height`, leant back by `tilt` and its middle `from` off the lobby's, to the lobby's own
  view, over `time` after `delay` - leaning forward, rising and moving together, eased in and out (s³(6s² − 15s + 10)),
  its height by ratio so that the rise is as even as a zoom. **Leant back, the map's 3D camera looks at the view's
  middle from as far away** (`CMapSurfaceCamera`'s tilt; the original's camera only looks straight down): the north
  rises to the top of the screen. What is drawn flat over the map - names, counters, texts, the selection box - cannot
  lean with it, and fades out as the camera leans past a tenth of a radian (`CMapView.Tilt`). Leant, the meshes
  hidden where the camera does not see them are chosen by the ground the screen's four corners see, a ray over the
  horizon taken eight heights (`CMapCulling`), and the far plane is moved past the farthest of them.
- **The map comes into focus** (`focus`, asked for by the user on 2026-12-17: "blurry and darkened at first, then
  gets on focus and at normal brightness, harmonic"): drawn blurred by `blur` and darkened by `dark` at first, both
  easing to nought over `time` after `delay` as the camera does (`CLobbyArrival.Focus`, `CMapView.Focus`). It is drawn
  by the map's screen pass (`mapdraw.md`, section 9), so only under a mod's map look with the player's Legacy map off;
  otherwise the map is sharp from the first frame.
- **Each group's elements come in** as the main menu's entrance's do: moved from `from` and from clear to solid. An
  element is found by name among the lobby's windows and the Options panel's - `Shields`, the row of the start's flags,
  among them - and one no window has is reported. A lobby declared in the interface language brings its parts in itself and names no group here, as BlackICE's since 2026-12-22. A run a script drives has none of it unless given `--animate`.
- **Nothing is pressed until it is over**: a pane over the screen takes the mouse. Back, or anything that shows the
  menu, puts everything where it ends first. **The map makes none of its ways of drawing while it plays** (section
  4.4). As it ends, the log has its frames and the longest of them.

- **The main menu's panel may go by itself** (asked for by the user on 2026-12-24: one bar, above the menu, going down as the menu fades and up again on
  Back). A panel declared in the interface language whose `facts` have `away` is left out of the fade: it is told `away = yes` as the lobby is asked
  for, and says itself what fades and what slides (`uilanguage.md`, section 14, `back = yes`), everything else of the menu fading beside it. One that
  has no word for it fades with the rest. Until then the whole menu was faded by its colour's alpha, and each thing in it became see-through by itself:
  the key stood up off the bar and the bar under it, which holds the same key lying flat, were both seen.

**And the way back** (2026-12-24, `CLobbyEntrance.Back`): Back plays the arrival the other way. The menu fades in over `fade`, `away` said `no`; the
map leans, goes down and out of focus as it came, 1.6 times as fast, until the menu is over all of it; the lobby stays till then, its window told
`away = yes` so that its parts go by their own declaration, or faded under the menu where it has no word for that, and is not in the pointer's way.
Only then is it closed and a save it held let go, so nothing stops the motion. **Either way may break the other off**: the fade, the map and the
panel each turn round from where they stand (`CUiToAndFro`), a camera the player had moved going over to the lobby's own view and not jumping. A run a
script drives goes back at once too, unless given `--animate`.

With no `lobby`, the lobby opens at once over the map, as the original's does.

Measured 2026-12-17 under BlackICE: 767 frames over the four seconds, the longest 61 ms - the first, as the lobby is made
under the menu - and none other over 50 ms.

## 8. Window motion

`interface/openhoi/windows.txt`, in the same folder, read in an enhanced game alone: any number of `window_motion`
blocks, **each for every window of one name** in the `.gui` files, wherever it is made - the name taken as the files take
it, case aside. A window given a motion by several layers takes the frontmost's; given two in one file, the first, the
second reported. A key the engine does not know is reported, a figure out of its range held to it.

    window_motion = {
        window = "victory_conditions_window"
        in = { time = 0.32 slide = { 560 0 } fade = yes blur = 12 }    # as it is shown
        out = { time = 0.24 slide = { 560 0 } fade = yes blur = 6 }    # as it is hidden
    }

`time` is seconds (0.25 where not written, 0.01 to 5); `slide` canvas units across and down (nought where not written);
`fade` yes where not written; `blur` canvas units (nought, 0 to 40); `delay`, a way in's alone, seconds the window waits
unseen before it comes in (nought, 0 to 5) - for a window that rides on another's motion, such as a button a mod lays on a
page that drops in; `zoom`, how large the window is at the far end about its middle (1 where not written, 0.25 to 4) -
above 1 nearer, below further off, as a phone's screens zoom one over another. Either way may be left out, and that way
is at once. A third, `change = { ... }`, is how what the
window shows goes when a screen shows other things in it while the window stays up - the technology screen's
`tech_tree` on another folder: the frame on screen is read back where the window is, and that picture goes as a way out
would, over the window as it is next - a cross-fade where it fades. A screen asks for it (`CGuiWindow.PlayChange`): the
technology screen as its tree is made on another folder; none plays over a window that came on screen, itself or with
what holds it, in the frame before, so a screen opening on another folder shows no picture of what was behind it.

- **The Wiki's window** takes a motion too, by the name `openhoi_wiki` (2026-12-20; `CImGuiWindowMotion`): it is the
  engine's own window of Dear ImGui's, not a window of the files, so of a way only `time`, `slide` and `fade` are taken -
  faded through the library's alpha, standing `slide` off where the player left it and eased (1 − (1 − *t*)³ both ways),
  drawn on while its way out plays and taking no input meanwhile; over the whole screen or as its bar alone it only
  fades. Shown again on its way out, it comes back from where it stands. With no motion it is shown and hidden at once.
- **It is drawn alone.** The window is shown and hidden at once for every screen that asks - what it holds, its buttons,
  what it says - and nothing waits on its motion; so a game is the same with it or without, and a save never sees it.
- **In**: the window starts `slide` away from its place and comes to it eased (1 − (1 − *t*)³), **kept within its own
  place** - its children clipped to the rectangle it stands in at rest, as a drawer is within its cabinet: its size,
  grown by every child shown that reaches past it (a list taller than the window the file declares, a foot the engine
  puts under it), what a child clips to itself left out, and **a window inside it counted by what it holds, not by the
  size its file declares** - it draws nothing of its own (BlackICE's technology sliders' window is declared 1024 wide,
  over the map, with all it holds on the page; counted by its size the way out slid a strip of the map up with the page,
  found 2026-12-17) - fading up
  where `fade` (its alpha at 1.6*t*, held to 1), and from `zoom` to its own size about the middle of its place - a
  window larger than its place clipped to it, as a slide is. Where `blur`, the part of its place it has come into is drawn from the
  screen behind, blurred by `blur` times what is left of the motion, so it is pulled into focus as it arrives; nothing
  beside it is blurred. The screen is copied afresh just before that blur reads it (`BackBufferCopy`): Godot copies it
  once a frame, for the first thing that reads it, and a copy taken before the window was drawn showed the map in the
  window's place for a frame (BlackICE's outliner and log, 2026-12-19).
- **Out**: the frame on screen is read back where the window was - the same rectangle, in the window's pixels: the
  canvas's transform and then the stretch from the 1080-high canvas to the window, and only the part on the screen, the
  picture standing for that part alone (until 2026-12-17 the stretch was left out and a window reaching past the
  screen's edge was drawn stretched, shifting the picture by up to a fiftieth of the screen, which a slide hid and a
  cross-fade did not) - the window already gone for the game - and that
  picture goes `slide` away within the same place, eased (*t*²), blurred towards `blur`, faded where `fade` and zoomed
  to `zoom` about its middle (eased 1 − (1 − *t*)², clipped to the place), then let go.
- **Only the window's own showing and hiding** moves it: a window shown or hidden with its parent goes with it at once, as
  it always has, and none moves while its parent is hidden. A window hidden in the frame it was shown has no picture to go.
- A motion cut short - the window hidden as it comes in, shown as it goes - is put back where it stands at once.
- **A motion runs by the clock on the wall, the interface held or not** (`CWindowMotion.Unheld`). While the game's
  hours run beside the frame the interface is not processed (`tick.md`, section 2), and a tween left bound to a node
  under it stops with it: at the top speed, where the hours run back to back, an event's way in of 0.28 s took 2 to
  5 s, which the user saw as the fade slowing with the game's speed. A motion moves, tints and clips what is drawn
  and reads nothing of the game, so it runs on: now 0.2 to 0.5 s there (*measured*, 43 ways in of events, popups
  and a country screen in a game run at the top speed). A view's zoom (section 8.1) and the unit panel's slide beside the order of battle
  the same.
- **Shown or hidden without its motion** (`CGuiWindow.ShowQuietly`) where the window is not opened or closed but
  covered: the production screen put away behind a builder of its own (`CCountryView.PutAway`), a native page's opener
  under one of the screen's own windows.
- **A country screen** (`CCountryView`) shows and hides its own window where the window has a motion - the window hidden
  quietly, the screen put up, the window shown, so the way in plays - and on closing keeps the screen's node up until the
  way out has played, the screen counting as shut at once (`IsOpen`) and what stands behind the window (`topcolor_*`)
  gone with it; opened again meanwhile, the hide is dropped. A screen whose window has none opens and shuts at once, as before.
- **`stagger = { step time slide }`** on a way in brings the window's own shown parts in one after another as it comes
  in: each, in the file's order, waits `step` seconds more than the one before (a twentieth where not written, 0 to 2),
  then comes from `slide` to its place over `time` (three tenths, 0.01 to 5), eased as the window is, faded up - a
  menu's words arriving one by one (BlackICE's game menu and options tabs, 2026-12-17). The window's own motion goes on
  around them; a `delay` delays them too. Cut short, every part is put back where it rests. Tested in `FrontEndLookTests`.
- **A blur on the way in reads the screen before the window is drawn where the window holds glass**, so a window wholly
  covered by its own glass - a veil over the screen - stays unseen until the blur ends: such a window comes in by its
  fade alone (found 2026-12-17, BlackICE's game menu).
- **The game menu** (`ingamemenu.md`) opens its windows quietly where it first comes up, so none goes out as it does; and
  the original's way back from one of its windows to the buttons - the menu hidden and opened again - hides and shows the
  menu itself quietly, so only the window left goes out and the buttons come in, not the whole menu again.
- **A confirmation dialog** (`CConfirmDialog`, the original's `DefaultDialog` and its kin) given a motion is put up hidden
  and then shown, so its way in plays; closed, it is hidden before it is freed, so its way out plays as a picture.
- **A message's popup and an event's window** (`CMessagePopup`, `CEventWindowView`; `messages.md` section 4, `events.md`
  section 10) given a motion are readied hidden and shown once filled and placed - the popup after its cascade has put
  it - so the way in plays at its place. Closed, answered or let go, the window is hidden and the node that holds it is
  freed only once its `MotionOut` has passed, so the picture of the way out, which stands beside the window, plays out;
  an answered event's window goes out at the click while its answer is taken. With no motion both go at once, as before.
  Checked on 2026-12-17 by screenshots of BlackICE's popups and events, a popup 0.06 s after its OK half faded.
- **An offer's dialog** (`COfferAskDialog`, the diplomatic requests' `DefaultDialog`) the same way: readied hidden and
  shown once filled, and on an answer hidden and freed once its way out has passed.
- **A battle's window** (`CCombatWindow`, `combatview.md` section 1) the same way: readied hidden, shown once its two
  sides are hung and filled; whatever lets the battle go hides it and frees it once its way out has passed, the battle
  let go at once (its sounds stop, another battle's window may come up over it). A battle window drawn by a scene that
  goes by itself (`openhoi_going`, section 10) is freed the same way once the time its scene asked for has passed
  (BlackICE's battle window as scenes, 2026-12-20). **A card made fresh and let go** by `CGuiWindow.Leave` - the
  brigade card, the unit card, the sunk ships, the reorganise window - the same: drawn by a scene that goes by itself, it is hidden, its scene
  goes, and the window is freed once the time asked has passed (BlackICE's cards as scenes, 2026-12-20). **The unit
  panel** drawn by a scene that goes by itself goes in place as the last unit is let go (`GoInPlace`, as a country
  screen): its entries are kept as they were until the scene has gone and the list emptied then; a unit selected while
  it goes brings it back. **The province view**
  (`CProvinceView`) is one window kept for the game, readied hidden without its motion, so the way in plays as a
  province is selected and the way out as the selection goes. Checked on 2026-12-17 by screenshots of BlackICE's, which
  rise from the foot and sink back.
- **What a motion moves is what the window draws** (`CWindowMotion.Bounds`): the rectangles of its children shown, a
  window, a list box or a box of overlapping elements inside it counted by what they hold - never the size the window's
  own file declares, which counts only where it holds nothing shown. BlackICE's province view is declared 400 by 300
  with its picture hung 141 above its place and 349 wide, and its battle window 600 wide with all it shows in 378: taken
  by the declared size, the way out's picture held a strip of the map beside them and cut the top off. Seen in play by
  the user on 2026-12-17; checked by a frame of each 0.07 s into its way out.
  **A text box counts for nothing** - its rectangle is the room its file gives the text, lying on a picture of the
  window's (BlackICE's province view's covert operations' figure is 190 wide from 315, past the view) - and **the way
  out's picture is cut to the window's own pixels** (`CutToWindow`): its alpha is that of every picture the window
  shows - each stretched over its rectangle, a sprite's frame cut from its texture - laid together, and whole over a
  key; a list counts by its rows. So the map under a background's clear edge or glow stays where it is instead of going
  down with the window, as the user saw it do on 2026-12-18. Checked by frames of both 0.07 s into their way out, the
  map's lines running on unbroken through the fading windows.
  **The cover is laid by hand, a byte a pixel** (`LayCover`): each texture's alpha is read back once and kept by its
  texture - a sprite's sheet once for all its frames, a texture with no alpha as covering whole - and stretched between
  its pixels over what the cover holds, in the order the window draws. Laid through the engine's pictures instead -
  every icon's sheet read back, uncompressed, cut, stretched and blended, each time - the cover of a BlackICE country
  screen took 55 to 90 ms on a window of 1760 by 990, and the screen stood still that long before it went, which the
  user saw as a delay on closing. By hand it takes 3 to 6 ms, 10 to 20 the first time a screen goes, and the two covers
  agree to 2 parts in 255 on every pixel of BlackICE's six country screens, its province view and its game menu
  (*measured*, optimised code). The halvings a blur is read from are made only where the way out blurs. A way out now
  costs 17 to 30 ms before it plays, 9 of them the screen read back.
- **An event's window with a mod's view over its description** (`window_view` naming `Description`) grows where its
  options would cover the view: to the height that puts its first option `CEventWindowLayout.ViewGap` (10) under the
  view's foot (`GrownHeight`; the options stand from the foot up as ever, `events.md` section 10), and is moved up by
  as much as it then crosses the screen's foot, 10 kept. A window that has room stays as its file has it. The
  background a mod gives such a window should stretch (a corneredTileSpriteType). Display only; checked on BlackICE's
  six- and nine-option events, 2026-12-17 (`EventTextTests`).
- **A native page's opener** is put up hidden and then shown, so a motion it is given plays as its host screen opens
  (`CNativePages`); covered and uncovered, it is shown and hidden quietly.

The original reads none of it, and shows and hides every window at once. Checked by `FrontEndLookTests` and by
screenshots of BlackICE's victory conditions on 2026-12-17: at rest, a frame into coming in, and a frame into going out;
and of its outliner and message log, the same day; and of its production screen, the page dropping out of the top bar's
tab plate 0.15 s after F2 with the Sliders AI and Trade AI openers still unseen, and at rest with both on it.

### 8.1 A view over part of a window

In the same file, a `window_view` takes some of a window's own elements into a view over part of it, drawn larger and
scrolled (`CWindowViewLook`, `src/Gui/CWindowView`):

    window_view = {
        window = "country_technology"      # the window whose elements the view takes
        at = { 262 109 }                   # the view's corner, in the window's units
        size = { 602 585 }                 # and its size
        scale = 1.3                        # how much larger what it takes is drawn (1 where not written, 0.25 to 4)
        elements = { tech_tree bg_tech_* } # by name; a name ending in * takes every element whose name begins so
        in = { time = 0.32 zoom = 0.86 fade = yes }   # as a screen shows it as a whole (none: at once)
        out = { time = 0.24 zoom = 0.86 fade = yes }  # as a screen hides it
    }

- The elements are moved into the view as the window is made, in their order, the view standing where the first of
  them stood; each keeps its place relative to the others, what stood at `at` standing at the view's corner, and
  keeps its name, so a screen finds and fills them as before - the technology screen its tree and its folders'
  pictures, which it looks up among the window's own elements before they move.
- What they show is clipped to the view and drawn `scale` times larger. The wheel scrolls it down and up, with Shift
  across, and the right or the middle button drags it - over the view alone, the events taken before what is in it;
  the left button too (the user's word, 2026-12-17), once the mouse has moved six pixels with it held: until then the
  press is the elements' own, a click or a double click, and from then the press it went down with counts for nothing
  (`CGuiButton.CancelHold`), so letting go over a technology chooses none. The drag goes by where the mouse is from
  event to event, not the event's relative motion, which a scripted drag leaves at nought. Thin bars on its right and
  lower edges say where it stands. A text it takes reaches as far as the lines it draws, not the height its file allows
  it, so a long description given room in its file scrolls to its last line and no further - BlackICE's technology
  panel's `desc`, in a view of its own over `tech_details`, put back at its top as another technology is chosen.
- **A screen may show and hide the view as a whole** (`CWindowView.Show`) - the technology screen as a folder is opened
  from its home and left for it (8.2): it comes up from its `in` zoom and fade - the elements zoomed about the view's
  middle, still clipped to the view - and goes to its `out` ones, then is hidden; at once where the look has no way. It scrolls no further than what is up in it reaches, and
  a screen may put it back at its corner (`CGuiWindow.ResetView`), as the technology screen does on another folder.
- Without the file, or in the original, the elements stand where the window's file puts them, at their own size.
- One view a window; given two in one file, the first, the second reported; one wanting its window, its size or its
  elements is reported and left out.

### 8.2 The technology screen's home

Ours, in an enhanced game, where a mod declares the window `openhoi_tech_home` (`technologyscreen.md`, section 8): the
screen opens on it, no folder chosen; the home's button `openhoi_techhome_<folder>` - the folder's key, `nation_folder`
- opens that folder, and the window `openhoi_tech_bar`, shown while a folder is open, has `openhoi_tech_back`, which goes
back to the home, and the text `openhoi_tech_folder`, the open folder's name: the mod's `openhoi_techfolder_<folder>`
where its tables give one, else the game's own `<folder>`. Both windows are made by the engine as parts of the screen's
window, at its corner, and take their `window_motion`s like any; the original's folder buttons `techtree_<folder>` are
put away. As a folder opens, the home is hidden and the screen's view (8.1) shown - each going as its look says, so a mod
zooms the home past the eye as the tree comes up from further off - and as it is left, the reverse, the tree kept as it
was, unseen, until another folder is opened. A technology chosen from the queue opens its folder as before.

### 8.3 The theatres screen's list of forces

A mod's window `openhoi_theatre_forces` (a listbox `forces_list`, rows `openhoi_theatre_force_entry` with `counter`,
`count`, `name`) shows the chosen theatre's forces a row a type in place of the one line of them: `theatresscreen.md`,
section 9.

### 8.4 The music hushed behind a window

Any number of `window_hush` blocks in the same `interface/openhoi/windows.txt`, each for every window of one name:

    window_hush = {
        window = "menu_settings"
        fade = 0.8      # seconds the music takes to die away (0.6 where not written, 0.01 to 10)
        back = 1.0      # seconds it takes to come back (0.8)
        echo = 0.55     # how strong its echo is, nought for none (0.5, 0 to 1)
        level = 0.33    # how loud it stays, a share of its volume; nought stops it (nought, 0 to 1)
    }

While such a window is on screen (`CMusicHush`, asked each frame by `CMusic`) the music muffles - a low-pass filter
sweeping from 20 kHz down to 650 Hz - and goes down to `level` of its volume over `fade`, eased, while its echo comes up: two taps, 310 and 620
milliseconds, panned apart, and a feedback that rings on. Above nought it plays on there, muffled - the usual duck of a pause
screen. At nought the track stops where it is (its stream paused) and the echo rings out for some seconds. With no such window shown it plays on from there, coming back over `back` as the filter
opens and the echo is let go. The music goes through a bus of its own for it, `OpenHOI3Music`, sent to the master, its two
effects switched off at rest. Presentation only: nothing of the game hears it, and a game's songs are picked as before -
none while the music is stopped. Without a hush declared nothing changes. **A battle's sounds follow the music**
(2026-12-20; the user: "Battle sounds are not muffled when in settings, unlike music"): the combat window plays them on a
bus of their own, `OpenHOI3World`, whose low-pass sweeps with the music's and which goes down by up to 9 dB, so that the
window's own keys stay clear. BlackICE ducks the game menu and its two options windows to a third, muffled, with no echo (the
user's choice, 2026-12-17, over a first stop through an echo). The
reader is tested in `FrontEndLookTests`; the sound itself by ear.

**A slide takes back only itself** (2026-12-18): a window's way in moves it by the slide's step each frame and takes the
slide back at its end, so that what its screen does to it meanwhile stays - made as high as the screen, as the order of
battle is as it opens (which came back at its file's height before), or placed anew beside another window, which ends the
slide on that axis.

### 8.5 The game's sounds the mod's way

A mod's `interface/openhoi/sounds.txt` (`CSoundLookReader`; enhanced game alone, frontmost layer's entry for a sound)
holds `sound = { name = "<sound.sfx name>" pitch = 0.6 once = yes }` blocks:

- `pitch` (0.25 to 4, default 1): the sound played at that times its rate, after the sound file's own `pitch` - lower and
  deeper below one (`CSoundEffects`, the sound's player made with it).
- `once` (default no): the sound is not started again while it sounds. The event windows sound `message` on a voice of
  their own each, as the original does (`sound.md`, section 7), so a burst of events at a day's turn stacks it; a mod
  may have it heard once.

- `volume` (0 to 1, default 1), `length` (seconds, 0 for all of it) and `muffle` (Hz, 0 for none): the sound's samples
  made quieter, cut short with a 60 ms fade, and low-passed by two one-pole filters - once, as it is loaded
  (`Interface.Sound.CSoundShape`), in the file's own terms: a length or a frequency there is heard stretched and lowered
  by the pitch.

BlackICE: `message` once; `diplomaticoffer` at 0.42, cut at 0.2 s (heard about half a second), muffled above 1.5 kHz of
the file (about 630 Hz heard) and at 0.65 of its loudness.

## 9. Checked

`FrontEndLookTests`: the reader, the slideshow's hold and fades, the cover, the music's cue, the lightning, the push and the
entrance, the loading line, the button looks' reader, the window motions' reader, and the lobby's arrival and camera (with `MapSurfaceCameraTests`'s lean). Looked at in runs of BlackICE's working copy on 2026-12-16 - screenshots of the loading screen, the strike and
the menu, frame times logged through the loading, the fade and the menu - and tried by the user three times, whose words
shaped sections 3, 4.2 and 4.4.

## 10. Windows drawn with a mod's scene

Ours, in an enhanced game. A mod may draw any window, a nested one too, with a Godot scene of its own instead of what its
`.gui` file declares in it, and chooses window by window: every window it does not list keeps its `.gui` declaration.
The aim is that a mod can in time replace every part of the interface this way, its look and layout made with Godot's own
controls, containers, themes and shaders rather than pictures - and its scripts.

**Its successor is the interface language** (`uilanguage.md`): a window declared in `interface/openhoi/ui/**/*.ui`, in the
files' own syntax, themed, laid out and drawn by the engine. A window with both is reported and the declaration is taken
(section 6 there); scenes are removed once every window of a mod has moved (its section 22.4). Its developer's tools:
**`--uicheck`** makes every declared window by itself - no front end, no map, headless too - under every theme and
density, says what it built, laid out, drew and found, and ends the run (`uilanguage.md`, section 20.2);
**`--uiwatch`** reads the files again as one is saved, restyling what is on screen in place (section 20.4); and
**Ctrl+Shift+U** shows and hides the inspector, which shows the node under the pointer with its file and line (section 20.4).

- **The declaration** is `interface/openhoi/scenes.txt` [mod], read in an enhanced game alone
  (`Content/Frontend/CWindowSceneReader`):
  `window_scene = { window = "mainmenu_panel" scene = "interface/openhoi/scenes/mainmenu.tscn" }`. The scene's path is
  relative to a layer, as every other file of a mod; the frontmost layer that has the file gives it. A scene that is in no
  layer, a file that is not `.tscn` or `.scn`, a block without a window or a scene, and a window given two in one file are
  reported, and the window keeps its declaration. **A window inside another** can be named with the window it is declared
  in, `window = "country_espionage/country_info"`: that scene is taken for the window made inside that one before a
  scene declared for the bare name, which serves the window everywhere else - the files give two windows of different
  screens one name (`country_info` is the diplomacy screen's nation and the intelligence screen's chosen country)
  (`CWindowScenes.Find(within, window)`, `CGuiWindow.Initialise`).
- **Where it goes.** The window is made as ever from its `.gui` type - its place, size, motion, hush and view - and the
  scene, made from the file (`ResourceLoader`, cached), fills it in place of the elements the file declares in it
  (`src/Gui/CGuiWindowScene.cs`). A scene that will not load is reported and the window is built as declared.
- **What it does stays the engine's, by name.** A screen finds what it binds by the original's element names, as it
  does in a `.gui` window: a scene's node named as the original's button - any Godot button - is pressed as the
  original's is (`CGuiWindow.OnPressed`), and a screen's own animations that find elements by name, such as the main
  menu's entrance, find the scene's. A scene that leaves an element out is not a problem: asking a scene's window for a
  declared element answers nothing, without a report. A button's or a label's text that is a localisation key is
  replaced with the mod's localisation, as a `.gui` file's is.
- **Scripts run as they are, nothing cut off.** A scene may carry GDScript, built in or beside it, and it runs with the
  engine's every means: it may dress, animate and build anything. The engine gives a script on the scene's root the
  window as it is made, by calling `openhoi_ready(window)` where the root has it, and the window answers:
  `Press(name)` does what the engine binds to that name, as a press of it would; `Localise(key)` gives the mod's words;
  `ModFile(path)` gives a file of the mod's - a font, a picture, a sound - on disk, from the frontmost layer. `Flash()` gives how bright the front end's lightning is this frame, nought to one. `MenuSceneCover(size)` gives where a picture of that many pixels lies on the screen as the main menu's scene draws its layers just now - covering the screen, pushed and lifted with them (section 4) - in the coordinates a node's `get_global_transform_with_canvas()` gives, an empty rectangle where no scene is shown: so that a script lays what it draws over a layer's picture (BlackICE's searchlights pass behind its name). `PlaySound(name)` plays a sound of the game's sound file, as a key's click; `EffectsVolumeDb()` gives the player's effects volume for a sound the script plays itself. The engine writes and shows what it has through the window
  as well, in either kind: `SetText(name, words)`, `GetText(name)`, `SetFlag(name, country)` - a scene's picture shows the
  flag's file - and `SetShown(name, shown)`. The main menu's continue and credits sections may be nodes of the menu panel's
  scene, named `openhoi_menu_continue` and `openhoi_menu_credits`, in place of their own windows. **A slider hosted bare** answers `value`
  too, where it stands as a share of its range, nought to one, with `held`, `hovered` and `disabled` (locked), so that a
  scene draws its track and knob (2026-12-19, BlackICE's options). **A host with the meta `openhoi_picture = false`**
  shows its edit box without the box's own picture, the scene drawing what lies behind it. **A main menu panel's
  scene that has `openhoi_dimmed(dimmed)` is dimmed rather than hidden** (the user's word, 2026-12-19): where the original
  puts the panel away under what opens over the menu - the options, the multiplayer menu, the original's credits - the
  panel stays shown, its sections with it, and its scene is told `true`, and `false` as the panel comes back. The scene
  dims itself and answers nothing meanwhile; BlackICE's bar sinks a little and darkens, and rises back. Without the method
  the panel is hidden as before.
  What the rest of the engine leaves to the interface holds for a script as for any node: it reads the game only where
  the interface may (`CLAUDE.md`, the client's hours beside the frame) and changes it only through commands. A scene's
  script runs on while the hours run (its root processed always, the elements it hosts held), so **what it asks that
  would read the game** - `Press`, `OpenScreen`, `ToggleScreen`, `TogglePage` - from a timer or a tween meanwhile is
  kept and done, in its order, as the interface is let go (`CGuiWindow.HoldScenes`), answering true at once; a game
  left meanwhile forgets them. The hold knows the scenes' windows that are in the tree, each added as it comes into it
  and taken off as it leaves (a list's row taken out and put back as the list lays out again), set back as it was
  where it left held. The answers `State` keeps for elements since freed are let go now and then (whenever their
  count has doubled).
- **What the engine fills, a scene hosts.** A node of a declared element's name with the meta `openhoi_element` holds
  that element, built as the file declares it and laid out in the node as the file lays it out in the window - so a node
  that fills the window, or a part that slides with it, gives it its place unchanged - and every screen finds it as in a
  `.gui` window: a list with its rows, a text box written, an icon given a frame, a nested window with its own elements.
  `openhoi_element = true` draws it as declared; `"bare"` builds it but draws nothing of it (its modulate's alpha
  nought), so what it does, says and holds - its press, its tooltip, its greying, its frame - stay the engine's and the
  scene draws its face. `State(name)` answers a script how a declared element stands: `found`, `shown`, and as it has
  them `text`, `frame`, `disabled`, `chosen`, `checked`, `hovered`, `held`; a hosted element's node is the host's
  child, for where it is. The answer is one dictionary kept for each element, only what changed written into it, its
  keys made once: a scene asks every frame, and a script that asks by node (`StateOf`) rather than by name hands the
  engine no new string - asked by name a few hundred times a frame, and a new answer each time, the scenes had the
  front end allocate 16 MB a second and the collector stop the frames every two or three seconds (0.24 MB a second on
  the main menu now). A shader parameter set every frame is given a `StringName` made once, for the same reason. A declared element the scene does not host is not built. A row the engine makes from a row's
  type (a list's entries, `CGuiWindow.CreateEntry`) is a window like any other, drawn with its own scene where the mod
  lists that type. BlackICE's single-player lobby was drawn so until 2026-12-22 (`interface/openhoi/scenes/lobby.tscn`, its rows
  `lobby_start.tscn` and `lobby_save.tscn`): its lists, chat and chosen nation hosted as declared, its tabs, header
  words and keys hosted bare under faces of its own; checked 2026-12-19 by screenshot with no nation, with Italy chosen
  and the pointer on Play (its tooltip the engine's), and on the saves tab.
- **A scene's own views, the map's camera.** A scene may draw a part of itself into a `SubViewport` of its own and show it
  through a control - turned, warped, lit - handing that control's input on into the view itself; a control that names
  its view by the meta `openhoi_view` has its tooltips looked for inside the view, as the element hovered there
  (`CTooltips`). `MapCamera()` gives a script where the map's camera stands - its centre in the map's pixels and its
  zoom, the camera alone (`CMapView.Shown`) - so a scene can move with the map; a scene's own control carries words for
  the engine's tooltip by the meta `openhoi_tooltip`; and `State` gives a shield's `country`
  and its `flag`, for a scene drawing the flag itself - an icon too, with its `frame`, the country being the one last given it
  (`CGuiIcon.SetCountry`; the top bar's `player_flag`); a button's `picture`, its sprite's whole texture, and its
  `frames`, for a scene drawing the button's own sign in a look of its own; an icon's `picture`, what it shows - its
  sprite's frame or a picture a screen gave it, an event's photograph (`CGuiIcon.ShownPicture`) - for a scene drawing it
  in a box of its own; an icon's `colour` - the colour a screen
  fills a progress bar with (`SetBarColour`), else the icon's own tint, opaque - and a pie chart's `slices`, each
  `[whole percent, colour]` from three o'clock against the clock as the pie draws them, for a scene drawing its own ring
  and matching each party across its windows by its colour (BlackICE's politics screen, 2026-12-20); `StateOf(node)` answers the same for an element of the engine's the script holds rather than names - the lobby's major shields, laid over the map beside the lobby's window under its node `Shields`. BlackICE's lobby leans its two slabs back a few degrees this way,
  swaying a little as the map moves, and waves the chosen nation's flag.
- **A scene that comes and goes by itself.** A window's scene that has `openhoi_going()` is asked, as its window is
  hidden, how many seconds it would take to go; the engine then holds the scene on the screen that long, in the window's
  place, every control of it letting the mouse through, and puts it back in its window after (or at once, if the window
  is shown again first). What goes is the scene itself, still drawing - no picture of the screen is taken, as the
  window motions' way out does. Coming in needs nothing of the engine: a scene sees its window shown and moves itself.
  BlackICE's outliner and log slide out of their edges and back so, with no `window_motion` of theirs (the motions'
  blur read the screen and flashed a frame of the map in the drawer's place, 2026-12-19).
  A country screen's window that goes so (`CCountryView`) goes where it stands (`CGuiWindow.GoInPlace`, 2026-12-19): the
  scene is asked how long it takes with its window still shown, its shown controls let the mouse through, and window and
  screen's node are hidden once it has gone (`EndGoingInPlace`); opened again first, the window is hidden quietly and
  shown, so that it comes in afresh - the scene answering that by coming back down from where it got to. Nothing of the
  scene is moved: taken out of its window to go, a scene carried every node it held out and back, which with the
  technology screen's trees held the frame half a second each way. BlackICE's diplomacy, production and technology pages
  drop in from the screens' tabs and go back up so, with no `window_motion` of their own.
- **A country screen drawn with a scene is made under the loading screen.** Where a mod draws a country screen's window
  with a scene, the game's loading makes the screen, fills it and draws it once behind the loading screen, then puts it
  away (`CCountryView.DrawUnseen`), so that its first opening makes no window, fills no list and compiles no shader:
  opened first so, BlackICE's diplomacy held that frame some 400 ms. Screens drawn as their files declare are still made
  as they are first opened (`loadingscreen.md`, section 4). The window itself is shown, quietly, while it is drawn so,
  and what the screen opens later is filled too: the production screen's four order windows fill their lists then
  (`CCountryView.FilledUnseen`, `CBuilderWindow.FillUnseen`). Before the screens, every scene the mod declares is loaded
  and kept (`CGuiContext.LoadScenes`): each file brings its own script, compiled as it is loaded, some 20 ms a file, which
  a window's first making paid.
- **What makes a scene's windows quick.** A bare element is never seen, so it draws nothing at all (`CGuiObject.BareMeta`,
  given to it and all it holds; an icon's picture, a child it draws through, is hidden too, so that a screen tinting the
  icon - the politics screen's party swatches - does not bring it back into sight). A window put away quietly (`ShowQuietly`) - a screen covered by a window of its own, as
  the production screen by its order windows - does not go: its scene stays in it. A builder's list keeps the lines of the
  types it showed before, written again, and makes only new ones (`CBuilderListEntry.Fill`), as the build queue keeps its
  lines (`CGuiListBox.Arrange`). Each of these held the frames the production screen and its windows came up in, by some
  30 to 140 ms (2026-12-19).
- **A list scrolled in part by a scene.** A list of entries' own heights (the unit panel's) may keep its first entries
  in view and scroll the rest: `list.ScrollFrom("window")` makes the entries from the first one made from that window
  on a part of their own under those above, cut to the box's height left under them, moved by the wheel over it and
  eased, every entry shown whole and the box's bar unused; emptied, the list is at its top again. A script reads
  `ScrolledTop`, `ScrolledLength`, `ScrolledRoom` and `ScrolledOffset` to draw its plate and a rail (`CGuiListBox`).
  BlackICE's unit panel keeps its header, status, order and keys and scrolls its brigades and all under them
  (`up_panel.tscn`, 2026-12-20: the user, "only [the brigades] and below should be scrollable, all together").
  `list.ScrollFrom("")` scrolls every entry so, a list of rows too, which it lays out by their heights from then on;
  `list.ScrollToOffset(offset, eased)` sends the part scrolled to an offset, eased or at once (a dragged rail); entries of
  the part lying well outside what it shows are hidden, so a long list is not all drawn. BlackICE's leader window scrolls
  its generals and its trait filter so (2026-12-21: the user, the list "doesn't feel smooth when scrolling").
- **A screen's code-made content.** The statistics' tables and pies and the strategic warfare's charts, which their screens make
  in code, were handed to a scene as data until 2026-12-22 (`openhoi_draws`, `Page()`). A mod declares both windows in the
  interface language now ([`uilanguage.md`](uilanguage.md), sections 10.2 and 10.3: `table`, `as = ring`, `as = lines`), and
  nothing of it is offered to a scene any longer.
- **Drawn once unseen.** The statistics screen (a table and a pie page) and every kind of strategic warfare, where a
  mod declares them as a card over the screen, are shown quietly behind the loading screen once (`CSession.PrepareMapModes`, their `DrawUnseen`),
  as the country screens are: the first showing of a kind's panel stalled a frame for a fifth of a second (2026-12-20).
- **Over the top bar.** The statistics screen and the strategic warfare screen, where a mod declares them so, stand over the
  top bar as a native page's own window does (`CSession`, where the screens are made): such a window is a card over a
  veil that holds the whole screen, and the bar must not be pressed through it. Drawn by the original's files they stay
  under the bar (2026-12-21).
- **A list filtered by a scene.** A scene may list only some of a list box's entries: `list.Filter(callable)` asks the
  callable of each entry, and lists those it answers true for, the rest hidden and laid out as if not there, the list at
  its top; `list.ClearFilter()` lists them all again; the list drops the filter as it is filled or emptied again
  (`CGuiListBox`). BlackICE's port list for a new convoy has a search field so (`dlg_ports.tscn`).
- **Lists in a scene.** A host holding a list box may give it a size of its own with the meta `openhoi_size` (a
  `Vector2`): the box takes that width and height, its rows counted again into the height and its bar laid at its new
  right edge - a list's rows are never cut across, so a scene may draw them wider than the file's box. A script may do
  the same later with the box's `Resize(size)`. The meta `openhoi_bar = "bare"` builds the box's bar bare, still taking
  the mouse; `openhoi_bar = "glide"` does the same and scrolls the list by the pixel, not the row (`CGuiListBox.Glides`): a
  notch of the wheel sends it 72 units and it eases there, a press of the bar's ends a row, a drag of the thumb follows
  the pointer, and the rows are drawn wherever that puts them, those partly in view cut at the box's top and foot, never
  at its sides (a row may run wider than its box); `value` and `view` follow it as it moves. The original's windows
  never set it. `StateOf` a list answers `value` (how far it is scrolled, nought at its top), `view` (the share of its
  entries in view) and `scrolls` (whether it has more entries than rows), for the scene to draw a rail of its own. Of a
  progress bar `StateOf` answers `value`, its fill nought to one. Any other element a host holds takes the size as its
  own - an overlapping box lays its elements over that width, and again whenever it changes; a text box breaks and cuts its
  lines at that width in place of its file's `maxWidth` (BlackICE's theatre needs, whose line of what each theatre asks for
  ran past the file's box). **A host's meta `openhoi_format`** (`left`, `right` or `centre`) lays a box of overlapping
  elements it holds from that side in place of its file's `format` (BlackICE's leader window: the traits under a name,
  which the file centres). A scene's root may give its window a size of its own with
  the same meta: a list's line made so is as tall as its scene says, and the list counts its rows by it (BlackICE's
  diplomacy rows are taller than the file's, their text larger).
- **What a screen makes beside its window.** Elements a screen makes itself and puts in its window at a place the files
  name with a `positionType` - the diplomacy screen's continents' buttons (`continent_offset`), its factions' boxes
  (`faction_start`) and their sort buttons (`diplomacy_sort_faction_start`), and the production screen's six sliders
  (`domestic_eco_slider_start`), and an event window's options (`event_option_offset`,
  `event_province_option_offset`; in a playback the option taken is marked by its button's `chosen`, and the rest are
  left to the scene to draw faint) - go, in a window drawn with a scene that has a
  host of the place's name, into that host, bare where it is hosted bare (`CGuiWindow.AddBeside`): the scene lays them
  out and may draw their faces, and where it does not they stand where the files put them, as ever. The orders windows'
  date (`datewidget`, at `land_mission_timewidget_start`, `mission_timewidget_start` and `mission_timewidget_stop`) goes
  the same way, at the host's corner rather than the place's position, and a window of orders drawn with a scene plays
  its going as it closes (`COrdersWindow.Close` leaves it, 2026-12-20).
- **A scene's own controls take their own clicks in a window that is dragged.** A moveable window is dragged by a left
  press anywhere on it but its buttons, scrollbars and lists (`interface.md`, section 7); a key, a slider or a box typed
  into that a mod's scene makes - any Godot `BaseButton`, `Range`, `LineEdit` or `TextEdit` - is one of those too
  (`CGuiWindow.Grips`). Before, a press on such a key inside the window's file-sized box started a drag instead (BlackICE's
  event cards, wider than the original's window: the shuffle key took clicks only on the part outside the box).
- ~~**What the engine lays beside a scene moves with it**: the minimap kept at the offset of the scene that draws the bar, and
  the panels over the map carried by that scene's `openhoi_tilt`.~~ Since 2026-12-22 the in-game interface stands on one plane of
  the engine's, which a mod tunes in `hud.txt` and its declared windows say they are on (`uilanguage.md`, section 15.3): the
  minimap and the panels - the province view, the unit panel, a battle's window, the order of battle, the brigade cards - lean
  with it, a scene's window among them. A faithful game's stand in the layer as ever, with no node over them; so too a hidden
  window is set unprocessed (`CGuiWindow.FollowShown`) only under a mod's scenes, and a battle's sound goes on the world's bus
  only where the mod declares a hush (section 8.4).
- **The tooltip's back as a scene.** A mod's `scenes.txt` may name a scene under the tooltip box's own name, `ToolTip`
  (`window_scene = { window = "ToolTip" scene = ... }`): the box then draws it behind its text in place of its picture,
  laid over the whole box as the box grows and shrinks with its text, taking no mouse, its script told the box by
  `openhoi_ready(box)` (the box offers `ModFile`), and run while the interface is held (`CTooltipBox.MakeBackdrop`). The
  text, its colours and its tables stay the engine's. BlackICE's is now the style `tooltip` of its interface
  language instead.
- **A scene moves on while the hours run.** While hours run beside the frame the interface is held (`tick.md`, section
  2): the HUD and its screens are not processed. A scene's own script is: it reads nothing of the game, only what the
  engine has written into its elements (`StateOf`) and the window's methods, so the engine runs its root (`Always`) and
  holds only the elements it hosts (`Disabled`), and lets both go with the rest (`CGuiWindow.HoldScenes`, from
  `CSession.HoldInterface`) - only for a scene on the screen, or one shown while the interface is held: set for every
  scene, the hundreds of a long list's lines, the hold held the frame some 80 ms. At the top speed the hours run nearly every frame, and BlackICE's top bar's figures rolled
  only on the frames between them until this (2026-12-19). A scene's script must never read the game itself.
- **The in-game interface as scenes.** The top bar, its alerts, the bar under the minimap with the log, and the outliner
  with its rows may each be a mod's scene like any window. Two screens built children of their own beside the declared
  ones, and leave them to a scene: the message log's bar hides every child it does not know (the chat it does not build)
  only when it is drawn from its declaration, and the outliner adds its foot (`outliner_bottom`) under its list only then
  - a scene draws its own, from where the list ends - and a diplomatic offer drawn by a scene is not blinked: its scene's
  `openhoi_urgent(urgent)` is told when the offer starts and stops running out (from its 120th hour), where the original
  blinks the button, and the scene shows it as it likes (BlackICE: a smooth red pulse). BlackICE's were such scenes until 2026-12-22; they are declared now
  (`uilanguage.md`, section 24, *Found while building the in-game interface*).
- **The lobby's major nations.** `shields = no` in the lobby's block of `frontend.txt` [mod] has the engine lay none of
  the original's shields over the map (`CLobbyLook.Shields`); the lobby (`CLobby`, the lobby window's parent) gives a
  scene the start's majors instead - `Majors()`, each its `tag`, `name`, `flag`, the shield's `tip` and whether it is the
  one `chosen`, empty with a save chosen - and `ChooseMajor(tag)` chooses one as a press of its shield does, the map put
  over its capital. BlackICE's lobby did so until 2026-12-22; it is declared now, and the engine's shields stand in its place `shield_position`.
- **Not built yet:** a means for a script to read the game. The main menu's keys are the first window
  drawn this way (BlackICE, `interface/openhoi/scenes/mainmenu.tscn`): its bar and four keys drawn with Godot styles,
  no picture, the stencil face loaded by its script, a glow under the mouse and a light along the bar; checked
  2026-12-19 by screenshot and by `--click` on its Options key, which opened Settings.


**The interface tilting with the map's camera** (the user, 2026-12-20: "the topbar tilting inwards or outwards... to
give a sense of movement and depth") was drawn by the mod's scenes, each from a copy of the screen; it is the engine's
plane now (`uilanguage.md`, section 15.3).
- **Where a scene's tooltips stand** (the user, 2026-12-20: the national focus's tooltip "spawns on top of it. It should
  go to the right side ... since the right of the screen is blurred out"): a scene whose root - or any node over what is
  hovered - has the meta `openhoi_tips_at`, an x of its own, has the tooltip of whatever is hovered inside it stand where
  a province's does, over the minimap's corner at the screen's lower right (the user: "kinda lower right like on top of
  where the map (blurred) is"); with no minimap, at that x, level with the hovered control (`CTooltips.Aside`). BlackICE's country pages and its BICE page give it so, past their right edge.

## Not built

- A sharper copy of a button's picture for large screens: the picture is drawn at the size it is, so its hairlines are
  soft at 4K (`interface.md`'s *not decided* on what says a replacement texture's size).
- The line's shadow and rule drawn by the original too: it fixes the line on its strip, and BlackICE's strip there is a
  plain dark band.
- The main thread's steps themselves cut into pieces a frame long: the slideshow holds through them (section 2), but the
  window does not answer in them.

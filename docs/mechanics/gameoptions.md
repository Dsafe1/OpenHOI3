# The game options window

`settings.gui`'s `menu_settings_ingame`, which the in-game menu's Game Options opens (`ingamemenu.md`): four tabs - Game,
Video, Audio, Controls - an Apply and a Back, over the menu's picture. It holds the player's `settings.txt` (`settings.md`)
and writes it. Read out of the original (`reversing/findings/FINDINGS-settingswindow.md`), and set against
a reference `settings.txt`, which the original wrote; that Apply with nothing to restart shuts the whole menu was
confirmed in the original. `confirmed` unless marked.

**[exe]** marks a rule the original's executable holds, **[mod: ...]** what a file may change.

## 1. Opening it, the tabs, Back

- **Game Options** shows the window and hides the menu's six buttons; the menu's window and picture stay up behind it.
  It pauses nothing of its own - the menu has. Nothing in it has a tooltip [exe].
- **The tabs** `settings_tab_1` to `_4` [mod: settings.gui] are **plain buttons**, not checkboxes: each hides the tab
  shown and shows `menu_settings_GAME`, `_VIDEO`, `_AUDIO` or `_CONTROLS` in its place [exe]. Nothing marks the one
  chosen. *Ours:* the tab's button is marked chosen, which only a mod's button look shows - in an enhanced game, a
  picture and a colour for its words (`frontendlook.md`, section 6); BlackICE's amber line under the open tab. **The window opens on Video the first time** and afterwards on the tab last shown [exe].
- **Each opening makes every control again from the settings** - all but the autosave frequency's, which is read from
  them once, as the window is made [exe]. So what was not applied is dropped at the next opening, the autosave choice
  apart.
- **Back** (`BackButton`, no shortcut) puts the three volumes back as they were when the window opened, then runs the
  menu's close, which goes **back to the menu's six buttons** (`ingamemenu.md`, section 2). **Escape**, which Back does
  not take, closes the menu the same way **without** putting the volumes back (*inferred*).
- `SettingsMustRestartWindow`, in the same file, is never shown [exe]; the restart notice is a `DefaultInfoDialog`
  (section 2).

## 2. Apply

`ApplyButton`, in order [exe]:

1. **every tab's choices into the settings** - the Video tab's boxes and sliders, the autosave frequency, the gamma, the
   volumes (and they become what Back puts back), scroll speed and zoom speed, `counters_checkbox` and
   `legacy_camera_checkbox` as they stand - here the legacy camera's box alone: the counters' box is put away and
   `alwaysCounters` left as the file has it (section 3);
2. **whether a restart is asked**: where the mode or the refresh rate chosen is not the one the game runs at - and, in
   the original, where the multisampling chosen is not the settings', which no row chooses here (section 3). The running rate is looked for **among the first mode's rates**, as far as the
   chosen mode has rates - the original's slip, which can ask a restart with nothing changed where the first mode's
   rates are not the running mode's. The size and rate chosen are stored either way. **Nothing changes the screen**: they
   take effect at the next start;
3. **`settings.txt` written** (`settings.md`, section 2). Where that fails, `DefaultInfoDialog` says `SM_ALERT` "Alert",
   `SM_WP` "Error writing to the settings-file. Check that the file is not write protected and try again" [mod:
   frontend.csv] - and the window stays up, the choices already in force;
4. **with a restart asked**, `DefaultInfoDialog` says `RESTART_REQ` "Restart Required", `RESTART_REQ_DESC` "You must
   restart the game for these changes to take effect." [mod: misc.csv], and the window closes once - back to the menu's
   six buttons, the notice over them;
5. **without**, the window's close runs **twice**: the first goes back to the six buttons, the second finds nothing of
   the menu's own up and **shuts the menu** - the game left paused, the menu having been opened again on the way
   (`ingamemenu.md`, section 2). Confirmed in the original.

## 3. The tabs

### Game

`autosave_value` [mod: settings.gui] shows the frequency's key, which is its name - `NEVER` "Never", `WEEKLY`, `MONTHLY`
"Monthly", `HALFYEAR` "Half Year", `YEARLY` "Yearly", `FIVE_YEAR` "Five Years" [mod: localisation]. `increase_` steps
up and **wraps from Five Years to Never**, `decrease_` steps down and wraps the other way [exe]. It reaches the settings
only on Apply, and **outlives Back**: shown again at the next opening and stored by any later Apply. Applied, it is
the frequency the autosave goes by from the next day on (`savegame.md`, section 11).

**The multiplayer port, ours** - asked for by the user: "These settings need a place in the menu:
Multiplayer port, Original cursors or system arrow ... The multiplayer port setting should go into the 'game'
section". It is the settings' `openhoi3_port` (`settings.md`, section 1; `docs/multiplayer.md`, section 13), a setting
of every game, so the row is shown in any game, a faithful one too:

- **A mod's interface files declare it**, in the window that holds the enhanced rows, `openhoi_game_options`
  (section 5): `openhoi_port_label`, whose text is the file's own, and `openhoi_port_value`, an `editBoxType`
  (`CPortRow`). In an enhanced game that window is made as before; in any other it is made only where a file declares
  it - with no report where none does - and the four enhanced rows' elements in it are put away. With no row
  declared the port is the file's alone, as it was.
- **The box takes digits alone, five at most** (`CEditText.Accepts`, `MostCharacters`), and gives the keyboard up to a
  press anywhere else. Each opening fills it with the port.
- **Apply stores what it says where that is a port, 1 to 65535**; anything else - an empty box, nought, a figure too
  large - keeps the port there was. It is written to `settings.txt` with the rest, after `lasthost` and only where it
  is not 19390, and is the port of the next game hosted or joined; one hosted already keeps its own. No restart is
  asked.

BlackICE's row is the last of `interface/openhoi/gameoptions.gui`, 46 below the event windows' heading, the box on a
field of the engine's own drawing and its heading `OPENHOI_OPT_PORT` "Multiplayer Port". Tried with `--click`
in BlackICE's working copy: 19555 typed and applied was written to the file, and shown at the next opening.

**Compressed saves, ours** - built: a save written as a zip archive of its text (`savegame.md`, section
30; `docs/compatibility.md`, entry 49). It is `compress_saves` in `openhoi_settings.txt` (section 5), the player's
choice in any game, a faithful one too. **Where the file or the key is missing the game says: an enhanced game
compresses, a faithful one writes the text the original opens** (the user's word; built on in any game):

- **A mod's interface files declare it**, in `openhoi_game_options` beside the port's row: the checkbox
  `openhoi_compress_saves_checkbox` and its label `openhoi_compress_saves_label`, whose text is the file's own
  (`CCompressSavesRow`). The window is made as for the port. With none declared the file alone sets it - **so a
  faithful game whose mod declares no box, the base game among them, writes plain saves unless the file says
  `compress_saves = yes`**.
- **Ticked is compressed.** Each opening ticks it from the file, or - no key - as the game does by itself: ticked in
  an enhanced game, unticked in a faithful one.
- **The box and its label carry the tooltip `OPENHOI_OPT_COMPRESS_SAVES_TIP`**, the mod's words - that a save is about
  half the size, and that a compressed save opens only here, so a player who wants saves the original opens unticks it.
  A table without the key shows it as itself.
- **Apply writes it only where the box differs from what the opening showed** - in an enhanced game too, where the
  rest of that file is written always: a key nobody chose is not written, since one file may be an enhanced mod's and
  a faithful game's alike, and the faithful game's saves stay the original's by it. The
  next save goes by it: each save reads the file as it is written (`CEnhancedSettingsFile.CompressSaves`). No restart.
  Back drops it.

**The paragraph below is of the earlier build**, when the box was ticked with no file in any game; the box
has not been tried with `--click` since. Tried with `--click` on 2026-12-09 in the base game, the 1942 save loaded under a stand-in mod that declares the box
below the autosave row in a faithful game (not committed): the box ticked at the first opening with no file, unticked
by a click and its tooltip shown under the pointer; Apply wrote `compress_saves = no` and the save dialog's save after
it was the text; at the next opening the box was unticked, ticked and applied wrote `yes`, and the save after it was
an archive whose entry is the text the plain save held, to the byte - 7,029,306 bytes for 22,335,646 at `Optimal`;
that save loaded with `--load=` and a day was run on it. **BlackICE's
`interface/openhoi/gameoptions.gui` and `localisation/openhoi/options.csv` do not declare it yet** (the worklist's
*Loose ends*).

### Video

| control | holds | the rule [exe unless marked] | takes effect |
| --- | --- | --- | --- |
| `resolution_value` and its buttons | `graphics.size` | the screen's modes in their order, wrapping; a change sets the rate back to the mode's first. Text `1920x1080`, and while a restart is waiting the one asked for in brackets, `1920x1080 (1600x900)` | the next start |
| `refreshrate_value` and its buttons | `graphics.refreshRate` | the chosen mode's own rates, wrapping. Text `60 Hz`, bracketed as above | the next start |
| `multisample_value` and its buttons | **ours: the window's mode**, `window_mode` in `openhoi_settings.txt` | below. In the original the row is `graphics.multi_sampling`: the sample counts the screen supports, nought between the greatest and the least, the bare number, both buttons greyed where none is supported, at the next start | **at Apply, at once**, and at every start after |
| `gamma_slider` | `graphics.gamma` | 0 to 100, step 1 [mod: settings.gui]; the screen scaled by **value / 50, held to 0.1 and 1.9**, every channel and cut at full - a brightness scale, not a power curve; 50 is the screen as it is | **at once, as it moves**; stored at Apply. **Back does not undo it** - the next opening puts the stored one back |
| `counter_slider` ("Counter Dist.") | `counter_distance` | 0 to 100 [mod: settings.gui]; **the distance is five times it**, 0 to 500 | at Apply |
| `counter_scale_slider` | `counter_scale` | 0 to 2, step 0.1 [mod: settings.gui] | at Apply |
| `counters_checkbox` with `counters_label` | **ours: greyed, or put away for a slider a mod declares for the interface's scale**, `ui_scale` in `openhoi_settings.txt` | below. In the original the box is `alwaysCounters`: ticked is yes; set from the settings at each opening, read as it stands at Apply, in force at Apply | the scale: **as its slider is let go**, kept at Apply, and at every start after |
| `hierarchy_checkbox` | `render_hierarchy` | ticked is yes | at Apply |
| `unit_name_checkbox` | `show_unit_names` | ticked is yes | at Apply |
| `trees_checkbox` | `renderTrees` | ticked is yes | at Apply, at once: off hides the trees; on shows those the map was made with, none where it was made without them [exe] |
| `water_checkbox` ("Advanced Water") | `simpleWater` | **ticked is no** | at Apply |

Looks wrong and is the original's: the slider's position comes of the distance through the slider's own report, so a
`settings.gui` without `counter_slider` makes every Apply multiply the distance by five.

**The window's mode stands where the original has its multisampling**, in every game, a faithful one too - decided:
"Window modes. Fullscreen, Windowed, Borderless Window. I think we can place the setting in the video
category by replacing the 'multisample level' setting" (`docs/compatibility.md`, entry 33). Ours throughout:

- **The row is the original's own elements**, found by their names as ever - `multisample_label`,
  `multisample_value`, `decrease_multisample_button`, `increase_multisample_button` - so a mod's `settings.gui` lays
  it out as it lays out the original's. The heading's text is set over the file's `SM_MULTISAMPLE`: the text of
  `OPENHOI_WINDOW_MODE` where a table has that key, else "Window Mode". The value is the text of
  `OPENHOI_WINDOW_MODE_FULLSCREEN`, `_WINDOWED` or `_BORDERLESS`, else "Fullscreen", "Windowed", "Borderless
  Window". The original's tables have none of the four keys; a mod may give them words.
- **The buttons go round the three**, in that order, either way, never greyed (`CGameOptions.StepWindowMode`).
- **What each is** (`CGameOptionsWindow.ApplyWindowMode`): *Fullscreen* is the screen for the game alone, the
  engine's exclusive full screen; *Borderless Window* is a window with no frame over the whole screen, the engine's
  plain full screen, with the other programs a key away; *Windowed* is a framed window of the size the run started
  at, centred on its screen, made as large as the screen allows where it would otherwise not fit on it. The screen's
  own mode and rate are never changed (*The resolution*, below).
- **At each opening** the row shows the mode stored, or - none stored - the mode the window is in.
- **Apply puts it in force at once, with no restart asked**, and stores it where it is a choice: another than the
  one stored, or, with none stored, another than the window was in. So a player who never touches the row has no
  mode stored, and the window goes by the settings' `fullScreen`, as the original's does.
- **It is kept in `openhoi_settings.txt`**, this engine's own file beside `settings.txt` (section 5), as
  `window_mode = fullscreen`, `windowed` or `borderless` - in a faithful game too, which reads nothing else of that
  file; the other keys are written back as they were. The original's `fullScreen` is never written by the row, only
  read at the start where no mode is kept: `settings.txt` is the original's too, and a third value there would be
  its to misread. A failure to write is told as the settings' own is.
- **At the start** the program reads the key and puts the window in that mode before the first screen
  (`Main._Ready`); with none stored, **the settings' `fullScreen` chooses**, as the original starts: yes is
  Fullscreen, no is Windowed (`CScreenResolution.StartMode`). **Not when run from the editor, nor in a run a script
  drives** (`--click=`, `--screenshot=`), whose windows stay as they were opened; and a window that takes no focus
  (`no_focus` in an `override.cfg`, a developer's background test game) is never made to cover the screen - it is
  made a window of the settings' size whatever the mode.
- **The samples** are what `settings.txt` says, applied as a session starts as before, and written back
  unchanged; no row chooses them. They smooth the stair-stepped edges of what is drawn, at a cost in frame rate.

Tried with `--click`: the row under its heading, the arrows stepping it, and Apply on Borderless
Window covering the whole screen and storing the key with the file's other keys kept. "Borderless Window" just
fits between the row's arrows in the original's layout. Not tried: Fullscreen, and the start reading the key,
which only an exported game does.

**The resolution** - the settings' `graphics` `size`, as the original takes it at its start: a window of that size,
or with `fullScreen` the screen switched to that mode [exe] (`reversing/findings/FINDINGS-settingswindow.md`,
section B.2). A player with no file, or a file with no `size`, has the primary display's size, as the original's
constructor takes it (`settings.md`, section 1). Here, as the run begins (`Main._Ready`, `CGameOptionsWindow.StartWindow`):

- **Windowed** is a framed window whose inside is that size, centred in the room its screen leaves; with its frame
  larger than that room, as large as the room. The map and the interface are drawn at the window's own pixels.
- **Fullscreen and Borderless Window keep the screen's own mode and rate**, which the engine cannot change; the map
  is drawn at the settings' height and stretched to the screen's - 900 on a screen 1440 high draws it at 0.625 of
  the screen, a size larger than the screen draws it finer - held to a quarter and twice
  (`CScreenResolution.MapScale`). The interface is drawn at the screen's own pixels on its canvas 1080 high whatever
  the size (`docs/compatibility.md`, entries 2 and 54), its scale being the player's own (below). The original's fall
  back to 1024 by 768 for a size its card does not offer in full screen is not made: any size is drawn.
- **The refresh rate is not applied** in any mode: a window and a full screen keep the screen's.
- **A size chosen on the Video tab waits for the next start**, with the original's notice, as before (section 2): the
  restart question compares with the size the run started at, not the settings' latest. Applying another window mode
  makes a window of the size the run started at.
- The start writes `Window: 1600x900, Windowed; settings 1600x900, the map drawn at 1 of it.` to the log.

**The counters box is greyed, and a mod may put the interface's scale in its place** - decided: "I want
do add a UI scale slider to openhoi3. The 'use counters' setting could be replaces by it since we dont support the
3d sprites anyways", and of how the slider comes to be there: "please make a mod declare it. If it doesnt get
declared simply show the old counter setting. Also please grey that setting and add a tooltip saying that it is not
supported" (`docs/compatibility.md`, entry 37; the counters' setting is entry 12). Ours throughout:

- **With no file declaring the row, the box stays**: `counters_checkbox` ticked whatever the file says, greyed and
  not to be pressed - its tick kept under the grey, where a switched-off checkbox otherwise shows its sheet's
  fourth frame (`interface.md`, section 7; `CGuiButton.KeepsTickWhileOff`) - its label beside it as the file has it, and over the box a tooltip of ours, the window's one - "Unit sprites are not
  supported: OpenHOI3 always shows units as counters." (`CUiScaleRow.CountersNotSupported`). That is the base game
  and any mod that declares nothing. `alwaysCounters` is left in `settings.txt` as it was read either way.
- **A mod's interface files declare the row**, as they declare every element: one window, `openhoi_video_options`,
  which the engine makes as a part of `menu_settings_VIDEO`, so that its positions are measured from that tab's
  corner (`CUiScaleRow`). In it: `openhoi_ui_scale_slider`, a `scrollbarType`; `openhoi_ui_scale_label`, whose text
  is the file's own; and `openhoi_ui_scale_value`, which the screen writes - `85%` - and a file may leave out.
  Whatever else the window declares, a picture behind the slider say, is drawn with it. With the window declared
  and its slider found, `counters_checkbox` and `counters_label` are put away. **The engine words nothing**: the
  heading is the mod's key, the value a figure. The slider's range is set to the scale's whatever the file gives
  it; its step is the file's, and a value between two steps of the scale goes to the nearer. The window is looked
  for among all that is loaded, so a mod for the faithful game may declare it in any `.gui` file - the original
  makes no window it does not ask for by name - and one for an enhanced game keeps it in `interface/openhoi/`
  (section 5). BlackICE's is `interface/openhoi/videooptions.gui`, its counter scale's row over again 29 further
  down, which is the box's own place, the heading `OPENHOI_OPT_UI_SCALE` in `localisation/openhoi/options.csv`.
  The first shape of it, the engine copying the tab's counter scale row, lasted a few hours.

- **What it scales.** An interface file's pixel is one unit of a canvas, and with no setting the canvas is 1080
  units high whatever the screen (`docs/compatibility.md`, entry 2; `interface.md`). The scale multiplies that: at
  0.5 the canvas is 2160 high and everything of the interface files half as large, at 1.5 it is 720 high. What is
  anchored to an edge or a corner stays there, so a smaller interface leaves more of the screen free and a
  larger one less; a window is never laid out again for it. **On a screen 2160 high 0.5 is the original's pixel
  for pixel**, on one 1440 high 0.75.
- **The map is not scaled** (`CMapView.ViewResized`): the camera keeps its height, so the same ground is shown
  before and after, and the counters, the province names and the rest of what is drawn on the map, which go by
  that height, stay as large as they were. The tooltips, the minimap and the bars over the map are interface.
  The same holds when the canvas changes its height for another reason - a window made taller than 16:9.
- **The range is 50% to 150% in steps of 5** (`CUiScale`). At 150% a 16:9 screen is left a canvas of 1280 by 720,
  which the original's own smallest modes are near; below 50% nothing would be read.
- **At each opening** the slider shows the scale stored, or - none stored - the one in force.
- **It is in force as the slider is let go** - after a drag, a click on its track, or a press or a hold of one of
  its end buttons (`CGuiScrollbar.Released`) - and not while it is held, as the gamma is: the window moves with
  the scale, and would move under the pointer that holds its slider. The figure follows the slider as it moves.
- **Leaving the window without Apply puts the scale back at once** - Back, Escape, the menu shut by anything
  else - to the one in force when the window opened (`CGameOptionsWindow.HideWindow`). The gamma, the original's
  own, is not put back so (section 4).
- **Apply stores it** where it is a choice, on the window mode's terms: another than the one stored, or, with
  none stored, another than the one in force when the window opened. No restart is asked.
- **It is kept in `openhoi_settings.txt`** as `ui_scale = 0.75`, in a faithful game too, written only once chosen;
  a figure outside the range is held to it. **The key is taken whether or not a row shows it**, so a player of a
  game with no slider may write it into the file by hand. `alwaysCounters`' `no` is still reported at the start
  and still read as yes (`settings.md`, section 1).
- **At the start** the program reads the key and scales the interface before the first screen (`Main._Ready`),
  in every run, the editor's too - **but not in a run a script drives**, one with `--click=` or `--screenshot=`,
  whose points are the canvas's as it is with no scale. `--uiscale=0.75` gives any run a scale, whatever the
  file says, and is the one way such a run gets one.

Tried with `--click`. In the base game: the box greyed with its tooltip under the pointer; and,
while the row was still the engine's own copy, a click on the slider's track taking it to 70%, Apply in the front
end scaling the main menu at once and writing the key with the file's other keys, Apply in a running game scaling
the bars and the minimap and leaving the map on the same ground, a game started at 70% and at 130% with a top
bar's tooltip at the second, the diplomacy screen at 70%, and a start with no script reading the stored key, by
its line in the log. In BlackICE's working copy, played from a linked stand-in install: the declared row in the
box's place with its heading and figure, a click on its track taking it to 70% and scaling the window at once, its plus button then 75%, Back putting 100% back with nothing stored, and Apply storing it; and the main menu at
75%. BlackICE as the install has it, with no such file, shows the greyed box. **Seen there**, both a
file's own size on a canvas larger than it was made for: below 100% the front end's backdrop no longer covers the
screen and the rest is black, and a country screen's haze, declared 1920 wide, stops short of the right edge. **A
mod mends both by listing them as elements that keep their size** (`interface.md`, section 9), as BlackICE does;
the base game, with no list, shows them so. Not tried: the other country screens and the larger windows off 100%.

**A window declared without the slider** - for the cursors' box below alone, say - keeps the counters box as if none
were declared, greyed and saying why, and puts away the scale's heading and figure where it gives them. At first
the whole window was put away then, the box left as its file has it.

**How the interface and the camera move, ours** - asked for by the user: "Make the UI tilting editable in
settings ... like a slider for the tilting level. Ah also on/off for camera tilting": rows a mod's interface files
declare on the Controls tab, in the window `openhoi_controls_options` (`CMotionRow`), made as a part of
`menu_settings_CONTROLS` - or of `menu_settings_VIDEO`, where a mod's declaration of that tab has a place for it, how things
move being a matter of looks more than of controls (the user):

- **The interface's sway**, the slider `openhoi_interface_sway_slider` with `openhoi_interface_sway_label` and
  `openhoi_interface_sway_value` ("75%"), 0 to 1: how much a mod's interface sways and leans with the map's camera
  (`CInterfaceMotion`): its plane's and its groups' motion is multiplied by it, and nought holds the interface still.
  In force as the slider moves; Back puts the old one back. **A tenth where the file has none** (the user: "By default the interface sway should be
  set at 10% if not defined by the user"); a file that has one keeps it, and nothing is written before an Apply.
- **The camera's sway**, the slider `openhoi_camera_sway_slider` with `openhoi_camera_sway_label` and `openhoi_camera_sway_value`, 0 to 1:
  how much the map's camera itself sways as it moves, a share of what the mod's map look gives (`turn_sway`, `tilt_sway`: `mapdraw.md`, section 9),
  a tenth where the file has none. In force as the slider moves; Back puts the old one back. It says nothing of the lean (`tilt_close`), which is the map look's
  alone. *It had a box here*, `openhoi_camera_lean_checkbox`, taken out at the user's word (2026-12-31): `camera_lean` in an older file is read quietly and dropped.
- **The unit counters' motion**, the box `openhoi_unit_motion_checkbox`: ticked, the counters travel, turn and fade
  where the mod's map look asks (`mapunits.md`, section 13); unticked, each is where its unit is at once.
- **The battles on the map**, the box `openhoi_battle_effects_checkbox`: ticked, the player's battles show as fire,
  smoke and aircraft where the mod's map look asks (`mapbattles.md`); unticked, a battle has its marker alone.
- **The allies' battles on the map**, the box `openhoi_allied_battles_checkbox`: ticked, the battles of the player's allies in
  provinces he sees show too, their markers where the mod declares one (`combatview.md`, section 8) and their effects; unticked, his own alone.
- **The map dragged by the right button**, the box `openhoi_right_drag_checkbox` (`map.md`, section 8): ticked until the player unticks it; unticked, and with no such box declared, the right button
  only gives orders. In an enhanced game alone.
- **Apply keeps them** as `interface_sway`, `camera_sway`, `right_drag`, `unit_motion`, `battle_effects` and `allied_battles` in `openhoi_settings.txt` - in an enhanced game always,
  in any other where they differ from the file's - and puts them in force at once (`CInterfaceMotion`). With no window
  declared the file alone sets them.

**The mouse cursors, ours** - asked for by the user, the cursor "into the 'video' one": the original's own
cursors or the system's arrow, `game_cursors` in `openhoi_settings.txt` (`cursors.md`, section 4), in any game, a
faithful one too:

- **A mod's interface files declare it** in `openhoi_video_options`, beside the interface's scale: the checkbox
  `openhoi_cursors_checkbox` and its label `openhoi_cursors_label`, whose text is the file's own (`CCursorsRow`). With
  none declared the file alone sets it, as before.
- **Ticked is the original's cursors.** Each opening ticks it from the file, or - no file - from the cursors shown.
- **Apply puts the choice in force at once** (`CGameCursors.Enabled`), with no restart, and writes it where it differs
  from the file's - in an enhanced game always, with the rest of that file. Back drops it.

BlackICE's box is `interface/openhoi/videooptions.gui`'s, one row of boxes under Advanced Water, its label
`OPENHOI_OPT_CURSORS` "Game cursors". **To make room for both rows** BlackICE's `settings.gui` stands the box 24 higher
in both windows, the in-game one and the front end's - the title, the frame, the tabs and the tabs' windows; Apply and
Back stay. **And both frames are 24 taller**, BlackICE's `gfx/interface/settings_bg.dds` and
`frontend_settings_bg2.dds`, so that each reaches Apply again as it did: a band of rows from their middle stretched,
their edges and corners kept pixel for pixel (asked for by the user: "Could you try expanding the
background image for the settings menu?"). Tried with `--click` in BlackICE's working copy: the box
unticked and applied wrote `game_cursors = no`, the next opening showed it unticked, and both windows' frames
reached their buttons with every row inside.

**The display, ours** - asked for by the user: "lets also implement the 'adapter' setting", the row
"under Refresh Rate". It is the settings' `graphics` `adapter` (`settings.md`, section 1), which the original reads as
it makes its device and no window of its sets; the start puts the game on it (`CAdapterScreen`). In any game, a
faithful one too:

- **A mod's interface files declare it** in `openhoi_video_options`, as a row of the original's kind:
  `openhoi_adapter_label`, whose text is the file's own; `openhoi_adapter_value`, which the screen writes; and the
  arrows `decrease_openhoi_adapter_button` and `increase_openhoi_adapter_button` (`CAdapterRow`). With none declared
  the file alone sets it, as before.
- **The arrows go round the displays, wrapping**: one adapter for each display, the first the primary and the rest the
  engine's other screens in order, as the start counts them. Each opening shows the settings' adapter, or the first
  where the displays do not reach it.
- **The value is the localisation's** - the engine words nothing: `OPENHOI_OPT_ADAPTER_PRIMARY` for the first and
  `OPENHOI_OPT_ADAPTER_OTHER` for the rest, each with `$NUMBER$`, the adapter counted from one, and the display's size
  in `$WIDTH$` and `$HEIGHT$`.
- **Apply, where the arrows have chosen another, stores it and moves the game there at once**
  (`CGameOptionsWindow.ApplyAdapter`, which the start uses too), before the window's mode is put in force, so a full
  screen goes on the display chosen; no restart is asked. An Apply that leaves the row as it opened moves nothing, so
  a window dragged to another display stays where it is. `settings.txt` writes the adapter only where it is not the
  first, as the original's writer does.

BlackICE's row stands under the refresh rate, as the original's rows of arrows do: its `settings.gui` puts the window
mode's row and all below it on the Video tab 40 further down in both windows, its `videooptions.gui` its own two rows
with them, and Apply and Back 40 further down; the two frames are 64 taller than the original art, the 24 above and 40
more, by the same stretch, and so is the in-game menu's picture behind them, `gfx/interface/menu.dds`, by 40 - the
dark under its wave stretched - so that it reaches below the buttons again. That picture was DXT3 and is written
uncompressed, as the frames are, with a chain of mipmaps down to one pixel both ways: Godot's decoder refuses a chain
that stops short. Its words are "Display" and "1: 2560x1440" - the primary's text no longer than the
others', the room between the arrows holding no more. Tried with `--click` in BlackICE's working copy, on
three displays: the row under the refresh rate in both windows, the right arrow stepping from "1: 2560x1440" to
"2: 1920x1080", and Apply writing `adapter=1`.

**BlackICE lays both windows out anew** in its front end's look (`frontendlook.md`, section 6), on its
`openhoi-frontend` branch: 560 by 700, centred, each row its name on the left and its control on the right, with
pictures and fonts of its own and its two `openhoi_` windows laid out with them - so the stretched frames above, the
in-game menu's picture among them, are no longer what either window shows there. Every element keeps its name.

### Audio

`mastervolume_slider`, `effectvolume_slider`, `musicvolume_slider`: 0 to 100, step 1 [mod: settings.gui], into
`master_volume`, `sound_fx_volume` and `music_volume` - **as they move, before Apply**; Back puts them back. All three are
greyed where `master_volume` is below nought, which only a file edited by hand can make it [exe].

**Each sound by itself, ours**, an enhanced game's: a part of the tab under the three (`CSoundVolumesRow`, `CSoundVolumesView`), the volumes
of `sound.md`, section 9, which a page of a mod's windows may set too.

- **A mod's interface files declare it**: the window `openhoi_sound_options`, made as a part of `menu_settings_AUDIO`, with the list
  `openhoi_sounds_list` and the key `openhoi_sounds_reset_all`; and the two rows the engine fills the list with, `openhoi_sound_group_entry` and
  `openhoi_sound_entry`, each with `name`, `volume_slider`, `volume_value` and `reset`, the first with `open`, the second with `try`.
- **And the groups**, in `interface/openhoi/sounds.txt`: `sound_group = { title = <key> sounds = { ... } }`, in their order, of the frontmost
  layer that has any. `others = yes` takes in every sound no group names; `hidden = yes` leaves its sounds out - those the game never plays.
  A sound the game has not is passed over, and a group with none is not shown. With no groups the part is not there.
- **A group's row opens to its sounds'**, all shut at first. Its slider stands at their average, rounded, and moved gives each of them its
  figure. A sound's words are `OPENHOI_WIN_SOUND_` and its name in capitals, or its name where there is no such text.
- **Heard as a slider moves**, one that is playing too. `try` plays a sound and stops it while it plays; where nothing is heard - its volume, the
  effects' or the master at nought - the window is told `silent = yes`. A sound tried is stopped as the options are shut.
- **Leaving without Apply puts them back**, by whatever way; until then they are kept shortly after each change, as from the page.

### Controls

`scrollspeed_slider` and `zoomspeed_slider`: 0 to 100 [mod: settings.gui], into `scroll_speed` and `zoom_speed` **at
Apply**, held there to **at least 5 and 1** [exe]. `legacy_camera_checkbox` into `use_legacy_camera` at Apply - and
**never set from the settings**: it starts unticked as its file leaves it, so Apply without ticking it turns the legacy
camera off, and the file then says so [exe].

### Accessibility

**A fifth tab, ours**, in any game whose mod declares it - asked for by the user: "We need an accessibility tab to the settings, and move
all the appropriate options there. We also need an option there to disable all UI animations. Oh and battle effects."

- **A mod's interface files declare two windows** (`CAccessibilityTab`): `openhoi_accessibility_tab`, with the tab's key
  `openhoi_settings_tab_accessibility`, and `openhoi_accessibility_options`, shown in the place of the other tabs' windows. The engine
  makes both as parts of the options' window, the main menu's and the game's. With either missing there are the original's four tabs.
- **Any row of the engine's own may stand in it**: the interface's scale, the density, the cursors' box, *Legacy map*'s row of the enhanced ones
  and the rows of how things move, each by the element names it has elsewhere. The engine looks for a row there first and then in the
  window it is described with above and in section 5; so nothing is there twice, and a mod without the tab has every row where it was. A
  row's fact (section 5) is told to the tab too.
- **How fast the interface moves**, the slider `openhoi_interface_speed_slider` with `openhoi_interface_speed_label` and `openhoi_interface_speed_value`:
  `interface_animation_speed` in `openhoi_settings.txt`, from 25% to 200% (`uilanguage.md`, section 14.3), 100% until chosen, which is the slider's middle. **Its lower end is off**, the figure then the mod's
  `OPENHOI_OPT_OFF`: nothing moves (section 14.2 there). The range is the engine's, the step the file's `stepSize`. **In force as it is let go**, no restart; leaving without Apply puts it
  back. *It was a box*, `openhoi_interface_animations_checkbox`, until the user asked for a slider (2026-12-31): `interface_animations = no` in an older file is off, and the key is not written back.
  The tab is told `animations`, `yes` or `no`. No other row is locked by it: the sway's slider moves with the animations off too, and what it is set to holds
  as they are on again (the user: "If interface animations is off it doesn't allow you to use sliders").

BlackICE has there the interface's scale, its density, the map in the original's colours, the cursors, and then the motions: the interface's speed, the
sway, the camera's sway, the map dragged by the right button, the units' travel, the battles on the map and the allies'. The gamma stays on its Video tab: it is set once, to
the monitor, not to the eye.

## 4. What looks wrong and is built so

1. Apply with nothing to restart shuts the whole menu (section 2).
2. The refresh rate is looked for among the first mode's rates, at each opening and at Apply (sections 2 and 3).
3. The autosave choice outlives Back (section 3).
4. A gamma moved and not applied stays on screen after Back (section 3).
5. The legacy camera box is never set from the settings (section 3).
6. Escape leaves without putting the volumes back (section 1, *inferred*).

## 5. An enhanced game's rows

**Ours, built** (`docs/enhanced.md`, *Interface*; `docs/blackice.md`, step 6). In an enhanced game the Game
tab holds five rows more, below the autosave frequency; in a faithful game the window is the original's and none of
this is there. They stand on the Game tab and not on a tab of their own by the user's choice: the window
is 240 wide and its four tabs fill it, in the base game and in BlackICE, and a fifth declared in `settings.gui` the
original would draw, its contents never hidden.

- **The mod's interface files declare them**, as they declare every element (the user's word: "it should
  become its own elements in the .gui files", the utility's windows having to come the same way): one window,
  `openhoi_game_options`, which the engine makes as a part of `menu_settings_GAME`, so that its position is measured
  from that tab's corner. In it, for each of the rows `premonth`, `timed`, `edge`, `event`, `popup` and `legacy`: `openhoi_<row>_label`,
  whose text is the file's own; `openhoi_<row>_value`, which the screen writes; and the arrows
  `decrease_openhoi_<row>_button` and `increase_openhoi_<row>_button` (`CEnhancedOptionRows`). The names are the
  contract, as everywhere; the layout is the mod's. With no file declaring the window there are no rows, reported as
  any missing window is. The first shape of it, the engine copying the tab's autosave row, lasted an hour. The same
  window holds the port's row (section 3), which any game shows; a game that is not enhanced makes
  the window where a file declares it, these six rows' elements put away.
- In a window declared in the interface language each row's choice is a fact under the row's name (`uilanguage.md`, section 13.4): `edge` and `legacy` `on` or `off`,
  `premonth`, `timed`, `event`, `popup` likewise by the end of their value's key (`event_left`).
- **A mod keeps such files in `interface/openhoi/`**, a folder of its own, read after `interface/*.gui` and only in an
  enhanced game (`CGuiTypes.EnhancedDirectory`). They are not in `settings.gui` because the original reads that and
  draws what it finds in a window it makes - every child a window declares is built, shown and drawn with it, asked
  for by name or not. **The original never opens a subfolder of `interface`, `localisation` or `script`**: its
  listing takes one folder and drops directories, and it lists `script` not at all - read
  (`reversing/findings/FINDINGS-guifolders.md`). BlackICE's is
  `interface/openhoi/gameoptions.gui`, each row its `settings.gui`'s autosave row 46 pixels further down.
- **Each is stepped by its arrows and wraps at its ends**, as the frequency above them (`CEnhancedOptions`):
  - *Save before the month ends*: Off, then 1 to 27 days before the 1st of the next month (`savegame.md`, section
    11.1);
  - *Save on a timer*: Off, then 5, 10, 15, 20, 30, 45, 60, 90, 120, 180 and 240 minutes of real time. The file may
    hold any figure from 1 to 240; one between two steps goes to the step beside it at the first press;
  - *Scroll at the screen's edge*: On, Off - Off leaves the map still with the pointer at an edge, the arrow keys and
    the drag as they were (`map.md`, section 8); the lobby's map as well as a game's, at once where it is set in
    the front end;
  - *Event windows*: Default, On the left, In the middle - where a country event's `EventWindow` stands across the
    screen: nought, or half of what the screen is wider than the window, at the height its file gives it. Default
    leaves it where the file puts it. A province's event window is never moved. The next window shown goes by it; no
    restart is asked;
  - *Message popups*: the same three, for every message's popup - the default one, a battle's and an election's -
    which is then set across the screen the same way before the cascade moves it (`messages.md`, section 4): at the
    left the first stands 10 in from the edge, each after it 10 further right and down, as from the file's place.
    The height stays the file's. Its values are worded by the event row's keys. **A mod may leave this row out** -
    asked for after BlackICE's file had the other four - and a file without it is not told of it, the row simply not
    there (`CEnhancedOptions.OptionalRows`). BlackICE's port row stands on one line, its name left of its box, to
    keep the compressed saves' box above the window's buttons.
  - *Legacy map* (the user's names for it: Daltonic map colours, then Legacy map): Off, On - **Off lets the mod's effect files draw the
    map in colours of their own, On keeps the colours they draw without** (the row `legacy`, the key
    `legacy_map`, off until chosen). The engine defines `OPENHOI3_MAP_COLOURS` for the effect files unless it
    is on (`shaders.md`, section 2), and Apply has the map's ways of drawing the land take the files again at once, in
    the front end and in a game. With a mod whose files name nothing of it, the row changes nothing. BlackICE's
    terrain file draws its countries rich over the ground's relief where it is defined, and the original's colours
    otherwise - the original, which defines nothing, draws those.
- **Every word is the localisation's** (the user's word: "Please dont build it in. Always use
  localisation."): the engine words nothing, and a key no table has shows as itself, as every missing text does. A
  label's key is whatever its file says. A value's is the engine's (`CEnhancedOptionsText`): `OPENHOI_OPT_OFF`,
  `OPENHOI_OPT_ON`, `OPENHOI_OPT_PREMONTH_ONE`, `OPENHOI_OPT_PREMONTH_DAYS` with `$DAYS$`, `OPENHOI_OPT_TIMED_MINUTES`
  with `$MINUTES$`, `OPENHOI_OPT_EVENT_DEFAULT`, `OPENHOI_OPT_EVENT_LEFT`, `OPENHOI_OPT_EVENT_CENTRE`. **A mod keeps such
  tables in `localisation/openhoi/`**, read after `localisation/*.csv` and only in an enhanced game
  (`CLocalisation.EnhancedDirectory`); a key both have keeps the first text, as between any two tables. BlackICE's are
  in `localisation/openhoi/options.csv` (in `localisation/` itself for a day, where the original read them too). A
  value has the width between the two arrows and no more.
- **Made again from their file at every opening and stored by Apply**, after `settings.txt` is written: in force at
  once and written to **`openhoi_settings.txt`** in the player's folder, beside `settings.txt` and not in it - the
  original reads that one too and has to find it as it wrote it (`CEnhancedSettingsFile`; UTF-8, six keys:
  `premonth_autosave_days`, `timed_autosave_minutes`, `edge_scrolling`, `event_window` and `popup_window`,
  these two `default`, `left` or `centre`, and `legacy_map`). A failure to write is told as
  the settings' own is. **Two more keys are in that file and no row shows them**: `window_key` and
  `window_theme`, the key and the look of a mod's own windows, set from a page of theirs (`modwindows.md`, section
  6.4); the rows are made from the file and Apply writes those two back as they were (`CEnhancedOptions`). And
  **`game_cursors`**, the original's own mouse cursors or the system's arrow, in any game, read as the
  program starts and set by the Video tab's box where a mod declares it (section 3; `cursors.md`, section 4). And **`auto_renew_research`**, `yes` or
  `no`, the tick by the technology screen's queue, set there and written as it is pressed (`technologyscreen.md`, section 6.1). (`wiki_galleries`, the
  Wiki's switch between galleries and tables, was in it for a day and is now read quietly
  and dropped; `wiki.md`, section 5, *Galleries*.) And **`wiki_theme`**, `classic`, `light`, `dark` (the default) or `army`, the look
of the Wiki's window and its pages, in any game, set by its menu's *Theme* and written as it is chosen - `material`, the
dark look's first name, is read as `dark` and not reported; Apply writes it back as the
file had it (`wiki.md`, section 5, *Themes*). And the rest of the Wiki window's own, on the same
terms: **`wiki_font_size`**, `small`, `normal` (the default) or `large`, set by its menu's *Font size*;
**`wiki_explanations`**, `yes` or `no` (the default), its menu's *Show explanations*, both written always; and
**`wiki_window = { left top width height }`**, where the window was left and how large in the library's pixels, written
once the player has moved or sized it and let go - not before, the window then opening at 1280 by 720, centred - and
a place smaller than 200 by 120 reported and dropped (`wiki.md`, section 5, *The window's size and place*). And
**`compress_saves`**, `yes` or `no`, whether a save is written as a zip
archive of its text, in any game - with no key, `yes` in an enhanced game and `no` in a faithful one -
written only once chosen and set by the Game tab's box where a mod declares it (section 3;
`savegame.md`, section 30). And
**`sound_volumes = { <sound> = <0 to 99> ... }`**, how loud the player has set single sound effects, an enhanced game's, set
from a page of a mod's windows (`sound.md`, section 9). And
**`observer_choices = { <event> = "<option>" ... }`**, what the player chose for the last observer game otherwise than the mod's file has it,
written as the game is started (`observer.md`, section 2). **Apply
lays the five rows over the file as it stands at Apply**, read again (`CEnhancedOptions.Apply` takes
the settings to lay them over), not over the copy taken as the window opened, so that what the Wiki, a mod's window or
the map palette wrote while the options stood open - the Wiki's look, text size, explanations and place, a mod's
window key and look - is not put back; the session's copy is set from what Apply writes. At first an enhanced game's
Apply wrote back the whole copy from the opening, the branch for a game not enhanced already reading the file. Back drops what was not applied. The front end's Settings window has the rows too.
- **Checked with `--click`**, BlackICE's working copy played from a linked stand-in install: the rows
  drawn from its `gameoptions.gui` and worded from its table, stepped, applied - `openhoi_settings.txt` written and `settings.txt` byte for byte what it
  was - and in a second run an event's window at the left where the mod's file puts it in the middle, at the same
  height, and `autosave_premonth.hoi3` written on 30 January. The timer and the edge were tried by their tests alone.
  The message popups' row the same way, from a player's folder naming the working copy: drawn and worded, stepped
  from Default to On the left, applied - `popup_window = left` written - and the popups of the next three days at the
  left, cascading; with `default` beside it, the control, at the mod's own place near the middle.

BiceLib offers the same four on its overlay's Options pages (`docs/bicelib/features.md` of the mod's repository), with
a file name of the player's choosing for each save and any minute from 1 to 240; here the names are fixed and the
timer goes by steps. Its event window choice rewrites the mod's own interface file and asks a restart.

## Ours

- **The screen's modes**: the original asks the graphics card for every mode of at least 1024 by 720, in the driver's
  order. Here the list is the size and rate the settings name - with the screen's own rate beside it where the screen is
  that size - and the screen's own size where it is another, and the game is taken to run at what the settings named as
  it started. The
  sample counts that may be had are 2, 4 and 8, the engine's.
- **What waits on a start is applied at one, but for the screen's mode**: the size makes a window of it, or draws the
  map at it in a full screen; the screen's own mode and rate are never changed (section 3, *The resolution*;
  `docs/compatibility.md`, entry 54). Multisampling is taken at the session's start. **The window's mode is the
  player's own choice on the Video tab** (section 3), kept in a file of ours; with none chosen the settings'
  `fullScreen` says, as the original's start.
- **The settings nothing here drives yet** are kept, shown and written all the same: the mouse speed,
  which no window sets. `settings.md`, section 1, says of each setting whether it is applied and from when; this list named the
  volumes, the scroll speed, the zoom speed, the legacy camera, the trees, the water, the unit names and the counter distance and scale
  until each was.
- The gamma is a layer over everything drawn, where the original's is the screen's own ramp - which Direct3D applies
  only in full screen, by its documentation; here it applies in a window too.

## Not established

- What the original's `simple` and `categories` settings mean; both are read and written as they are.
- Which `settings.txt` a mod reads - its user folder's has one; mods are not played here yet.
- Whether dragging a slider gives fractions.

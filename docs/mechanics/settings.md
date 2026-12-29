# Settings: the player's `settings.txt`

The player's settings are the original's own: `settings.txt` in `Documents\Paradox Interactive\Hearts of Iron III`, the
file the original writes as it is played - **not** the one shipped beside its executable. Read as a session starts
(`Content/Settings`, `CUserSettingsReader`) by the user's decision, and **written as the original writes
it** by a later decision (`docs/compatibility.md`, entry 13): by the game options window's Apply (`gameoptions.md`)
and as a session ends, the original writing it every time a game is left (`CUserSettingsWriter`). With no file, the
original's defaults stand. The same folder holds the player's message settings, `messagetypes_custom.txt`, which the
in-game menu writes too (`ingamemenu.md`, section 5). **With a mod both are the mod's player folder's**,
`...\Hearts of Iron III\<user_dir>`, the original's write folder then (`mods.md`, section 2; compatibility entry 13 says
where the original's reading falls through and this does not). Read out of the original
(`reversing/findings/FINDINGS-settingswindow.md`, sections B and C) and set against a reference file.

## 1. What is read

The file is Clausewitz script. Every key the original's writer writes is read, so that it is written back whole; the
defaults are the original's constructors' [exe]. A number is a figure, not thousandths.

| key | default | what it does here |
| --- | --- | --- |
| `gui = { language }` | `l_english` | **applied**: the language the localisation is read in, once a run; any word but the thirteen `l_` words is English (`localisation.md`, section 1) |
| `gui = { has_set_language }` | no | read and written |
| `graphics = { size = { x y } }` | the primary display's | **a width under 1024 is made 1024 and a height under 768 is made 768** [exe]. The default is the original's constructor's, the primary display's size (its `GetSystemMetrics` 0 and 1) held to the same least [exe] - for a player with no file, so the first run of a mod too, and for a file with no `size`. The client measures it once as the run begins (`CGameOptionsWindow.TakeDesktop`) and hands it to every reader as `CUserSettings.ForDesktop`; with no screen - a headless run, the savegame tool - it is 1024 x 768. *Inferred*: the original, a program not aware of the display's scaling, is given the size Windows scales it to - 2560 x 1440 for a screen of 3840 x 2160 at 150 % - where this takes the screen's own pixels. **Applied as the run begins**: a window is made that size, and a full screen draws the map at it, stretched to the screen's own mode (`gameoptions.md`, section 3, *The resolution*; `docs/compatibility.md`, entry 54). The game options' resolution row sets it for the next start, as the original's |
| `graphics = { fullScreen }` | yes | read and written; **applied as the run begins where the player has chosen no window mode** on the Video tab: yes the screen for the game alone, no a window of the settings' size. A mode chosen there, kept in `openhoi_settings.txt`, comes first (`gameoptions.md`, section 3) |
| `graphics = { refreshRate debugmonitor }` | 60, no | read and written; not applied - the screen keeps its own rate in a full screen |
| `graphics = { vsync }` | yes | **applied** as the run begins: on, a frame waits for the screen's refresh - the original's presentation interval of one - and off it does not, the original's immediate [exe]. No window sets it, in the original either. Checked: 144 frames a second on a 144 Hz screen, about 225 with `vsync=no` |
| `graphics = { adapter }` | 0 | **applied** as the run begins, where the file names one: **the display the game is on**, the original making its device on that Direct3D 9 adapter - one for each display, the first the primary. Here the first is the primary screen and the others the engine's other screens in order, *inferred* to be Windows' order of its displays (`CAdapterScreen`); an adapter the screens do not reach is the first, with the original's line `Error in settings.txt. "adapter" has an invalid value. Setting it to 0.` [exe] - the original also writes the file back without it, which is not done here. The first, which the file never writes, leaves the window where the system opens it, its primary screen. Not under the editor. Not tried on two screens at the start. **No window of the original's sets it; the game options' Video tab of ours does**, where a mod declares its row, moving the game at Apply (`gameoptions.md`, section 3) - tried on three screens |
| `graphics = { shadows }` | no | read and written; **nothing to apply it to**: the original's shadows are drawn only close in - under height 100 and under `counter_distance`, the figures' range - from a shadow map made with `gfx/FX/shadowmap.fx`, and are the 3D unit figures' - nothing else in the original has shadows (the user's word) - which this engine does not draw (`docs/compatibility.md`, entry 12); the trees' shadows are in their own pictures. The original also turns them off on a card without pixel shader 2.0 [exe] |
| `graphics = { anisotropic_filtering }` | 0 | read and written; **nothing to apply it to**: above nought the original filters the counters' flags alone with it, anisotropic up to that many samples [exe], and a flag lying flat under a camera looking straight down is filtered the same whatever its anisotropy - the original's camera looks straight down with counters always, as here, and leans north only with the figures (`reversing/findings/FINDINGS-camera.md`; `docs/compatibility.md`, entry 12) |
| `graphics = { shadowSize }` | 2048 | **held to 256 under 1 and to 4096 above it** [exe]; the size of the original's shadow map, so with `shadows` nothing to apply it to |
| `graphics = { multi_sampling }` | 0 | **applied as a session starts**: 2, 4 or 8 samples, the engine's - a count between taken down. No row of the game options chooses it, the window's mode standing where it was (`docs/compatibility.md`, entry 33); the file's figure is kept |
| `graphics = { gamma }` | 50 | **applied**: the screen scaled by a fiftieth of it, held to 0.1 and 1.9 (`gameoptions.md`, section 3) |
| `sound_fx_volume`, `music_volume`, `master_volume` | 100 | read and written; **applied**: the sounds by `master_volume` and `sound_fx_volume` (`sound.md`), the music by `master_volume` and `music_volume` (`music.md`) |
| `scroll_speed`, `zoom_speed`, `mouse_speed` | 50 | read and written; **`scroll_speed` applied**: it sizes the step the arrow keys move the map six of and the pointer at an edge twelve of (`map.md`, section 8); `zoom_speed` sizes a wheel notch and its pull towards the pointer as the original's (`mapunits.md`, section 7); `mouse_speed` not used - the original hands `(int)(mouse_speed / 100 × 4 + 1)` to something of its application's each frame, not read further, and no window sets it |
| `camera_rotation_speed`, `ambient_volume` | 50 | read and written; read by nothing else in the original either |
| `pause_on_event` | yes | read and written |
| `mapRenderingOptions = { alwaysCounters }` | yes (the original's constructor: no) | **only `yes` is supported** (`docs/compatibility.md`, entry 12): the map always shows counters and the weather map mode its `_simple` icons (`weather.md`, section 6); a `no` is reported, kept and written. **No box of the game options sets it**: its box is greyed, saying why, or put away for the interface's scale where a mod declares that (`gameoptions.md`, section 3; `docs/compatibility.md`, entry 37), and Apply leaves it as it was read |
| `mapRenderingOptions = { render_hierarchy }` | yes | **applied**, as it is read and from Apply on: a selected unit's hierarchy drawn on the map (the `H` key turns it too) |
| `mapRenderingOptions = { simpleWater }` | no | **applied**: the sea by water.fx's simple techniques where yes (`mapdraw.md`), as it is read and from Apply on, the next frame (a restart at first) |
| `mapRenderingOptions = { renderTrees waves }` | yes, yes | applied as the map is made - the trees and the surf are made with it, or not, for the rest of the game (`mapdraw.md`) [exe]. **`renderTrees` changed by Apply takes effect at once**, as the original's sets or clears the layers' first bit, which the trees are drawn by each frame: off, they go; on, the trees the map was made with come back - none where it was made without them. Checked: trees gone on the screen at Apply. `waves` has no box in the original's window or here: a change in the file waits for the next game, as in the original |
| `mapRenderingOptions = { onmap }` | yes | read and written |
| `mapRenderingOptions = { show_unit_names }` | no | **applied**: a near counter carries its unit's name where yes, its leader's where no, as it is read and from Apply on (`mapunits.md`, section 2) |
| `mapRenderingOptions = { counter_distance }` | 100 | read and written; the height under which units are seen from near (`reversing/findings/FINDINGS-camera.md`) - the original's figures, or with `alwaysCounters` the near counter, and here always the near counter and the near battle marker, the far ones from it up to 500 (`mapunits.md`, section 7). At first the near counter went by a new install's 100 whatever the setting said |
| `mapRenderingOptions = { counter_scale }` | 1 | **applied**: it multiplies a far counter's growth with rank, as it is read and from Apply on (`mapunits.md`, section 2) |
| `lastplayer`, `lasthost`, `serveradress` | "", "", "diplomacy.valkyrienet.com" | read and written; the first two are the multiplayer menu's name and address (`frontend.md`, section 8) |
| `openhoi3_port` | 19390 | **a key of ours**, which the original passes over and drops when it writes the file: the port a game is hosted on and an address with none is joined at; written after `lasthost` and only where it is not 19390, so a file that never set it comes out the original's byte for byte (`docs/multiplayer.md`, section 13). Set by the game options' Game tab where a mod declares its row (`gameoptions.md`, section 3) |
| `debug_saves` | 0 | read and written |
| `autosave` | `YEARLY` | read and written, and the autosave's frequency (`savegame.md`, section 11). A name that is none of the six is reported and read as `YEARLY` |
| `simple` | yes | read and written; which panel of the front end comes up first in the original (`reversing/findings/FINDINGS-frontend.md`, section A.1), which nothing here asks |
| `categories` | six ones (the original's constructor: six noughts) | **applied**: the message log's six category filters as a game is entered - 1 a category shown, 0 one hidden with its box ticked - **and the boxes carried back** as they change, written with the rest as the game is left; six noughts are read as six ones (`messages.md`, section 5.1; `docs/compatibility.md`, entries 55 and 56) |
| `use_legacy_camera` | no | **applied**: the zoom goes by it (`CMapView.CameraSettings`) |
| `outliner` | 10 4 5 6 | **applied**: the outliner's sections (`outliner.md`, section 3); **its switches and whether it is open carried back** as they change, and written with the rest as the game is left |

## 2. How it is written

The original's writer, its order and its format [exe], in Windows-1252:

1. `gui`, `language` and then `has_set_language=yes` only where set - and no `language` line for a language that is
   none of its thirteen;
2. `graphics`: `size` with `x` and `y`, then `refreshRate`, `fullScreen`, `shadows`, `shadowSize`, `multi_sampling`,
   `anisotropic_filtering`, `gamma`, and three only off their defaults - `adapter` where not 0, `vsync=no` where off,
   `debugmonitor=yes` where on and the adapter 0;
3. `sound_fx_volume`, `music_volume`, `scroll_speed`, `camera_rotation_speed`, `zoom_speed`, `mouse_speed`,
   `master_volume`, `ambient_volume`, then `pause_on_event=no` only where off;
4. `mapRenderingOptions`: `renderTrees`, `onmap`, `simpleWater`, `alwaysCounters`, `counter_distance`, `waves`,
   `counter_scale`, `render_hierarchy`, `show_unit_names`;
5. `lastplayer`, `lasthost`, `serveradress` quoted, `debug_saves`, `autosave` quoted, `simple`, `use_legacy_camera`,
   `categories` only where it has any, `outliner`.

A block is `key=`, `{`, its lines, `}`; only `size`'s `x` and `y` are indented, by a tab; a figure has six places
(`55.000000`), a whole number none, a flag is `yes` or `no`; `categories` and `outliner` put their numbers on one line,
each followed by a space, and the brace after them. Every line ends CR LF, and a blank line follows `size`'s block -
both seen in every file the original writes, not read.

**Checked**: `OpenHOI3.SaveCheck settings [file]` reads a file and writes it again in memory: on 2026-11-04 the
reference base game file and BlackICE's came out **byte for byte**, 825 and 823 bytes. Nothing is written to the
disk by the check.

## 3. The first start of a new version of a mod

*Ours*, an enhanced game's, at the user's request. Each version of a mod with a `user_dir` of its own has a player's
folder of its own, so a new version would start on the defaults. Its `.mod` file may name the earlier versions whose
settings it takes over, by their `user_dir`s `[mod]`: `openhoi_settings_from`, a line each (`mods.md`, section 1).

As the program starts, before any setting is read (`CSettingsCarry`), and **only where the player's folder holds no
`settings.txt`**, three files are copied into it as they are: `settings.txt`, `openhoi_settings.txt` and
`messagetypes_custom.txt`, the player's message settings. All come from one version, **the one played last**: of the
folders named that hold a `settings.txt`, the one whose file was written last, since a game writes it each time it is
left; of two written at once, the one named first. A file the new folder already has is never written over. The log says
what was taken and from where; a file that cannot be copied is reported and the game starts without it.

- With several mods the earlier folder is the joined one, that mod's `user_dir` the earlier (`mods.md`, section 2).
- The saved battle plans are taken over too, by a condition of their own (`battleplans.md`, section 15). Saves,
  screenshots and the map cache stay where they are.
- It happens once: the version has a `settings.txt` from then on, and the two versions' settings go their own ways.
- **A version first started in the original has a `settings.txt` by then**, the original writing one as it is left, so
  nothing is taken over after that.
- A game that is not enhanced takes nothing over, as the original does not.

## Not established

- ~~What `simple` and `categories` mean.~~ Read: the table above.
- ~~Which file a mod reads; the original keeps one in a mod's user folder too, and no mod is played here yet.~~ A mod is
  played now, and its player folder's file is read and written (the head of this page; `mods.md`, section 2).

# The minimap and the map mode buttons

The minimap at the lower right of the in-game screen and the sixteen buttons above it that choose how the map is
coloured. Written as rules this project can implement. No addresses and no offsets. Each rule says how sure it is -
`confirmed`, `likely`, `inferred` in the fact base's vocabulary. Where this project chooses its own behaviour the
paragraph is marked **Ours**.

Source: `reversing/findings/FINDINGS-minimap.md`, read for this, whole; `reversing/findings/FINDINGS-mapmode.md` for which
button sets which mode.

Code: `CMinimapFrame` and `CMapModeButtons` in `lib/OpenHOI3.Interface/Map` work out the frame, a press and the buttons'
names and tooltips; `src/Screens/CMinimapView` builds the minimap and `CMinimapFrameLine` draws its frame;
`CMessageLogView` shows the buttons on the bar; `CSession` binds them; a `scrollingSprite` is drawn by `CGuiIcon`.

---

## 1. What is on screen

`interface/menubar.gui` declares, at the lower right: `confirmed`

| element | what it is |
| --- | --- |
| `minimap_bg` | the minimap's frame, a top-level icon |
| `minimap_pic` | **the minimap itself**, `GFX_minimap`, a fixed picture of the whole map - `gfx/interface/minimap.dds`, 320 by 128 |
| `minimap_overlay` | `day_night_scroll`, a `scrollingSprite`: the day and night over the minimap (section 5) |
| `minimap_bg_shadow` | a shadow under the frame, in the `menubar` window |
| `mapmode_1` .. `mapmode_16` | the map mode buttons, in the `menubar` window, two frames each |

The bar's window also has the zoom buttons, `map_zoom_in` and `map_zoom_out`, built: a press, or their
shortcuts Page Down and Page Up, takes a fifth of the height the camera wants off it or adds one, held between 40 and
1000 [exe] (`reversing/findings/FINDINGS-minimap.md`, section 5), about the middle of the screen, and the camera eases to
it as it does to a wheel notch, at once with `use_legacy_camera` (`mapunits.md`, section 7; at first it had
been there at once). *Ours:* there is no `click`. **The minimap is hidden while a country screen is
up** - production, technology, diplomacy, politics, intelligence - and shown again when it shuts. Nothing else hides it
and there is no way to shut it: the file's `minimap_closed` is commented out and nothing reads it. `confirmed`

## 2. The picture, its frame and a press

**The picture never changes**: no map mode, date or owner reaches it. `confirmed`. *Ours, for an enhanced mod*: a theme of its
interface may have another in its place - `picture = { name = "GFX_minimap" file = "gfx/openhoi/x/minimap.png" }`, by the
sprite `minimap_pic` names (`uilanguage.md`, section 8.2) - drawn in the declared one's room and changed with the theme;
the map look's `minimap` colours it as they do any (`mapdraw.md`, section 9).

**The camera's view is a white frame a pixel wide**, made again whenever the camera moves or changes height:
`confirmed`

    centre   the picture's corner + (x / the map's width) of its width across,
             and (1 - y / the map's height) of its height down, 4 up     y counted north
    t        the camera's height / 960                                  960 = 1000 - 40
    half     int(1410 t + 70) x 0.1 x 0.25 across, int(820 t + 80) x 0.1 x 0.25 down
    corners  each coordinate cut to a whole pixel

**Its size is a straight line in the camera's height**, not the view's projection, and does not depend on the screen's
shape: about 28 by 18 pixels at the starting height of 330. **Nothing clips it or wraps it** round the map's seam - near
an edge it runs off the picture. `confirmed`. *Ours:* it is wrapped round the picture east and west, as the map is -
what runs off one edge comes in at the other - and cut at the edges, north and south only cut: a side wholly off the
picture is not drawn, and no line is drawn along an edge where the frame was cut. The camera here goes on past 1000,
which made the frame several times the picture's size, and near the seam it showed half of what the screen does
(`docs/compatibility.md`, entry 53).

**A left press strictly inside the picture takes the camera there at once, its height left alone**: `confirmed`

    rx, ry   the press less the picture's corner, whole pixels; nothing where rx or ry is 0 or the size or beyond
    x = (rx - 1) x the map's width / the picture's width
    y = (the picture's height - (ry - 1)) x the map's height / the picture's height       counted north

Under a mod's map look (the player's Legacy map off) the camera glides there instead, as it does to a province chosen
from a list (`CMapView.JumpTo`, `GlideTo`; *ours*, at the user's word). While the game's hours run beside the
frame every other click waits for them (`tick.md`, section 2); this one asks nothing of the game and is taken at once
(`CMinimapView.PressWhileHeld`): at the top speed the camera set off up to a quarter of a second after the press.

The press goes no further: the map under the minimap never sees it and nothing is selected. **There is no drag** - a
move, a release, the right and middle buttons do nothing - **no tooltip of its own**, and no sound. `confirmed`, but the
tooltip `inferred`.

## 3. The mode a game starts in

**The terrain mode, with `mapmode_1` down**, a new game and a loaded one alike: nothing keeps a mode. `confirmed`.
A game here starts so, where it started in the political mode at first; `--mode=` still starts in another.
**The lobby's map, where a country is chosen, is political**: the original's front end sets the political style
(`reversing/findings/FINDINGS-frontend.md`, A.2), and an account of the original: "during country selection it is in
political map mode."

## 4. The buttons

Each button sets its mode, and the original's numbers are not its modes' (`FINDINGS-mapmode.md`): `confirmed`

| button | mode | here |
| --- | --- | --- |
| `mapmode_1` | terrain | built |
| `mapmode_2` | political | built |
| `mapmode_3` | weather | built (`weather.md`, section 6) |
| `mapmode_4` | intel | built (`mapmodes.md`, section 9) |
| `mapmode_5` | revolt risk | built (`revolt.md`, section 7) |
| `mapmode_6` | diplomatic | built (`mapmodes.md`, section 8) |
| `mapmode_7` | region | built (`mapmodes.md`, section 7) |
| `mapmode_8` | supply | built (`supplymap.md`) |
| `mapmode_9` | infrastructure | built (`mapmodes.md`, section 2) |
| `mapmode_10` | victory points | built (`mapmodes.md`, section 3) |
| `mapmode_11` | theatre | built (`mapmodes.md`, section 10) |
| `mapmode_12` | strength | built (`mapmodes.md`, section 4) |
| `mapmode_13` | resources | built (`mapmodes.md`, section 5) |
| `mapmode_14` | simplified terrain | built (`mapmodes.md`, section 6) |
| `mapmode_15` | air | built (`airmap.md`) |
| `mapmode_16` | naval | built (`mapmodes.md`, section 11) |

From left to right on screen they run 1, 14, 2 to 11, 15, 16, 12, 13 - the file's places. `confirmed`

- **A press sets the mode, presses its button and lets every other go**: the pressed one shows its second frame and the
  rest their first, by the button's own number. `confirmed`
- **No button is ever hidden or greyed** - but the supply mode's, `mapmode_8`, greyed every frame in the Arcade game
  mode, which has no supply network, and let go again every frame in a Normal game
  (`reversing/findings/FINDINGS-frontend.md`, D.2) [exe]; built, `CMapModeButtons.IsGreyed` (`supply.md`, section 19) -
  and **no key chooses a mode**. `confirmed`. **Ours:** `Tab` went round the
  built modes at first; it is gone, the original having no key.
- **Its tooltip is one line**, the localised `MAPMODE_` and its number - "Terrain Mapmode" - but the seventh's is
  `MAPMODE_7G`, "Region Mapmode"; no shortcut line, the buttons having none. `confirmed`
- The original plays its `click` where the mode changes. **Ours:** there is no sound.
- **The game enters three modes of its own by itself**, which no button gives: **14** as a unit or a building from the
  deploy menu is chosen to be placed, **15** as the air orders window opens, **17** as the theatre editor opens. Each
  puts the mode it was in at the front of a list and leaves by taking the front off and setting that mode as its button
  would - the button pressed again and the `click` played - but a 14 or a 15 taken off sets the **terrain** and a 17 the
  **theatre** mode. None presses a button, so the last pressed stays down. Entering any of them takes the air mode's
  icons and rings or the naval mode's icons down and hides the resource icons; leaving puts back what the mode's own
  setter puts up. Their styles are 11, 16 and 2; **14 and 15 give the province tooltip no part** and 17 the theatre
  mode's (`tooltips.md`, section 7), and the allied objectives are written in all three. A line chosen while another
  is being placed enters 14 again, so placing it takes 14 off and sets the terrain, the first mode left on the list.
  A button pressed during one sets its mode as ever, and its colours; leaving sets the mode the list had.
  `confirmed` (`reversing/findings/FINDINGS-minimap.md`, section 6; `FINDINGS-buildingqueue.md`, B; `FINDINGS-mapmode.md`).
  Built; before that the three were drawn over whatever mode was up. *Ours:* the original's layer masks of
  the three - the same as the simplified terrain's for the first two - are not drawn, as no mode's is here; choosing the same deploy line again enters 14 again in
  the original and not here; switching from a unit's line to a building's lets the unit's 14 go before entering the
  building's, where the original enters a second; the theatre editor opened for another headquarters while open keeps
  its one entry - what the original does then was not read.

Every button's mode is built; before that a button whose mode was not did nothing.

- **The minimap's background reaches up behind the buttons' lower part** - `minimap_bg` at 151 above the screen's foot,
  the buttons at 156. The buttons take a press anywhere on them, as in the original. *Ours:* the minimap is drawn over
  the bar here, so its background lets the mouse through; until a report from testing it took every press
  below a button's top five pixels.

**The panel behind the column of buttons** at the screen's right is `menubar_panel_bg`, drawn from the file; nothing in the original asks for it by name [exe].

## 5. The day and night overlay

`minimap_overlay` is a `scrollingSprite` - `daynight_overlay.tga`, 512 by 128, drawn 320 by 128 over the picture, `step`
24, through `progress.fx`'s `ScrollTech` - whose frame is **the hour of the day**, set every hour. `ScrollTech` samples
its picture at u + `CurrentState`, wrapping, and `CurrentState` = (frame - 1) / `step` x the share of its texture the
picture fills: so the night slides a twenty-fourth of the texture across the minimap each hour. `confirmed` for the
rule; that the share is the texture's whole width is `inferred`. Here a texture is the picture alone, so the share is one.

## 6. The map's tooltip stands on the minimap

**A province's tooltip stands over the minimap's upper left corner, 50 left of it and 20 above it, wherever on the map
the mouse is** - the box standing on that point, pulled in only at the screen's right edge. `confirmed`, and the reason
a screenshot of the original has it over the minimap. This project's does so; it stood
over the mouse at first (`tooltips.md`, section 7). With no minimap - the front end - it stands over the mouse.

## Not established

- What the original's tooltip does over the minimap itself, and which element is under the mouse there.
- What the layer mask each mode sets hides of the counters and pictures.

*Ours*: a mod's map look may give the picture two colours of its own to be drawn between (`minimap`, `mapdraw.md`, section 9), under one
theme or all; without it the picture is drawn as it is.

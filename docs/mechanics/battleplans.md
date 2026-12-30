# Battle plans

*Spec for `battleplans_window` and drawing on the map: `reversing/findings/FINDINGS-battleplans.md`, `reversing/findings/FINDINGS-battleplandraw.md`. Read out of the original, tried with `--click`, and they have not been reviewed in play. Files: `tfh/interface/battleplansinterface.gui`, `.gfx`, `battlearrow.gfx`, `battleplans/bp_settings.txt`. Figures are exe-hardcoded unless a file is named.*

`CBattlePlan`, `CPlanStroke`, `CPlanIcon`, `CPlanText` (`Sim/Plans`), `CBattlePlanFile`, `CBattlePlanSettings`, `CPlanObjectTypes`, `CBattlePlanCarry` (`Content/BattlePlans`), `CBattlePlanBook`, `CPlanEditor`, `CArrowMesh`, `CBattlePlanText` (`Interface/BattlePlans`), `CBattlePlanWindow`, `CBattlePlanRow` (`src/Screens`), `CMapSurfaceBattlePlans.cs`, `CBattlePlanPicture`, `CBattlePlanSigns` (`src/Map`).

A plan is the player's drawing. **Nothing simulated reads it, so it changes without commands**, and the AI knows nothing of it.

## 1. The bar's buttons

`menubar_plans_toggle` (shortcut `b`) turns whether plans are drawn with the window shut: its frame 1 on, 2 off; greyed while the window is up. `menubar_plans_open` opens or shuts the window. Neither pauses. Plans are drawn where the toggle is on or the window up, each plan by its own `visibility`: several at once.

## 2. The window

Moveable, not modal, pausing nothing. A map click still selects, unless a tool takes it. Shown, it goes to Current with save mode off; hidden, what is selected on the plan is let go.

## 3. The tabs

Current (the player's plans in their order, then each other country's shared one whose allies hold the player), Historical (`battleplans/historical/<TAG>`, every file of it over the layers by the original's lister, names sorted by byte with case - `mods.md`, section 2; a file whose header fails is left out, which is how the `#empty` files go) and Saved (`battle plans/<TAG>` beside the save games; a bad header stays a row). Which row of buttons shows is the tab's, or the name box in save or rename mode. A tab's frame is 1 chosen and 2 not. `tab_saved` has no title text: its art has the words.

## 4. The rows

`flag`, `title`, `file_path` (a file row: between the last slash and the first point), `visibility` (a live plan; frames 1 and 2), `share_with_allies` (a live plan of the player's). `background_button` chooses. With nothing chosen the first of the player's is. `countries` and `share_plan` are never looked up by the original.

## 5. The actions

No button is greyed; one with nothing eligible does nothing. **New** makes a plan titled `BP_NEW_PLAN`, chooses it and opens Rename on it. **Remove** asks `BP_DELETE_CURRENT_PLAN_PROMPT`. **Save** goes to Saved with the title in the box. **Rename**. **Import** (`load_plan`) reads a file row whole into the country the file names, drawn, the row and tab staying. **Delete** asks `BP_DELETE_SAVED_PLAN_PROMPT` and removes the file.

The name when saving: trimmed; empty does nothing; a byte of 0x80 or above or a slash raises `BP_ILLEGAL_FILE_NAME`; `.pln` is added unless the name ends in exactly that with a point past the first character; an existing file asks `BP_SAVE_PLAN_PROMPT`.

*Ours*, where a mod declares the window (`uilanguage.md`): a key with nothing eligible is off, so that it can say why; the question names the plan; a file row tells its file's name only where that is
another than the plan's (`CBattlePlanText.OtherName`); and the facts `plans`, `naming` and `tool` say which list is shown, what is being named and which tool is in hand.

## 6. The plan

A title, a country, whether visible and shared, and four lists. Coordinates are map pixels, each object's points about its own origin. Nothing limits how many there are.

## 7. The format

Read by position, each key compared with the next expected and one missing not consumed; numbers whole thousandths, written `floor((value + 0.0005) * 1000)`; a block with nothing in it is not written. `title`, `country`, `visibility` in a saved game alone, `arrows_count` and N `control_points` and `text`, `matrix_transforms`, `ignore_smoothing`, `type`, `color`; `icons_count` and `positions`, `matrix_transforms`, `type`, `color`, `rotation`; `texts_count` and `positions`, `matrix_transforms`, K `text`, `scale`, `rotation`; `is_battle_plan_shared`; `borders_count` as the arrows.

A saved game holds a `battle_plan` block for each plan. `OpenHOI3.SaveCheck battleplans <install>` writes every shipped plan back and sets the two side by side.

## 8. `bp_settings.txt`

The file is taken whole. `tool_color`, `tool_arrow`, `tool_borders`, `tool_icons`, each an `icon` and `option` blocks; a colour's are `name`, `red`, `green`, `blue`, the others' `name`, `type`. A colour past the palette's end is magenta.

## 9. The tools

`select`, `arrows`, `borders`, `icons`, `colors`, `text`, `erase`, shown only on Current with a plan of the player's chosen and no name being typed. The chosen one wears `marker`, and is marked `Chosen`, which a mod's style may draw instead, as is the chosen option. Each tool's option is remembered, a right-aligned grid of seven to a column - or, where a mod's declared window has the place `openhoi_option_keys`, laid out by it. `erase` deletes what is selected and leaves the tool. `colors` recolours what is selected, **a text sign excepted**.

Every tool takes the left press; plain select leaves it to the map as well. Right clicks are never taken. Shift and the wheel turn by 0.15 radians, Ctrl and the wheel size in steps of 0.75 between 0.25 and 20, with select, icons and text.

**Select**: a release within 5 of its press clears the selection and tests: icons, signs, then arrows by their points (squared under 31.25, the nearest), then borders. **Arrows and borders**: a press, the mouse, a release; Shift at the press branches off the nearest arrow. **Icons**: press, hold, release; before the press the icon that would be placed is shown under the mouse, in its colour and turn, and not while the mouse is over the interface (*ours*, `docs/compatibility.md`, entry 61). **Text**: a preview follows the mouse and a press drops it; the box `apply`s to a selected arrow's label or sign, an empty one deleting a sign.

**The pen** (*ours*; the user: "a pen tool ... so that you can even draw stuff"): a mod's window
`openhoi_plan_pen` with a button `pen`, put among the tools at its place - BlackICE's under `erase` - and its tooltip the
mod's `OPENHOI_BP_TOOLTIP_TOOL_PEN`. With it a press, the mouse and a release draw a line as the hand went: a point
whenever the mouse is more than three quarters of a map pixel from the last (a pixel and a half at first; the user: "I want that distance at least halved") (the arrows' five), and no smoothing at the release.
Every place the mouse passes is taken as its events come, not once a frame, and the line runs on to where the button is
let go - a flick between two frames is a line - and a press let go where it was made leaves a dot, a line of 0.6 map
pixels (the user: "Pen tool should allow for shorter strokes").
It takes the borders' styles and colour, starting on a style of type `bb_pen` where the settings have one, and is kept
among the plan's borders - so a plan with pen lines is an ordinary plan, read, saved and drawn by the original as borders
of many points. Without the mod's window there is no pen.

## 10. The stroke

The first point twice; a new point once the last but one is over 5 away; the last always under the mouse. On release, more than two points: each but the ends a quarter itself and three quarters its neighbours' middle, from the old values. A Catmull-Rom spline, four samples a segment. Two vertices a sample, `start` to `stop` half-widths along it, `u` the arc length over `textureloop` where the type has one and the progress otherwise; four more for the head. A branch's prefix goes on with its parent's progress.

## 11. Arrows, borders and icons on the map

Through the install's `battlearrow.fx` (`BattleArrow`, two passes) and `mapinfo.fx` (`MapInfo`), at height 0.5 with no terrain, the depth tested and not written. A selected object pulses. Each is drawn where it is and a map's width east.

**The plans lie over the units**: the original draws the map, the hierarchy's lines, the counters, the drag box, then every plan's arrows, icons and words, and then the interface (`reversing/findings/FINDINGS-battleplandraw.md`, section 8). Here the counters are 2D and lie over all the 3D, so the plans' meshes are in a 3D view of their own, transparent where there is no plan, the size of the window and drawn only while there is a plan to see. `CBattlePlanPicture` lays its picture over the counters and the drag box, and the words (section 12) go over that. The picture is blended in gamma space, as the original blends, where a plan drawn with the map's own 3D was blended in linear light and came out a little stronger.

The arrows go a colour at a time, the stencil cleared between colours (`reversing/findings/FINDINGS-battleplandraw.md`), and the effect's stencil - equal to nought, incremented where it passes - lets a pixel be painted once in a colour: two arrows of one colour crossing paint the crossing once, the first pass's fill before the second's outline, and an arrow of another colour blends over them. The icons are drawn after every arrow. Godot clears its stencil once a frame, so each colour's passes write a value of their own (`shaders.md`, section 3.7), and each colour's fills and outlines have their own render priority, in the palette's order. Checked with `--click` on 2026-11-13: two red arrows crossing are one red where they cross (168,112,93, where the same run without the stencil gave a darker 193,85,72), and a blue arrow through them blends with both.

**Within a colour every fill is drawn before any outline** - the effect's passes are the outer loop and the arrows the inner, each arrow's body then its head within a pass - and **the arrows go in the order of a stable sort by their type's `start`, the greater first**, equals as the list holds them. `confirmed` (`reversing/findings/FINDINGS-battleplandraw.md`, section 8). So where two arrows of one colour cross, the first in that order takes the crossing in each pass - its fill's transparency and fading - and no outline crosses a fill. This said at first that the original draws each arrow's fill and then its outline: it does not. Here each colour's fills and outlines have their own render priority, and the arrows within one a sorting offset by their place in that order (`CPlanArrowOrder`), they all lying at one depth. *Ours:* the list's order among equals is the order the plans give their strokes here, the original's by the plan layers' walk - `inferred` to be the same. A colour past the fiftieth shares the fiftieth's stencil.

**What each frame costs** (*ours*; the user: "the pen tool causes lag"): an object's colour, pulse, place in its
colour's order and view matrix are handed to its materials only when they change - the pulse only while it is selected,
the matrix only as the camera moves - and a copy whose box lies wholly beyond one edge of the screen is hidden, the copy a
map's width east almost always. Before, every plan object set a dozen parameters each frame and drew both copies: on a
save with 149 pen lines a frame took 7.2 ms against 4.0 for a fresh game; after, 4.2 (`--perf`, the camera still and
scrolling alike).

## 12. Text on the map

*Ours*, by the settled decision that bitmap fonts are not drawn: signs and arrow labels are the typeface `allies_country` stands for, on the map's 2D layer, not through `mapinfo.fx`. **The colour is the ink of the font's glyph page times the palette's first colour**, as the effect multiplies the two [mod: `gfx/fonts`, `mapinfo.fx`, `bp_settings.txt`] - a sign has no colour of its own. The base game's page is black, so its words are black whatever the palette says; BlackICE's is a dark blue, which the red leaves all but black (`reversing/findings/FINDINGS-battleplandraw.md`, section 5). **A sign of its own colour** (*ours, an enhanced game's*, with the choice `coloured_plan_texts` [mod: `common/openhoi_enhanced.txt`, named under `with`]): a new sign takes the colour chosen in the window, as an icon does - the palette's first until another is picked - and the colours tool recolours a selected one. It is drawn in the palette's colour as it is, the page's ink left out. An arrow's label keeps the page's ink, lying on an arrow of its colour, and a sign without a colour, drawn before or read from the original's file, stays as the original's. The colours are one line at the end of the plan, `openhoi_text_colors="0 -1 3"`, a palette place for each sign and -1 for none, in a `.pln`, a save and what is sent to other machines, written only where a sign has one; with the choice off they are kept and not shown. The save of a game that is not enhanced leaves the line out, its keys being the original's alone.

A sign's size is the font's pixels times 0.05 times its size, centred on its point. A label is bent along its arrow's curve from the arrow's sixth point (after a branch's prefix), the path reversed where it runs west.

## 13. What is left out, and what looks wrong and is built so

**A text being placed stays on the map when the window is closed**, where the mouse was, until the window is opened again: the original hides the window without letting the preview go, and what follows the mouse and tidies up runs only while the window is up (`reversing/findings/FINDINGS-battleplandraw.md`, section 4). It is on no plan and in no save. The icon preview, ours, goes with the window. **An enhanced game's fix `placed_text_let_go`** lets the text go when the window is closed or another tab is shown; opened again with the text tool up, it is at the mouse.

*Ours:* icons are hit-tested before signs, where the original keeps them in one list.

## 14. Sharing between machines

`confirmed` (`reversing/findings/FINDINGS-battleplans.md`, section 9). Built (`CBattlePlanWire`).

- **Only between machines.** In a game of one player nothing is sent; the shared flag is still kept and saved.
- **Sending.** Every 2.0 seconds, each plan in the player's own country's list that has changed is sent with its place in that list, and marked unchanged. That is every plan changed, **shared or not**: the flag goes with the drawing, so unsharing sends the plan too and it drops out of the allies' lists.
- **Receiving.** On every other machine the plan goes into the author's country's list at that place:
  - at the place of a plan already there, that plan's drawing, title and shared flag are replaced, and whether it is shown is left as the receiver had it;
  - at or past the end of the list, it is added at the end, shown.

  The Current tab is filled again if it is open. Nothing else happens: no message, alert or sound.
- **Who sees it.** A received plan appears in Current, and on the map, only if it is shared and the author's allies include the receiver (section 3).
- **Deleting.** Removing a current plan removes the plan at that place in that country's list on every machine.
- **Nothing reaches the AI.**

*Ours:*
- The original sends these as game commands. Here they are lines beside the game (`CWire.BattlePlan`, `B`), as the chat is: the host passes each one on to every other machine playing. A plan is none of the simulation's state, so a replay plays back no other machine's plans.
- Each line is applied when it arrives, where the original's command runs at its place in the game's order. Each machine's lines still arrive in the order it sent them.
- The original pads a list with empty places when a plan arrives past its end (a gap its own rebuild would crash on). Here the plan is added at the end.

## 15. A new version of a mod

*Ours*, an enhanced game's, at the user's request. The Saved tab's plans are in the player's folder, and each version of a mod with a `user_dir` of its own has a folder of its own, so a new version's tab would be empty. As the program starts (`CBattlePlanCarry`), the saved plans of an earlier version are copied into it, every country's, as they are. The versions are those the `.mod` file's `openhoi_settings_from` lines name `[mod]`, the settings' own key (`mods.md`, section 1).

- **From the version played last of those that have a `battle plans` folder**, by its `settings.txt` as for the settings (`settings.md`, section 3): a version played since in which nothing was saved does not hide the plans of the one before it. Plans of two versions are never mixed.
- **Only where the new version has no `battle plans` folder**, and not by its `settings.txt`: a version already started, but with no plan saved in it, still takes them. Once it has the folder nothing is copied again, so a plan deleted there does not come back.
- The copy is made under another name and renamed when whole, so one broken off is made again at the next start. A plan that cannot be copied is reported and the others are taken.
- The earlier version keeps its own. The log says how many were taken and from where.
- The plans of a running game are in its save (section 7) and come with it (`openhoi_save_compat`).
- The points are map pixels: a version that changes the map's size would show the plans out of place. Nothing tests for it.

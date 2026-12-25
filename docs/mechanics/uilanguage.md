# The interface language: a mod's windows declared as data, themed, and drawn by the engine

**Ours, all of it, and a design whose stage 0 is built and drawn, seen headless and not yet by eye** (what is built is said under *Not built*). An enhanced game's only (`docs/enhanced.md`, *The shape*).
It is the proposed successor of the windows drawn with a mod's Godot scene (`frontendlook.md`, section 10), asked for
after BlackICE's team read that work and objected to two things: **the duplicated code** - every scene carries its own
copy of the drawing kit, and a fix lands in dozens of generated files - and **the dependence on Godot** - `.tscn`,
GDScript and Godot shaders in a mod. Security was not among their objections. The user's own wish stands beside theirs:
the scenes let a mod do "crazy stuff", and that power is to be kept, reached through data.

This file is the review of what is built, the review of the direction agreed so far, and the specification to build
from. Where it departs from the direction it says so and why (section 2). The user's decisions on it, and what is
still open, are in section 24. **The whole interface is to be reworked on this framework, and scenes will not be
supported after it**: a window the language cannot say is a gap in the language, to be closed (section 21).

**Nothing of it touches the game.** It is drawn and heard, and is in no game state, save, hash or command; what a
mod's Lua orders through it is the player's order, posted as a command, as a native page's is (`nativepages.md`). A
game saved and loaded plays on the same with any theme, any density, or none.

Marks, as the other specs use them: `[mod]` a rule a mod sets, with the file; `[gui]` what is taken from the
original's own `.gui` declaration; `[settings]` the player's; `[lua]` a mod's script; `[engine]` what is compiled into
this engine and a mod cannot change. *Measured* figures name what they were counted on.

Where the parts are to live (section 5 has the reasons):

| | |
| --- | --- |
| the files | `interface/openhoi/ui/**/*.ui` [mod]; shaders `interface/openhoi/ui/shaders/**/*.shade` [mod]; controllers `script/openhoi/ui/**/*.lua` [mod] |
| reading, the registry of kinds, validation; the shading language read, checked and written out | `lib/OpenHOI3.Content/Ui`, `lib/OpenHOI3.Content/Ui/Shading` |
| tokens to styles to computed values, layout, states, animation curves, hit geometry, the display list, the check's rules | `lib/OpenHOI3.Interface/Ui` |
| the controllers' Lua | `lib/OpenHOI3.Lua` (`Global/CLuaUi`, `CLuaUiControllers`) |
| what is Godot: the surface that draws a display list, the builder of the engine's elements, effects, materials, sounds | `src/Ui` |
| the headless check | `tools/OpenHOI3.UiCheck` |
| the reference of every kind and key, written from the registry | `docs/uireference.md` |

## 1. What is built now, reviewed

The scene system is `frontendlook.md`, section 10; its history and lessons are the working notes of the rework
(`blackice-art/research/scenes/SCENES.md`, outside this repository). *Measured* on BlackICE's branch `openhoi-frontend`
and this repository's `frontend-scene`, as they stood when this was written.

### 1.1 What it got right, and this design keeps

- **The names stay the contract.** A scene's node named as the original's element is bound by the screen as the
  original's is; nothing a window *does* moved into the mod. About 1,280 `Find...` calls in the 196 screens' sources
  of `src/Screens`, and 129 `CreateEntry` calls, went on working unchanged.
- **Window by window, and a fallback.** A window not listed keeps its `.gui` declaration; a scene that will not load is
  reported and the window is built as declared. The base game never changed.
- **A scene never reads the game.** It shows what the engine wrote into its elements and what a page's `Collect`
  gathered; so it runs on while the hours run (`tick.md`, section 2).
- **The look was found**: iron plates, cut corners, lit red lines, keys, rails, cards, veils, the tilt, the page
  drops, the gliding lists. The style is not in question here; where it is written is.

### 1.2 Duplication

| | |
| --- | --- |
| scenes | 224 `.tscn` files, 11.7 MB, 272,321 lines |
| scripts | 232 built-in GDScripts, **231 of them distinct** - no two scenes share one, so each is compiled by itself |
| functions | 648 distinct function names defined 15,290 times: a function is written out 23.6 times on average. `_font` is in 221 scenes, `_cut` in 218, `_key` in 201, `_section`, `_put`, `_rect_of`, `_strip` and `_rail` in 187 each |
| lines | 15,490 distinct lines of substance among the 272,321; 6,722 of those stand in ten files or more |
| generators | 30 Python files, 23,345 lines (`tools/openhoi/ui/` of the mod), which exist only to paste the kit into each scene |
| kits | four, drifted apart: `scene_kit.py`, `scene_faces.py`, and private copies inside `make_prod_scenes.py` and `make_hud_scenes.py` |

The team's first objection is exact. The generators hide the copies from whoever edits a generator and show them to
whoever reads the mod or reviews a change to it: one corrected helper is a diff of some two hundred files. The cause is
structural, not carelessness: a scene loaded from a mod's folder could not be relied on to resolve a shared script by
path, so each carries its own (the notes' section 10, step 5, left it "untested").

### 1.3 Dependence on Godot

A mod's scene is Godot's: its file format, its node types, its script language, its shader language, its drawing calls,
its input model. *Measured* over the 224 scenes: 24,827 lines calling a `draw_...` function, 2,922 setting a
`mouse_filter`, 517 making a tween, 342 making a `ShaderMaterial`, 8 `.gdshader` files and 17 shaders written into
scenes, and uses of `SubViewport`, `BackBufferCopy` and `CanvasGroup`. The lessons the rework paid for are largely
Godot's own behaviour met from a mod: a control snapped to whole units of its parent, a control under a 2D node culled
by an empty rectangle, a canvas group that hides the screen from what reads it inside, the screen copied once a frame,
`get_global_mouse_position()` wrong in the HUD's layer, a constant folded at parse time, a driver's compiler crashing
on a uniform array. None of that is knowledge of the game or of the mod, and all of it is void the day the renderer
changes - the team's second objection.

On the engine's side the bridge is `src/Gui/CGuiWindowScene.cs` (990 lines) with 22 source files touching its API and
13 `IsScene` branches in 11 of them: the screens had to learn that a window may be a scene.

### 1.4 What it costs as it runs

Each from the specs' own records (`frontendlook.md`, section 10; `tick.md`, section 2):

- **Every scene polls.** A scene's `_process` asks `StateOf` of every element it hosts, every frame, to notice a
  change, and redraws from scratch what it drew. Asked by name it allocated 16 MB a second in the front end before
  the answers were cached; redrawing some hundred small scenes unconditionally took the frame from 4 to 9 ms before
  each learnt to keep a signature of what it draws. The model is pull and immediate; the fixes are per scene.
- **Every file compiles its own script**, some 20 ms a file - by that figure about four and a half seconds for the 224,
  paid behind the loading screen (`CGuiContext.LoadScenes`; derived, not timed as a whole).
- **Two nodes for every element**: a host and the element in it, with the hold of the interface walking them. With the
  country screens made ahead that was some 50,000 nodes and 70 ms a hold until hidden windows were left unprocessed.
- **What is drawn and what is pressed are separate things**, laid by separate code: a bare element moved under a face
  drawn elsewhere. A whole class of faults came of it - a shadow strip taking a click, a bare picture under a key, a
  window's file-sized box starting a drag, a card drawn away from its window's own control (the notes' section 23,
  ten rounds).
- **Scenes talk through globals**: 58 distinct `bi_...` facts kept on the engine or the tree's root, set and read on
  1,624 lines, for a page to tell its rows which country is chosen or where its columns stand.

### 1.5 What it cannot do

**Layout is code.** A page's places are worked out in a `_lay_out()` of its own from constants (`AW`, `BW`, `CW`,
`ROW_H`...) and arithmetic. A second density is every `_lay_...` function written again; a theme is every constant
changed in every kit. The one attempt to change a dense screen's rows, columns and scrolling together was reverted
whole (the notes' section 39). Nothing can be checked without running the client and looking.

## 2. The direction, reviewed

The direction agreed with the user, in seven points: (1) windows described in an extended Clausewitz syntax in
`interface/openhoi/`, no Godot formats in a mod; (2) native widgets written once in C#, Godot only the renderer;
(3) behaviour where needed in Lua; (4) the "crazy stuff" as engine effects tuned from data, and mod shaders in the
`.fx` dialect; (5) theming in three layers, tokens to styles to windows; (6) layout themeable, density an axis of its
own; (7) the base game unchanged, a window-by-window migration and the scene system removed at its end.

**It is sound, and it answers both objections.** What follows is where this spec holds to it, and the nine places it
changes it. The user has since taken each of them (section 24, *Decided*).

1. **The language is the `.gui` model grown, not a second model beside it.** The direction speaks of "widgets" a mod
   describes and "data binding" in the manner of the later Paradox games. Those games bind text to a data model the
   interface reads; this engine has none and must not gain one: here a screen *writes* into elements it found by name,
   about 1,280 times over, and reads the game only where the interface may. So a declared window is still made of the
   engine's own elements - button, icon, text box, list, window - **the same classes the screens bind today**, each
   now given a place by a container and a face by a style. No screen changes to be drawn this way. (Section 11.)
2. **BlackICE's look is the mod's, built from the engine's primitives - not widgets named `plate` and `key` in C#.**
   The direction lists "plate, key, rail, card" as engine widgets. An iron key with a red line at its foot is
   BlackICE's taste; compiled into the engine it would break the rule that nothing of the engine is BlackICE's and that
   a control of the engine's own is declared by a mod's files (`CLAUDE.md`), and the next mod would get BlackICE's key or
   none. The engine supplies what a face is *made of* - a shape with cut corners, fills, lines, shadows, glows, text,
   pictures, materials, per-state values and transitions - and a mod declares `key` once, as a style. That is one
   definition, in the mod, in data: the first objection answered where it was raised. Widgets in C# remain for what has
   behaviour of its own: the list, the scroll, the view that pans, the deck of cards, the chart.
   (Sections 9 and 10.)
3. **No general binding to the game.** A label may show what the engine wrote into a named element, what a page's Lua
   gathered, or a fact a screen published - nothing else. An expression that reads the game from a window's file
   ("the country's name") would read it from the frame while the hours run, and would be a second, untested copy of what
   `OpenHOI3.Interface` already says of each figure. (Section 13.)
4. **A live switch restyles in place; it does not rebuild.** The direction would rebuild open windows and carry their
   state over by name. A screen keeps the elements it found; a window made again would leave every screen holding dead
   ones, and each would need code to bind again. Instead the bound elements are made once, for every variant, and a
   switch of theme or density resolves the tokens again, lays out again and moves the elements to their new places.
   Scroll, selection and the chosen nation are never lost because nothing that held them was freed. (Section 18.)
5. **Lua is called on events, never every frame.** A native page's `Fill` runs every frame; a scene's script too.
   Declared motion needs no script, and a controller that runs only when something happened costs nothing while the
   screen stands still. A canvas a script paints is painted on change, not every frame. (Section 17.)
6. **The escape hatch is kept, in a neutral form.** Containers and styles will not express the alignment triangle's
   badges on end or whatever is thought of next. A `canvas` is a part whose picture a Lua function paints through a
   small drawing API of the engine's own - shapes, lines, text, pictures - kept as a display list and painted again only
   when what it depends on changed. That is the scenes' freedom without Godot in the mod. (Section 17.3.)
7. **The lessons become checks.** Most of what the rework learnt by rounds with the user can be said as a rule over a
   declaration: a blur inside a tilt group, a hit area under another, a text that does not fit, a hosted name left out.
   They are validated at load and by a tool, before anyone looks. (Section 20.)
8. **Proved on three windows, smallest first** - a confirmation dialog, then the leader window, then Diplomacy at both
   densities - not on Diplomacy alone. Diplomacy is among the hardest screens (fourteen scenes, nested windows, the
   engine's own markers, badges turned on end); as the first window it would test the language and the pipeline at once
   and say which failed only late. (Section 22.)
9. **A capability has a name.** Every kind and key is registered with the version that added it; a file says what it
   `requires`; an older engine reports the lack and leaves the window to its `.gui`. That is the "specific setup to add
   capabilities" as a mechanism rather than a habit. (Sections 6 and 21.)

**Where the direction is weakest.** It should be said plainly:

- **The port is the cost, not the language.** Some 23,000 lines of imperative layout and drawing, tuned by eye over
  dozens of rounds, are to be said again declaratively. Nothing translates them; each window is laid out again and
  judged again by the user. The language can be built in weeks of work and the port will dominate it.
- **Effect files are a poor language to write new shaders in.** The first draft of this spec had a mod's materials
  written in the original's `.fx` dialect, because a translator for it exists; the user's answer was "we could have our
  own". Decided so: **the interface has a small shading language of its own** (section 15.4), engine-neutral, checked
  at load, and the engine's own materials are written in it from the first stage. `.fx` translation stays what it is:
  the way the original's and a mod's effect files take effect (`shaders.md`), not a way to write new interface looks.
- **The front end is the far end.** The main menu's bar in perspective with plates that lift, and the lobby's leaning
  slabs, are scenes made by hand around a view of their own. They are expressible here only once the group effects of
  section 15 exist, and they are ported last. **There is no fallback to scenes for them** (the user: "It shouldn't
  resist porting. If it does we have to rethink things. Scenes won't be supported."): if either cannot be said, the
  framework is what changes.
- **A language grows.** The guard is section 21: nothing enters without a registered schema, a reference row and a
  test, and a mod-specific wish is met with a primitive, never with a special case.

## 3. Alternatives weighed

| alternative | for | why not |
| --- | --- | --- |
| **Keep the scenes, share the kit**: one script file loaded by path, scenes reduced to lists of nodes | cheapest; ends most of the duplication; compiles once | still `.tscn` and GDScript in the mod; layout still code, so no density; still polled. Answers the first objection and not the second |
| **The original's `.gui` grown a little**: built-in styles (`builtin.md`), button looks, window motions (`frontendlook.md`, 6 and 8) | already here, no Godot in a mod | positions are absolute, so no density; a look made of sprites and screen pictures - the "tricks" the user ruled out |
| **Dear ImGui from Lua**, as the mod's own windows are (`modwindows.md`) | already here, no Godot in a mod, one language | immediate: the page's Lua runs every frame; it does not bind the original's names; its look cannot reach this style |
| **RmlUi** (C++, MIT: HTML- and CSS-like documents, flexbox, data binding, transitions, its own debugger) | the nearest whole answer; hands its user geometry to draw | native, so nothing of it runs under `dotnet test` and the check would be a C++ program; a mod would write HTML and CSS, or we keep a translator from Clausewitz syntax; the names contract needs a bridge for every element kind - the scenes' host-and-element again; its own font engine beside Godot's text and the engine's escapes; its Lua wants a state of its own, against the protected call (`lua.md`); its C# bindings and Godot extensions are hobby projects marked unfinished. **Taken: its render interface as the model of the display list (19.1) and its debugger as the model of the inspector (20.4)** |
| **NoesisGUI, Coherent Gameface, Ultralight** (XAML; browser engines) | excellent styling | proprietary, and OpenHOI3 is GPL v3: they cannot be shipped linked into it; a second language in a mod; no Godot backend (the first), one opaque texture (the others) |
| **A browser in Godot** (CEF wrappers) | HTML and CSS whole | hundreds of megabytes of browser, a second runtime and language, one texture, the names contract |
| **Avalonia in the game** (the launcher's toolkit) | the richest styling in .NET | it draws through Skia into one texture, so Godot hosts and does not render: the engine's typefaces, text escapes and shaders would have a second implementation; the one bridge to Godot is a single author's, versions behind, on semi-private APIs; XAML in a mod |
| **Gum, Myra** (C# interface kits with a brought renderer) | a headless C# core is the right shape, and confirms this one | authored by an editor's XML or in code; no tokens, no live switch, no states and transitions to speak of; their element objects would wrap ours |
| **Godot's own controls, themes and tweens, built from C#** | no integration cost | layout and style would live in Godot: no check without a window, nothing tested as numbers, and the dependence whose lessons 1.3 lists; its themes have no variables, transitions or density |
| **Yoga or Taffy for layout alone** (flexbox) | a proven algorithm | Yoga's official C# binding was withdrawn; the pure C# ports are weeks old and one author's; flexbox has no word for the seven-point `free`, shared `columns`, layout boundaries or our rounding - we would write those round a port we did not write. **Taken: definitions, not code (10.1)** |
| **The later Paradox games' GUI syntax, compatibly** | modders know it | it is bound to those games' data model, which this engine does not have; its ideas are taken (templates, overridable blocks, named states), its files could never load |
| **Lua builds the tree** (`Ui.Row{ ... }`) | one language, any logic | layout is code again, so nothing can be checked without running it, and a variant is a branch in a script; this community writes Clausewitz files |
| **Generators kept, writing `.ui` instead of `.tscn`** | little change to the workflow | the generators *are* the duplication's cause; templates replace them |

**Is this reinventing the wheel?** Asked by the user; researched (`blackice-art/research/scenes/WHEEL-RESEARCH.md`,
outside this repository). **As a whole, no**: four constraints of this project rule out every candidate, each falling
to at least two - **the names contract** (every framework owns its widget tree; ours must be made of the engine's own
elements), **the licence** (GPL v3), **the library split** (layout, styles and the check under `dotnet test` with no
engine), and **one renderer, one text** (a framework with its own rasteriser hands Godot a finished texture). **In its
parts, yes**: in about ten places the first draft invented what has a settled answer, and those are now written to
the known definition - the order of layout passes, the sharing of room under a least and a most, colour mixing, the
eases, a shadow's blur, tokens that name tokens, the axes. What is borrowed is **semantics and vocabulary**, each a
few hundred lines of our own code; no dependency is taken. What is new here and found nowhere: a window taken over
element by element with the `.gui` file as birth certificate; one set of elements across variants and a switch that
restyles in place; layering by name with patches from every layer; nothing read from the game and changes pushed;
the check over every theme, density and shape; a figure's change declared, restartable and calmed; capabilities with
`requires`.

**Which would be faster, RmlUi or this?** No figures are published for RmlUi and this is not built, so nobody can
say from measurement. By construction: RmlUi's native layout would win at laying out a large tree from nothing, which
is not where this interface spends its time. It spends it at rest and on small writes, and there RmlUi inside this
engine pays what this does not: every text a screen writes crossing from C# into C++, its geometry coming back
through C# to reach Godot's canvas, its own font engine, and bindings checked on every update. This is told of a
change by the element, patches a kept display list and allocates nothing at rest (section 19). An inference, until
the budgets of 19.2 are measured.

## 4. Goals and what is not one

**Goals.**

1. **No Godot in a mod**: no format, type, property, script or shader of the renderer's is written in a mod's files,
   and none of its behaviour is a mod's to know. A mod's files would not change if the renderer did.
2. **Each thing said once**: a colour, a size, a face, a row, a motion - one definition, used by name.
3. **The names stay the contract** and the screens stay as they are (section 11).
4. **Theme and density are data**: a second theme or a compact layout is a file of overrides, switched live.
5. **Checked before it is seen**: unknown keys, missing names, text that does not fit and hit areas that overlap are
   reported at load and by a tool that needs no window.
6. **Faster than the scenes**: no script compiled per window, no polling, no redraw of what did not change, fewer nodes.
7. **The power kept**: atmosphere, tilt, blur, motion and custom drawing are reachable from data and Lua.
8. **A new capability has a procedure** (section 21).

**Not goals.**

- **The base game's look.** With nothing declared, every window is the original's `.gui` window, drawn as
  `interface.md` has it. This engine ships no theme of its own.
- **A faithful game.** The folder is read in an enhanced game alone.
- **Reading the game from a window's file**, or a second copy of what a screen says (`OpenHOI3.Interface`).
- **New behaviour for the original's windows.** What a button of the original's does is the screen's. A mod's own
  behaviour is a native page's (`nativepages.md`), as now.
- **The map, the unit counters, the Wiki and the mod's own Dear ImGui windows.** They are not windows of the files.
- **Security.** A controller is the mod's Lua with what the mod's Lua has today (`lua.md`); nothing is sandboxed
  further for this.
- **Compatibility with any other game's GUI files.**

## 5. How it sits in the repository

The library split of `CLAUDE.md` decides where each part goes, and the split is also the seam that makes the renderer
replaceable:

    .ui files ──> Content/Ui ──> Interface/Ui ───────────────> src/Ui
                  declarations    computed styles, rectangles,   Godot: draws the list,
                  + registry      states, a display list         builds the elements

- **`lib/OpenHOI3.Content/Ui`** reads the files into declarations (`CUiFile`, `CUiTheme`, `CUiDensity`, `CUiStyle`,
  `CUiTemplate`, `CUiWindow`, `CUiNode`, `CUiPatch`), layers them (section 6), and holds **the registry**
  (`CUiRegistry`): every node kind, key, value type, layer kind, condition, source, action, animation, effect and
  material there is, each with its schema, its capability name and the version that added it. The registry is a table
  of constants, not state. Validation is generic over it: a key no schema has is reported with the file and the line.
- **`lib/OpenHOI3.Interface/Ui`** turns declarations into what is shown, with no engine: tokens resolved through the
  theme chain and the density (`CUiTokens`), styles through their parents and states (`CUiComputedStyle`), templates
  instantiated and patches applied (`CUiTree`), **layout** (`CUiLayout`: sizes measured, rectangles arranged), the state
  of each node and its transitions as functions of time (`CUiMotion`), hit geometry (`CUiHits`), and the **display
  list** (`CUiDrawList`): an ordered list of engine-neutral commands - polygon, line, text run, picture, shadow,
  material, clip, transform. It asks two things of whoever runs it, through interfaces of its own: how large a text is
  in a typeface under a width (`IUiTextMeasure`, 10.1) and how large a picture is (`IUiPictures`). The check's rules live here too, so the
  tests and the tool run the very code the client runs.
- **`lib/OpenHOI3.Lua`** gives controllers the table `OpenHOI3.Ui` (`Global/CLuaUi`) and lists and loads them
  (`CLuaUiControllers`), beside `CLuaWindows`.
- **`src/Ui`** is everything of Godot's and nothing else: `CUiSurface`, a control that draws a display list and owns
  the hit table of a window or a row; `CUiBuilder`, which makes the engine's elements (`src/Gui`'s classes) for the
  names a window binds and puts each where layout says; `CUiAnimator`, the one node that advances what moves;
  `Effects/` and `Materials/`; the two interfaces answered from Godot's fonts and the texture manager.
- **`tools/OpenHOI3.UiCheck`** references `Content` and `Interface` alone and answers the two interfaces from the
  typeface files' own metrics and the pictures' headers (section 20).

**The renderer's independence is this and no more**: a mod's files meet only `Content`'s schema; `Interface` produces
rectangles and display lists; `src/Ui` is the one place that knows Godot. Nothing under `lib/` references Godot, as
ever. The engine is still a Godot program - the claim is about the mod, not about OpenHOI3.

## 6. The files

- **`interface/openhoi/ui/`** [mod], and the folders below it however deep, every file ending `.ui`. The folder is
  inside `interface/openhoi/`, which the original never opens (`reversing/findings/FINDINGS-guifolders.md`) and which
  is read in an enhanced game alone (`gameoptions.md`, section 5). The `.gui` reader does not list it; the ending is
  its own so that no reader of the original's kinds ever takes one of these files for its own. A folder says nothing to
  the engine: BlackICE may keep a file a screen, a folder for its theme, as it likes.
- **The syntax is the original's** (`clausewitz.md`): `key = value`, `key = { ... }`, `#` to the line's end, a list
  of bare values in braces, a quoted string where a value holds a space. Read by the same reader as every other file.
  Nothing else: no operator but `=`, no include directive, no macro language. What needs arithmetic is a quoted
  expression (section 7).
- **A file's top level** holds only these keys, any number of each, in any order across any files:

  | key | declares | section |
  | --- | --- | --- |
  | `requires` | the capabilities the file needs | below |
  | `theme`, `density` | a theme; a density | 8 |
  | `canvas` | how small the canvas may be drawn, `least_scale`; it has no name, the frontmost layer's is taken | 18 |
  | `style` | a style | 9 |
  | `columns` | a set of columns a list's head and its rows share | 10 |
  | `template` | a piece of tree with parameters and named blocks | 12 |
  | `window` | how a window of the `.gui` files is drawn | 11 |
  | `patch` | changes to a window or a template, always or under a condition | 12 |
  | `material`, `effect`, `animation` | a named material, effect or animation, for use by name | 14, 15 |
  | `marker` | what the engine draws at a place on the map: a battle's marker | 11.7 |
  | `masks` | which sprites are masks to be tinted | 8 |

  Any other key is reported and passed over.
- **Layering is by name, not by file.** Every layer's files are read, the frontmost first (`mods.md`). A definition -
  a theme, a style, a template, a window - is taken from **the frontmost layer that has one of that name**, whichever
  file it stands in; so a submod replaces BlackICE's `key` style by declaring `key`, and replaces nothing else. Two of
  one kind and one name in the same layer: the first is taken and the second reported, as a `window_motion` given twice
  is. A `patch` is the exception: **every layer's patches apply**, the rearmost layer's first, so a submod adjusts a
  window without restating it. Names are compared without regard to case, as the files' are.
- **`requires = { list glide tilt }`** names capabilities by the registry's names. One the engine does not have is
  reported with the version that has it, and **every window, style and template of that file is left out**: the
  windows keep their `.gui` declarations. So a mod written for a newer engine degrades to the original's windows on an
  older one, never to a half-drawn screen.
- **A window that fails** - an unknown kind of node, a template it uses missing, a bound element of the wrong kind -
  is reported once with every fault found and **built from its `.gui` declaration**. An unknown *key* is reported and
  passed over, and the window is still drawn: stricter than the original, which says nothing, and no harsher than it
  must be.
- **Controllers**: `script/openhoi/ui/**/*.lua` [lua], listed over every layer as the pages are (`modwindows.md`,
  section 1). **Shaders**: `interface/openhoi/ui/shaders/**/*.shade` [mod] (section 15.4), taken by path from the
  frontmost layer that has the file. **Words**: `localisation/openhoi/*.csv` [mod], as now.
- **During the migration** a window may have a scene (`scenes.txt`) or a declaration here. One with both is reported
  and the declaration is taken.

## 7. Values

Every key's schema names the type of its value; a value of another type is reported and the key passed over.

| type | written | |
| --- | --- | --- |
| length | `12`, `@size.gap`, `fill`, `fit`, `40%`, or a quoted expression | a unit is a unit of the 1080-high canvas, as a `.gui` pixel is (`interface.md`, section 3). `fill` takes what room is left, shared by `grow`; `fit` is as large as what it holds; a percentage is of the parent's inner size |
| colour | `"#RRGGBBAA"`, `"#RRGGBB"` (opaque), `{ 184 23 18 128 }`, `{ 184 23 18 }` (opaque), `@colour.accent`, or a quoted expression | **every colour carries transparency**: four components, whole numbers 0 to 255, the fourth the alpha, 255 where it is not written - as the original's files and `built_in` write colours (`builtin.md`); `color` is read wherever `colour` is |
| number, time | `0.62`; seconds | |
| word | one of the words its key's schema lists | another is reported with the words there are |
| text | `"OPENHOI_DIP_NATIONS"` or a quoted text with bindings | a localisation key is replaced by the mod's words; the engine words nothing (section 13) |
| name | `"country_listbox"` | an element, a style, a template |
| edges | `10`, `{ 10 12 }`, `{ 4 12 8 12 }` | all four; upper-and-lower then sides; upper, right, lower, left |
| reference | `@group.name` | a token of the theme (section 8) |

**An expression** is a quoted string where a length, a colour or a number is wanted:

- lengths and numbers: `+ - * /`, brackets, `min(a, b)`, `max(a, b)`, `clamp(x, low, high)`, `round(x)`; terms are
  numbers, tokens, percentages and **anchors** - an edge or a size of a named rectangle: `parent.width`,
  `screen.right`, `host.top`, `minimap.left`, `topbar.bottom`. `"minimap.left - @size.gap"`.
- colours: `mix(a, b, share)`, `alpha(a, share)`, `lighten(a, share)`, `darken(a, share)`.

**What these compute is defined by reference, so that two renderers give one colour** - each read in its source
(`blackice-art/research/scenes/LAYOUT-SOURCES.md`, outside this repository, with the texts' addresses). A length's
expression means what CSS's `calc()` means, `min`, `max` and `clamp` with it.

**`mix(a, b, t)` is CSS's `color-mix(in srgb, a, b t)`, which mixes premultiplied by alpha** (decided, section 24;
CSS Color 5, section 3, and CSS Color 4, section 13.5 "Interpolating with Alpha"). On the colours' own encoded
components, nought to one - sRGB as written, not linear light:

    alpha = (1 - t) x a.alpha + t x b.alpha
    c     = ((1 - t) x a.c x a.alpha + t x b.c x b.alpha) / alpha        for c of red, green, blue; nought where alpha is nought

Two opaque colours mix as plain shares; the difference is only where the alphas differ, and there it matters: a mix
towards a transparent colour **fades**, it does not turn towards that colour's unseen red, green and blue. The
specification's own worked case (Color 5, 3.5) is the test: red at alpha 0.7 mixed 25% with 75% of green at alpha
0.2 is `0.53846 0.46154 0` at alpha `0.325` - where a plain mix of the four components would give `0.25 0.75 0`,
which the text calls incorrect.

**The same rule wherever two colours are set between**: a `transition` and an animation easing a colour, the stops
of a `gradient` (9.2), a `ramp` (13.3). One function in `Interface/Ui` (`CUiColour.Mix`), never a renderer's.

**`lighten(a, t)` and `darken(a, t)` are ours** - CSS has none: the red, green and blue taken the share `t` of the
way to white, or to black, **the alpha kept**. That is the premultiplied mix of the colour made opaque towards opaque
white or black, with its own alpha put back; so a translucent colour lightens exactly as its opaque self does.

**Transparency, the rule** [engine]. A colour is kept as written - its red, green and blue not multiplied by its
alpha - wherever a mod or a shader sees one: a token, a style's key, a state's change, a material's parameter. A
transition sets a colour between two by `mix`, premultiplied as above. What is finally drawn of a node has the alpha

    colour's alpha  x  the layer's `alpha` (1)  x  the node's `opacity` (1)  x  every ancestor's `opacity`  x  its window's fade

so a translucent well under a fading window fades from its own 62% and not from solid, and a state that changes
`opacity` and one that changes a colour's alpha do not fight: they multiply. `alpha(@colour.x, share)` in an expression
multiplies a colour's own alpha by the share. **An `opacity` under 1 on a node with children applies to each thing
drawn separately**, so where children overlap the lower shows through the upper; a `group` with `effect = fade`
(section 15.3) draws them together first and fades the whole - the cost of a buffer, for where it is seen. The engine
multiplies the alpha in itself as it hands a colour to the renderer; a mod never writes a multiplied colour, and a
material cannot forget its window's fade, because the engine applies it after the material's own colour (15.4).

An expression is parsed once at load into a tree, checked for names that do not exist, and evaluated only when one of
its terms changes. There are no variables, no conditions and no loops in it: a choice is a `when` (section 13) and a
repetition is an `each` (section 13).

**The anchors** [engine]: `screen` (the canvas), `parent` (the node's parent's inner rectangle), `host` (the
rectangle the window's `.gui` declaration gives it, where the engine put it), `window` (the declared window's own
rectangle), `topbar` and `minimap` (the engine's own, empty rectangles at the screen's edge where there is none), and
`pointer`. A named window's rectangle is `window:<name>`, for a window that stands beside another's - by its own name or the one
it is `known_as` (11.3). **`beside`** is what its screen brought the window up beside, the row or the key it was asked at
(`CGuiWindow.StandBy`): a brigade's list of what it may become. **`fact.<name>`** is a fact that is a number (13.4), nought where none
is published: how deep in a tree a row stands, `pad = { 0 0 0 "fact.level * @size.oob_indent" }`.
**`sibling:<name>`** is, for a child of a `free`, a named child of the same `free` that stands before it in the file, with the place and the size
layout gives it: groups of words one under another in columns that may span several, `top = "max(sibling:left.bottom, sibling:right.bottom) + @size.band"`,
and a line between two of them, `height = "sibling:under.top - sibling:right.bottom"` - the technology trees'. In `left`, `right`, `top`, `bottom`, `width` and `height`; the
`free` is as high as all of it comes to. Of a child that is not shown it is the `free`'s corner.
**`node:<window>/<name>`** is a named part of another declared window, wherever its layout put it: the alerts stand where the
bar keeps room for them, at every width and density, `left = "node:topbar/alerts.left + host.left - 16"`. What measures from a
part is placed again as that window is laid out again; of a window that is not up it is the screen's corner.

## 8. Tokens, themes and densities

Three layers, as agreed: **tokens** hold every figure of the look; **styles** are built from tokens; **windows** name
styles and tokens and hold no figure of the look themselves. The third is a rule the check enforces as a warning: a
colour written out in a `window`, or a length that is not a token, a `fill`, a `fit` or a share, is reported as
"not themeable" (section 20). It is a warning because a one-off is sometimes right.

**This is the accepted model, arrived at independently**: the W3C community group's Design Tokens format (2025.10)
has the same typed tokens and aliases, and its resolver module has section 8.3's order under other names - sets of
tokens, *modifiers* each with named *contexts* and a default, an explicit resolution order, later standing before
earlier, aliases resolved last. The Clausewitz form and the group names here stay; the meanings are that format's.

### 8.1 Tokens

**A token may name a token**, of its own group or another (`key_foot = @colour.lit`; a `text` token's `colour`):
the name is followed after every layer has been merged, so an override of `lit` reaches `key_foot`; a circle is
reported and cut. That lets a mod keep the usual three tiers - raw values, meanings, a component's own - as a
convention of its files; the engine has no notion of tiers.

A token is a named value in one of the registry's groups [engine]:

| group | holds | used as |
| --- | --- | --- |
| `colour` | a colour | `@colour.accent` |
| `size` | a length: gaps, pads, row heights, column widths, cuts, edge widths | `@size.row` |
| `font` | a typeface: `{ file = "gfx/fonts/bi_text.ttf" }` or `{ gui = "Arial12" }` for a font the `.gfx` files declare | named by a `text` token |
| `text` | a way of writing: `{ font = text size = 17 spacing = 0 case = upper colour = @colour.rest }` | `@text.body` |
| `motion` | a way of moving: `{ time = 0.24 ease = out_cubic }` or `{ approach = 12 }` | `@motion.quick` |
| `sound` | a name of the game's `sound.sfx` or a file of the mod's: `"click"`, `"sound/openhoi/menu_lift.wav"` | `@sound.press` |
| `number` | a bare number: an alpha, a share, a count | `@number.dim` |

A typeface is the mod's own file, or one the `.gfx` files declare and the engine draws as `interface.md`, section 6,
has it; nothing is taken from the machine. A text token's `size` is the capital's cell in canvas units. The engine
chooses how to draw it - outlines, or distance fields where the text is drawn scaled or turned - and a mod never says.

### 8.2 A theme

    theme = {
        name = "black_ice"
        title = "OPENHOI_THEME_BLACK_ICE"
        default = yes
        tokens = {
            colour = {
                accent = "#B81712"   lit = "#ED291F"
                rest = "#BEC2C9"     white = "#F2EDE3"   dim = "#75787F"   off = "#4D4D54"
                good = "#85C775"     bad = "#F55C47"     warn = "#EDBD61"
                well = "#0505069E"   tile = "#121214EB"  slot = "#030304E6"   key = "#18191BF7"
            }
            size = { gap = 16 margin = 18 pad = 10 row = 28 row_tall = 56 head = 34 cut = 12 cut_key = 5 edge = 16 }
            font = { stencil = { file = "gfx/fonts/bi_menu_foot.ttf" } mono = { file = "gfx/fonts/bi_mono.ttf" }
                     text = { file = "gfx/fonts/bi_text.ttf" } }
            text = {
                title = { font = stencil size = 22 spacing = 1.5 case = upper colour = @colour.white }
                index = { font = mono size = 11 spacing = 1 colour = @colour.lit }
                label = { font = mono size = 11 spacing = 1 case = upper colour = @colour.rest }
                body  = { font = text size = 17 colour = @colour.rest }
            }
            motion = { state = { approach = 12 } drop = { time = 0.24 ease = out_cubic } quick = { time = 0.12 } }
            sound = { press = "click" lift = "sound/openhoi/menu_lift.wav" }
        }
    }

    theme = {
        name = "black_ice_amber"
        title = "OPENHOI_THEME_BLACK_ICE_AMBER"
        parent = "black_ice"
        tokens = { colour = { accent = "#C07A14" lit = "#F2A93B" } }
    }

- `parent` names a theme whose every token this one has unless it gives its own; chains may be as long as wanted; a
  circle is reported and cut at the theme that closes it.
- A theme may also hold `style = { ... }` blocks: a style given inside a theme stands, under that theme and its
  children, before the style of that name given at the top level. So a theme may change *how* a key is built, not only
  its colours - sparingly.
- **What else a theme may have in place of the top level's**, each under it and its children, nearest the chosen theme first; what it does not
  give is as it was. By its name, so no window says anything of it:

  | key | what it does |
  | --- | --- |
  | `material = { name = brushed shader = "..." params = { ... } fallback = ... }` | the material of that name - the engine's too. **With no `shader`** it is the next of its name behind it, its own `params` and `fallback` over that one's: `material = { name = bi_slab params = { fire = "#D8B45A" } }`. A key a layer gives that its shader has no param for is said once, and passed over |
  | `effect`, `animation` | the named effect, the named animation; an inline one is reached by its tokens and by `motion_pace` |
  | `picture = { name = "gfx/openhoi/signs/close.png" file = "gfx/openhoi/x/close.png" }` | the picture drawn wherever a window, a style or a material names the first: a sprite or a file, for a sprite or a file; as many frames side by side as the one it stands for; laid out as large as that one is. A mask stands for a mask: list it in `masks`. The main menu's scene asks it too (`frontendlook.md`, section 4.2) |
  | `sound = { name = "click" file = "sound/openhoi/x/click.wav" }` | the sound played for the first, a file of the mod's or a name of the game's, whoever plays it: a declaration, or the engine for one of the game's own |
  | `codes = theme` | every text that keeps the original's colour escapes (`codes = keep`, or none given) has each letter in the theme's `colour.code_X` instead: for a theme whose grounds the original's yellow cannot be read on |
  | `ground` | section 8.6 |

- **Tokens the engine reads by their names**, each where the theme gives it: `colour.code_R` and the other letters (9.4), `colour.veil` (what a
  window's veil and the backdrop of the country screens go towards; black), `size.rail_width`, `size.rail_gap`, `number.least_text`,
  `number.least_hit`, `number.tooltip_share`, `number.motion_pace` (every time and delay of a motion times it: 1), and the style `tooltip`.
- `title` is the localisation key of the name the options show. `default = yes` marks the one taken where the player
  has chosen none; where no theme says it, the first declared in the rearmost layer that declares any.
- **`dates = day_first`** has every date a declared window or a tooltip shows written as the top bar writes it, "15 February 1936" (`CDayFirst`,
  `CUiClient.Drawn`): the original writes "1936 Feb 15", "15 February, 1936", "15, February 1936", "February 15, 1936" and "1936.2.15". The month's own word stays, long or
  short. **What the game holds and what a binding reads stay as they were**: the words are changed as they are drawn. A line of more than 160 letters is the mod's prose, and left.
- **A token no theme of the chain gives** is reported where it is used, once, and a visible stand-in taken - magenta
  for a colour, 16 for a length, the engine's shipped typeface for a font - so a hole is seen and found, not guessed at.

### 8.3 A density

A density is a second set of token overrides, laid over whatever theme is chosen:

    density = {
        name = "compact"
        title = "OPENHOI_DENSITY_COMPACT"
        tokens = {
            size = { gap = 8 margin = 10 pad = 6 row = 22 row_tall = 44 head = 26 }
            text = { body = { size = 15 } title = { size = 18 } }
        }
    }

There is always a density named `default`, which changes nothing and needs no block. A theme may hold `density`
blocks of its own, for what a density changes under that theme alone. Three keys more:

| key | what it says |
| --- | --- |
| `parent` | the density whose tokens it begins from; `when = { density = <parent> }` holds under it too, as under a theme's children |
| `below` | a canvas width: on a narrower canvas it is had by itself, whatever the player chose (section 18) |
| `offered` | `no`: the player is not given it to choose, and it is had by its `below` alone; `yes` where not given |

**The order a token is resolved in**, the later standing before the earlier: the theme's chain from its root to the
theme chosen; the density's top-level block; the densities given inside the themes of the chain, root first. A `text`
token is merged key by key, so compact may change `body`'s size and keep its typeface.

**Theme and density are two instances of one mechanism, an axis** [engine] (`CUiAxes`, 21.1): a name; a set of
named *contexts*, each a block of token overrides (and, for a theme, a parent); a default; a place in the order of
resolution; a key in the player's settings; and a `when` condition of its name. The engine resolves "one context for
each axis" and nothing in it knows that there are two. A third axis - larger text, less motion (section 14), a
palette for colour-blind players - is a registry entry with those six things and no new machinery.

*For the mod, not a rule of the engine*: the published guidance on density is to keep sizes on a step of 4 units and
not to make dialogs and alerts denser.

**Why two axes and not one list of themes**: BlackICE with two themes and two densities is four looks from four small
blocks; as one list it is four full themes, and a fifth figure changed in "compact" is changed twice. Density is also
what a small screen needs whatever the theme (section 18). **Why not more axes now**: every axis multiplies what the
check must open and what the user must look at. A third - larger text for a player who needs it - is foreseen and is
decided for later (section 24); adding one is a registry entry and section 21's procedure.

### 8.4 Where structure differs

Tokens carry most of a density: rows thinner, gaps closer, text a size down. Where the *structure* differs - compact
shows three of the dossier's six figures and folds the rest, or puts two columns where there were three - a `patch`
with `when = { density = compact }` replaces **a named block** of the window, sets keys on a named node, or hides
one (section 12). Never a whole window: a window written twice is the duplication come back, and the check reports a
patch that replaces a window's root.

### 8.5 Tinted pictures, and what is never themed

- **A mask** is a sprite whose picture is a shape, not a colour. `masks = { GFX_bi_sign_gear GFX_bi_sign_flag }`
  [mod] lists sprites by the names the `.gfx` files give them. A mask is drawn by its channels: red times the
  `tint` of the part that shows it, plus green times its `tint2` where it gives one, alpha as it is. So a one-colour
  sign needs only a red channel, and a two-colour sign is one picture under every theme.
- **A picture that is not a mask is never tinted by a theme**: flags, portraits, photographs, the original's own
  icons, a unit's counter. A `tint` on a part showing one is reported. A material may still be laid on one (section
  15) - BlackICE tones the original's signs and prints its photographs so - because a material is a window's choice,
  made once, not a theme's colour.
- **An element drawn `own`** - the original's small icon of a good, a strength bar, a portrait - shows what its screen gave it, under every theme: a theme's
  `picture` reaches what a window draws, not that. Where such a sign must change with a theme, the window draws it through a layer (`source = own`, a material).
- The map, and everything on it, is not the interface's and is not themed here.

### 8.6 Grounds: ink on what it stands on

A theme whose plates are all dark needs one ink. One that has dark iron, light keys and paper needs three, and a window names its words by
what they are - `rest`, `caption`, `good` - and not by what they lie on. So **a theme says which of its plates another ink stands on, and what its
tokens are there**; no window's file knows of it:

    theme = {
        name = "military"
        ground = { name = "paper" tokens = {
            colour = { rest = "#2B2416" white = "#14100A" good = "#2F6B1E" bad = "#A3200F" }
            font = { stencil = { file = "gfx/fonts/typed.ttf" } }
        } }
        style = { name = "event_card" parent = "event_card" ground = paper  layers = { ... } }
    }

- **`ground = <name>` in a style** begins it: for the node with the style - its own words, its signs -, for all that is inside it, **for all that is
  laid over it in a `stack`**, where it fills the stack (a key or a row's card with its words over it), and for the rows of a list, the windows put
  at a place and the rail that stand on it. A child of a style has its parent's. A node may say it itself, **`stands_on = <name>`**, which stands
  before its style's. The nearest is had; `none` is the theme's own again (a dark well let into paper).
- **There every token is the ground's where that gives it**, and one that names another is followed anew: `code_G = @colour.good` is the ground's
  good, a ramp's stop and `alpha(@colour.lit, 0.5)` too. Colours, typefaces, ways of writing and numbers; a layout's lengths are not asked of it.
- A child theme's ground of a name is laid over its parent's. A name the theme has no ground of changes nothing, so a window may say `stands_on`
  for whichever theme has it.
- **A theme with no ground costs nothing**: what stands on what is asked once, as a tree is made, and only where there is one (`CUiGrounds`,
  `CUiLook.On`).

## 9. Styles

A style is a named face and manner: how a node is shaped, what is drawn of it, how its text is written, how it changes
with its state, what it sounds like. Declared once, used by name (`style = key`), inherited (`parent`).

    style = {
        name = "key"
        shape = { cut = { lower_right = @size.cut_key } }
        layers = {
            under = { kind = shadow offset = { 0 2 } colour = "#00000059" }
            body  = { kind = fill colour = @colour.key }
            top   = { kind = line side = top colour = "#FFFFFF0F" }
            foot  = { kind = line side = bottom colour = "alpha(@colour.lit, 0.18)" }
        }
        text = { as = @text.label align = centre fit = shrink least = 7 }
        pad = { 0 6 }
        hover    = { lift = 1.5 body = { colour = "mix(@colour.key, #261A17, 1)" } foot = { colour = "alpha(@colour.lit, 0.88)" }
                     text = { colour = @colour.white } }
        held     = { lift = -1 }
        chosen   = { body = { colour = "#2B1310FA" } foot = { colour = "alpha(@colour.lit, 0.9)" } text = { colour = @colour.white } }
        disabled = { body = { colour = "#0F0F11E6" } foot = { kind = none } text = { colour = @colour.off } }
        transition = @motion.state
        sound = { hover = @sound.lift press = @sound.press }
    }

That is the whole of the kit's `_key` (`scene_kit.py`), once. A `shape` has `cut`, `round`, `notch` and `slant`: its head so far to the right of its
foot, both within its rectangle (to the left where under nought) - a priority's leaning blocks. A shadow does not lean.

### 9.1 Shape

`shape` is the outline everything of the node is drawn in and hit by: a rectangle with, at each corner by name
(`upper_left`, `upper_right`, `lower_left`, `lower_right`, or one figure for all), a `cut` (a straight cut of that
many units) or a `round` (a radius); and `notch = { left = 4 }`, a side - `left` or `right` - pushed in to a point at its
middle: an arrow's tail. Where nothing is given, a rectangle. Cuts, rounds and notches ease with a `transition` as any length does. **The hit area is the shape** (section 16),
so what is drawn and what is pressed cannot part.

### 9.2 Layers

`layers` is an ordered block; each entry has a name of the style's own choosing and a `kind` of the registry's
[engine], and is drawn in the order written, under the node's content:

| kind | draws | keys |
| --- | --- | --- |
| `fill` | the shape filled | `colour`; or `gradient = { from to angle }`, CSS's linear gradient (CSS Images 3, section 3.1.1): the angle in degrees, **nought pointing up, clockwise**, so 90 points right; **`from` is at the starting point and `to` at the ending point** - at nought `from` is at the bottom and `to` at the top; the line runs through the middle of the shape's bounding rectangle and is `abs(W x sin A) + abs(H x cos A)` long, so the two colours fall exactly on opposite corners; between them the colour is `mix`, premultiplied (a gradient to a transparent colour does not darken on its way); 180 where no angle is given. `material`; `blend` |
| `line` | a line along one side or all of the shape | `side` (`top`, `bottom`, `left`, `right`, `all`), `colour`, `width`, `inset`, `length` (a length, or a share drawn from one end - a rule "drawn out") |
| `shadow` | the shape's shadow | CSS's box shadow (CSS Backgrounds and Borders 3, section 6.1), key for key: `offset`, `blur`, `spread`, `colour`, `inner = yes` (its inset) for a recess's upper edge. **`blur`** is the specification's: the shadow is as a Gaussian blur of **a deviation of half the figure** would make it, each pixel within 5% - so along a straight edge the colour changes over about twice the figure, centred on the edge; two renderers are held to that. **`spread`** moves the shape's straight edges outward (inward, for an inner shadow), the result floored at nought. **On a cut corner** - ours, CSS knowing only round ones: the shape grows outward by the spread **with each cut kept the same length**, so the shadow keeps the plate's silhouette; a round corner's radius grows by the spread as CSS has it. **An outer shadow is not drawn under the shape itself** - it is cut out of it, as CSS's is, which is what shows under a translucent fill - and an inner one is drawn only inside it |
| `glow` | light from the shape outward or from one side | `side`, `reach`, `colour` |
| `bar` | a mark: a filled rectangle at one side | `side`, `width`, `inset`, `ends` (how far short of the side's ends it stops; its inset where not given), `colour` |
| `picture` | a sprite or a mask | `sprite`, or `file` (which may hold bindings) with `frames` where it holds several side by side; `frame`, `fit`, `tint`, `tint2`, `material`, `blend`. `fit` is CSS's `object-fit` (CSS Images 3, section 4.5): `stretch` (its `fill`: the ratio not kept), `contain` (the largest that fits inside, ratio kept), `cover` (the smallest that covers, ratio kept, **what runs past cut at the shape**), `none` (the picture's own size), `scale_down` (as `none` or `contain`, whichever is smaller - the one that never enlarges a small texture). **`contain`, `cover`, `none` and `scale_down` are centred** unless `at = { x y }` (shares, 0.5 0.5) says otherwise. Ours beside them: `tile` repeats; `nine` is the original's `corneredTileSpriteType` border (`interface.md`, section 5). **`crop`** leaves so much of the picture's own edges out before it is fitted, as `edges` are written, in its pixels or in shares of it (`4`, `{ 5% 12% 37% 12% }`): a photograph's frame, the words under a button's sign. **`pad`** fits it so far in from the node's edges (`{ 4 8 }`): a sign standing in its key. **`source = own`** in an icon's style draws the picture its screen gave the element - an event's photograph - as a layer like any other: covered, shaded, with the declaration's words over it; **at the frame the element stands at**, where no `frame` says another |
| `none` | nothing | used by a state to take a layer away |

**`blend`** on a `fill` or a `picture` layer says how it is laid on what the node has drawn under it: `mix` (the
default), `add`, `multiply`, `overlay`, or `mask` (the layers under it are kept only where this one is opaque).
Several looks that would otherwise be materials - a tone laid over a picture, a picture cut to a mask - are two
layers and a blend, need no shader, and are checked like any key. A layer with a `blend` other than `mix` is drawn
by a canvas item of its own, as a layer with a material is (19.1).

A shadow and a glow are drawn outside the shape and **never count for the hit area or for layout**. Layers past these
are added by section 21.

### 9.3 States

A node is always in a set of **states**; a style's block named after a state changes keys while the node is in it.
The states [engine]:

| state | when |
| --- | --- |
| `hover`, `held` | the pointer is over the node's hit area; a button of the mouse is held on it |
| `disabled` | the element is greyed (`CGuiObject.IsGreyed`), or an icon drawn in its greyed look (`SetLook`): the screen's doing |
| `chosen`, `checked` | the screen marked the element chosen; a checkbox is ticked |
| `urgent` | the screen says it needs the player (a diplomatic offer running out: today's `openhoi_urgent`) |
| `focus` | the keyboard's choice is on it (section 16) |
| `empty` | a text with no words, a list with no rows |
| `scrolls` | a list with a rail that holds more than it shows: its rows end before the rail's strip (section 16) |
| `odd` | the window is the first, the third, the fifth row of its list, those filtered out not counted: its root's style |
| `open` | a part a controller or an action opened (section 13) |

**A container's `hover`** is the pointer anywhere over its shape, whatever in it takes the pointer: a well of the top bar lit
while one of its stocks is pointed at. The surface learns of it from the elements' own coming and going, never by asking each frame.

Inside a state block a layer is addressed by its name (`foot = { ... }`) and `text`, `pad`, `lift`, `raise` (15.3), `shift` (`{ x y }`, moved so
many units), `opacity`, `scale` and `shape` by their own. Where several states hold, later blocks of the style stand before earlier ones, but
`disabled` stands before all. **`when`** conditions (section 13) may stand in a style as they do in a tree, for a face
that depends on a frame or a fact.

A face that a `when` changes - a frame, a fact - eases as one a state changes.

`transition` names how a change of state is shown: every colour, length and number that differs is eased from where
it stands - not from the state's start, so a pointer swept across a row of keys does not flicker. A timed one runs
its `time` through its `ease` (section 14). **`{ approach = 12 }`** is the scenes' lights' way, defined so that it
does not depend on the frame rate: each frame the value moves

    1 - exp(-rate x dt)

of the distance still to go, `dt` the frame's seconds - the same curve at 60 frames a second and at 180, and never
past its aim on a long frame. (The scenes' `v += (to - v) * min(1, dt * 12)` is its first-order form, which differs
with the frame rate; the first draft of this spec called it a "spring", which it is not.) **`spring`** is kept for a
real one - `{ spring = { stiffness damping } }`, which may overshoot - and is not built: a capability for the day a
lift should bounce (section 21). A state may give a `transition` of its own for coming into it.

### 9.4 Text

`text` in a style says how the node's words are written: `as` (a `text` token), and over it `colour`, `size`, `align`
(`left`, `centre`, `right`), `valign`, `spacing`, `leading` (units from line to line at its size, the typeface's own height where not given), `case` (`upper`, `as_written`), `lines` (the most lines; `1` keeps it
on one), `fit`:

| `fit` | where the words are wider than their room |
| --- | --- |
| `shrink` | drawn smaller, down to `least`, by whole `step`s (1 unit where not given) so that a typeface is drawn at a handful of sizes and not at every fraction; then cut with an ellipsis. With `lines = 2` it shrinks no further than it must to be on two lines, broken by words |
| `ellipsis` | cut with an ellipsis |
| `wrap` | broken into lines, up to `lines`, then cut |
| `clip` | cut at the edge |
| `overflow` | drawn past it; the check reports it |

**`text_columns = 2`** sets a text's lines in so many columns, `text_gap` apart (12): with `lines` each is that many deep
before the next is begun, and what none has room for is cut; without it they are all alike. Each line wraps at the
column's width. A law's effects.

**`text_pairs = " : "`** parts each line at the first of that sign: what stands before it is written from the left, cut where it must be, and
what follows it at the line's right - a brigade's equipment, a name and its level.

**The engine's own text keeps its escapes**: colour codes, and the pictures that stand in a line - a country's flag (`@GER`), a
unit's counter (`£infantry_brigade`), a strength bar. Each picture is as large beside its words as the original has it beside a text
of 16, larger or smaller with them, in the middle of their capitals; it wraps as a word does, no cut goes through one, and `case =
upper` leaves its name alone. `codes` says what a colour escape does: `keep` (the
original's colours), `strip`, or `theme` - each escape letter taken from the theme's `colour.code_R`, `code_G`,
`code_Y`... where it gives them, so a theme's red is the text's red.

An ellipsis cuts at the end. A cut in the middle or at the start (a long unit's name with its number at the end) is
a later capability, by section 21.

**`figures = tabular`** gives every digit the widest digit's advance, so a figure's width does not change with its
digits. It is the default wherever a `change` of kind `roll` or `count` stands (14.1); `figures = as_drawn` is the
typeface's own.

**A text that may shrink needs, in layout, only its widest word at its smallest**: a figure 22 high in a tile gives way before
the tile runs out of its page.

**The least size** is a floor in the screen's own pixels, not the canvas's: `least_text` in a theme's `number` group
(11 where none is given: decided, section 24). A text whose size, times the canvas's stretch and the player's
interface scale, would come out under it is drawn at the floor instead and laid out so. **Where it then still does
not fit, it wraps onto another line and its row grows** (decided, section 24) - which layout can do because heights
are worked out after widths and a text narrows to its widest word before anything overflows (10.1) - and the check reports it for the shapes it tries: a figure that has to wrap is a
design to fix.

**`verbatim = yes`**: the words are shown as they come and not looked up in the localisation - a country's tag, of which that has a key too.

### 9.5 Change and sound

- **`change`** says how a text or a figure shows that it has changed: section 14.1.
- `sound` plays on `hover` (the keyboard's choice too), `leave` - lit no longer, but in the second and a half after a press, which takes the player somewhere -, `press`, `open`, `close`, a file of the mod's at `volume`. A sound is warmed before its first use and never plays from a
  hidden window; `once = <seconds>` holds a repeat off. The game's own sounds are still shaped by
  `interface/openhoi/sounds.txt` (`frontendlook.md`, section 8.5).

## 10. Nodes

A window's declaration is a tree of nodes. There are three families.

### 10.1 Containers

**A node may lay keys over its style's layers**: `layers = { sign = { file = "gfx/openhoi/signs/hud/$sign$.png" } }` on any node, by
the layers' names, before its states and `when`s are laid on. So one style serves every key of a bar, each with its own sign or hue.

A container places its children. Every container takes a `style` - a "plate", a "well", a "card" is a container with
a style, not a kind of its own - and `pad`, `gap`, `clip` (yes to cut its children at its shape; its cost is section 16's) and `order`.

| kind | places its children | keys |
| --- | --- | --- |
| `row`, `column` | one after another, across or down | `gap`, `align` (across the direction: `start`, `centre`, `end`, `stretch`), `justify` (along it: `start`, `centre`, `end`, `between`), `reverse` |
| `grid` | in cells | `columns` (a count - a density's own token among them, or worked out of a fact: `"1 + clamp(fact.options - 6, 0, 1)"` -, a list of lengths, or a `columns` set's name), `rows`, `gap`; a child's `span` |
| `flow` | across, onto further lines as they fill; with `axis = down` one under another in columns of `per_line`, the first at the right with `reverse = yes` | `gap`, `line_gap`, `per_line`, `axis`, `reverse` |
| `stack` | all in the same rectangle, later over earlier | `align`, `valign` |
| `free` | each where it says | a child's `at`, `from` and `size`, or its `left`, `right`, `top`, `bottom`; `turn` |
| `scroll` | its children one under another, larger than itself, moved | `axis`, `rail`, `wheel`, `fade`, `fade_colour` (section 16) |
| `view` | its children where a `free` puts them, larger than itself, enlarged and moved | `zoom = { least most }`, `drag`, `wheel`, `rail`, `rail_across` (section 16) - the technology tree's |
| `group` | its children drawn together through an effect | `effect` (section 15) |

**A child's own keys**, read by its parent: `width`, `height`, `least_width`, `most_width`, `least_height`,
`most_height`, `grow` (its share of the room `fill` leaves; 1), `yields` (`yes`: it gives way before its neighbours, down to its least, where there is
too little room for them all: an event's photograph before its text), `margin`, `align` (itself, against the parent's),
`shown`, and `snap` (below).

**`free` is the `.gui` model**, kept for what has a geometry of its own: a child is put `at = { x y }` measured `from`
one of the original's seven points (`upper_left` ... `centre_down`, `interface.md`, section 3), or pinned by edges
(`left = 10 right = 10`: stretched between), each a length or an expression; `turn` turns it by degrees about its
middle. A child in a `free` that says none of these stands where its `.gui` declaration puts it, for an element that
has one - so a window may be taken over a part at a time.

**Layout, the rule** [engine] (`CUiLayout`). The first draft measured leaves first and arranged root first, in two
passes. **That cannot size a text that wraps**: its height is not known until its width is, and its width is a
`fill`'s or a column's, known only on the way down. Every layout engine meets this. **Taken: Clay's order of passes
and flexbox's sharing of room** - each read in its source (`LAYOUT-SOURCES.md`: Clay's `clay.h`, its
`Clay__CloseElement`, `Clay__SizeContainersAlongAxis` and `Clay__CalculateFinalLayout`; CSS Flexbox 1, section 9.7;
Yoga's `CalculateLayout.cpp` and `PixelGrid.cpp`). **Widths wholly before heights**, a fixed number of passes, the
whole a pure function of the tree.

Every node has, on each axis, a **wish** and a **least**.

1. **Widths, leaves up.** A fixed width is both. A `fit` width's wish is its children's wishes along its direction
   plus gaps and pad (across it: the largest child's plus pad); its least the same over their leasts - except that a
   container that clips or scrolls along an axis does not add its children's leasts there: it can hide them. A
   **text's wish is its width on one line and its least its widest word**. Each is held to the node's own
   `least_width` and `most_width`. A **share** (`40%`) is nought for now. A **`fill`** has a wish of nought and the
   least of its content. (*Ours, with flexbox*: Clay starts a growing child from its content's size and has no
   weights; nought is CSS's `flex: <grow>`, and is what makes `grow = 2` twice as wide as `grow = 1`.)
2. **Widths, root down.** For each parent, with its own width now known:
   - **A share is that share of the parent's inner size less its gaps** along the direction - Clay's definition -
     and **takes no `least` or `most`** (one given is reported).
   - **Along the direction**, the room is the inner size less the children's wishes, the shares and the gaps.
     *Room to spare*: it is shared among the `fill` children by `grow`, under their limits (the loop below).
     *Too little*: **the children shrink** (decided, section 24; below).
   - **Across the direction, every child that is not fixed - `fit` included - is held to the parent's inner size,
     and never under its own least**; a `fill` takes the inner size, up to its `most`. **This is how a text in a
     `column` wraps**: a `fit` text is narrowed to the column's inner width, no further than its widest word.
3. **Text is wrapped** at the width it was given: greedily by words; a word wider than the whole line stands alone on
   its line and runs past it (and is reported); a trailing space is not counted. That gives each text its lines.
4. **Heights, leaves up**, as step 1, a text's height now its lines'.
5. **Heights, root down**, as step 2.
6. **Positions**, from `align`, `justify`, pads, gaps and, in a `free`, each child's own keys. **Where the content
   is still larger than its parent it is laid from the start, whatever `justify` says** (Clay's rule), so that what
   overflows runs off the end and not off both sides.

`row`, `column`, `grid`, `flow` and `stack` are all served by it; a `flow` breaks its lines in step 3, with the text.

- **`IUiTextMeasure` is Yoga's measure function** (`YGMeasureFunc`): a text, its computed style, **a width and a
  mode** in - *unbounded* (Yoga's `Undefined`: whatever it wants, on one line), *at most* (`AtMost`: as large as it
  wants up to this - wrap within it), *exactly* (`Exactly`: it has this, whatever it wants). **The width given is
  the inner width**, the pad already taken off by the caller. **Where both width and height are exact the text is
  not measured at all**; on an exact axis what the function answers is ignored. Out: a size - and, ours, a count of
  lines, which Yoga's does not give. A text's least is the same function asked "at most nought". The client answers
  it from Godot's paragraph shaping, which needs no node; the check from the typefaces' metrics (20.2); the tests
  from a fake of fixed advances.
- **Sharing room to spare under a `least` and a `most` is CSS Flexbox's "resolving flexible lengths"** (section
  9.7 of that specification - not Yoga, which runs a shorter two-pass form its own source calls a deviation). Each
  `fill` starts at its base and unfrozen. In a loop: the room left is shared among the unfrozen by `grow`; each is
  then held to its `least` and `most`, and the adjustments summed (held size less shared size). **The sign of the
  sum decides who is frozen this round, one kind only**: positive, those raised to their `least`; negative, those
  cut to their `most`; nought, all - and the loop ends. Each round freezes at least one. So one child at its least
  while another is at its most comes out as the specification has it, which "freeze whoever broke a limit" does not.
  **Where the `grow`s of the unfrozen add up to less than one, only that fraction of the room is shared** (the
  specification's rule): two children of `grow = 0.25` take half the room between them.
- **Too little room: children shrink, the widest first** (decided, section 24) - Clay's rule, chosen over flexbox's
  weighted shrinking because it needs no second factor on every child and gives way where there is most to give.
  Every child along the direction that is not fixed and not a share is taken in: each round the widest are brought
  down towards the next widest, by no more than the shortfall shared among them, and **a child that reaches its
  least is left there** - a text's least is its widest word, so **a text in a `row` now narrows and wraps** (step 3)
  before anything overflows. The widest give way first until they are level, then they shrink together. **Inside a
  container that clips or scrolls along that axis nothing shrinks**: its content is meant to be larger than it.
  **Only what still does not fit when every child is at its least overflows, at the end, and that is what the check
  reports** - with, as a note, every text that wrapped for want of room, since a figure that has to wrap is a design
  to look at (9.4).
- **Edges are rounded to the screen's own pixels, not sizes to units** (decided, section 24). Every edge, in the
  window's own coordinates from its corner, is multiplied by **the scale from canvas units to the screen's pixels**
  - the canvas's stretch times the player's interface scale: Yoga's `pointScaleFactor` - rounded, **a half going
  up**, and divided back; within a ten-thousandth of a whole pixel it is that pixel. **A node's place and its size
  both come from its rounded absolute edges**, the size their difference - so three children of 33.3 fill 100 as
  33, 34, 33 with no gap and no overlap, and a hairline lies on whole pixels at every scale, not only at a scale of
  one. (*Where this parts from Yoga*: Yoga takes a size from rounded absolute edges but rounds a node's position
  relative to its parent by itself, so in a nested tree a drawn edge can be a pixel from the edge its size was
  worked out from. Not copied.) **A text's box is never rounded smaller**: its start is rounded down and its end up
  (Yoga's rule for text), so rounding never cuts a letter. Rounding each size instead would let the error add up
  along a row. A change of the scale lays out again (section 18).
- **A window centred stands on a whole unit** (`CUiWindowPlace.About`): one an odd number of units high falls halfway between two pixels, and which it was drawn
  on hung on the last bits of its motion's end, so that one opening of it stood a pixel over the next. It goes to the lower, or the right: a half goes up.
- **What is typed is set on the pixels again when its window has moved** (`CPixelWatch`): a glyph is set on a whole pixel as it is drawn, and an edit box drawn
  while its window still slid in kept the place of that frame, its words a pixel over or under.
- **`snap`** says otherwise for a part [mod] (asked for by the user: "I wonder if mods can state otherwise for
  specific parts (pictures and what not)"): a key of any node, any style and any layer.

  | `snap` | its edges |
  | --- | --- |
  | `pixel` | on whole pixels of the screen - the default |
  | `unit` | on whole canvas units, whatever they come to on the screen: where a design is drawn to the unit and should scale as one picture |
  | `none` | where layout puts them, fractions and all: a picture or a part that moves or grows smoothly, a soft glow, anything a pixel's step would show as a judder |

  A node's `snap` is its own edges' and is **inherited by what it holds** unless a child says its own; a layer's is
  that layer's alone (a `glow` drawn `none` on a key that is `pixel`). Neighbours share an edge, so a child set
  `none` between two `pixel` children keeps their rounded edges on those sides: a node never opens a gap. **In
  motion**: while a transition, an animation or a glide is moving or sizing a node, **it is drawn where the motion
  puts it, unsnapped** - a slide stepped pixel by pixel judders at low speed - **and snaps as it comes to rest**;
  the last fraction of a pixel is eased, not jumped. `snap = pixel` with `moving = snapped` keeps it on pixels all
  the way, for a hairline that must never soften. Opacity and colour never move an edge. **Inside a `tilt` or `lean`
  group** the children are snapped in the group's own flat plane before it is drawn through its mapping; what the
  mapping then does to an edge is not snapped - a leant plate's edge is not on pixels and cannot be - and with the
  plane at rest and unturned the group is drawn exactly as if there were no group. A marker on the map stands on
  no pixel of the map's but where the camera has it (11.7).
- A node whose width and height are both fixed is a **layout boundary**: a change inside it runs the six steps on
  what is inside it alone.
- A `grid`'s tracks, and a `columns` set's, are the familiar grid of fixed, `fit` and `fill` (star) tracks:
  `width = fill least = 110` is a star track with a least.

**Where this is Clay's, flexbox's, Yoga's or ours**, in one place: the order of passes, the wish and the least kept
side by side, a share's definition, the holding across the direction, the widest-first shrinking and the start-laid
overflow are Clay's; the weighted sharing with its freeze loop is CSS Flexbox's; the measure function, the rounding
to device pixels with a half going up, and the text box never rounded smaller are Yoga's; a `fill` starting from
nought, the count of lines, a place taken from the rounded absolute edge, `snap`, and reporting what still overflows
are ours. Clay itself rounds nothing and has no weights; Yoga does not run the full loop.

**A `columns` set** is declared once and shared by a list's head and its every row:

    columns = {
        name = "nations"
        col = { name = flag width = 34 }
        col = { name = name width = fill least = 110 }
        col = { name = threat width = 48 align = right }
        col = { name = stocks width = 112 }
    }

A `grid` with `columns = nations` has those columns, and a child says `col = threat`. The widths are worked out once,
by the node that owns the set (the list), from its own width; head and rows read them. That ends the scenes' published
column positions (`bi_build_cols` and its kind).

### 10.2 Parts

A part is the mod's own: it draws and binds nothing of the original's.

| kind | is | keys |
| --- | --- | --- |
| `label` | words of the mod's | `text`, and any `text` key of section 9.4 |
| `rule` | a line | `style`; `sweep = yes` to be drawn out as its window arrives |
| `picture` | a sprite, a mask, a file or a flag | `sprite`, `file`, or `flag_of = "<element>"` - the flag of the country that element shows, as its file draws it - `frame`, `fit`, `tint`, `material` |
| `spacer` | room | `width`, `height`, `grow` |
| `key` | a button of the mod's own, with an action | `text`, `style`, `press` (section 13), `tooltip`, `shortcut`; `point = { <fact> = <value> }`, facts that hold while the pointer is on it and are nothing once it has left: which tile's detail is shown |
| `slider` | a figure of the mod's own, set by hand | `value`, `least`, `most` (each may be bound), `step`; drawn part by part as a `scrollbar`: `style`, `fill`, `thumb`, `thick`, `inset`; **where it stands is the fact of its `name`**, told as it is dragged, and `press` is done as it is let go: `press = { act = investment value = "[fact.payback]" }`. What a hand set stands until its `value` says something else |
| `field` | a box typed into, of the mod's own | `name`, `style`, `hint`; read by a controller |
| `meter` | a share shown: a bar, blocks, a ring | `value`, `form` (`bar`, `blocks`, `ring`), `count`, `axis` (`across`, `up`: a bar filled from its foot), `tip` (a colour: a line across a bar's end of what is lit, standing `tip_past` past either side, 3 where not given), `colours` (`{ lit unlit edge }`, bindable each; `edge` a line round an unlit block; the blocks in the shape of the node's `style`), `hot` (a block just lit comes in that colour and cools over `cool` seconds), `glow` (a light round each lit block, stronger while it is hot), `next` (the block after the last lit swells in that colour), `hole` (a ring's, a share of its breadth; two thirds), `sweep = yes` (drawn out as its window arrives) |
| `table` | rows and columns its screen gives under its `name` (`CGuiWindow.ShowTable`): **the columns stand by what they hold** - figures as wide as they need and to the right, the words sharing the rest, in a smaller type where it is crowded -, a head that is a picture or an abbreviation says its name in full in a tooltip where its screen gives one, the heads one strip whatever room there is between the columns, a press of a head sorts, a press of a row does what its screen says, the rows in view alone are drawn, each once | `row` and `head`, their heights; the styles `head_style` (`chosen` where sorted by it, the fact `sort_reversed`), `row_style` (`odd`, `hover`, `chosen` where its screen marks it), `press_style` for a row that a press does something with, and for the words by the row's states `names` (the first column), `words`, `figures`; `dense`, how much smaller; `gap`, the room between two rows; `cell_pad`, `picture`, `least_names`, `least_words`; **`most_names`, `most_words`, `most_figures`**, how far room to spare widens a column - the table ends where its columns do, its rail beside them, or **`justify = between`** has the room no column takes between them all, the last ending at the table's edge -; `sort_style`, a sign right behind the words of the head the rows are sorted by; a table that is lists side by side says that its first column names no row (`CUiTableData.FirstNames`) and has it written as the others; `after`, the room kept between a column of figures and the words after it; **`across = yes`**: columns that cannot all be read in the width are not narrowed but moved, the first kept, by a rail at the foot or the wheel with Shift; `rail`, as a list's; `enter`, how a table newly given comes in |
| `canvas` | a picture a controller paints | `paint`, `inputs` (section 17.3) |
| `effect` | an effect of section 15 filling its rectangle | `kind` or `use`, its keys |
| `use` | a template, here | `template`, its parameters and blocks (section 12) |

**Any part or container may have a `tooltip`** (section 16): a picture that is a bare sign, a figure, a row.

A part needs a `name` only where something refers to it: a patch, a controller, a condition, an anchor.

### 10.3 Elements

An element is the engine's: **the thing a screen finds by name and fills**. Its kind here must be the kind its `.gui`
declaration has, or the window fails:

| kind | the `.gui` kind (`interface.md`, section 2) | the class a screen holds |
| --- | --- | --- |
| `button` | `guiButtonType` | `CGuiButton`; with a `text` it shows the mod's words in place of its own |
| `checkbox` | `checkboxType` | `CGuiButton`; with a `text` as a button |
| `icon` | `iconType` | `CGuiIcon` |
| `text` | `instantTextBoxType`, `textBoxType` | `CGuiTextBox` |
| `edit` | `editBoxType` | `CGuiTextBox`; its line stands in the middle of the room the declaration gives it, the caret on it - not by the original's arithmetic of the file's height and border (`interface.md`, section 8), which is a `.gui` window's |
| `list` | `listboxType` | `CGuiListBox` |
| `box` | `OverlappingElementsBoxType` | `CGuiOverlappingBox` |
| `scrollbar` | `scrollbarType` | `CGuiScrollbar` |
| `shield` | `shieldtype` | the shield's |
| `window` | `windowType`, `eu3dialogtype` | `CGuiWindow` |
| `place` | `positionType` | what the screen makes there |

Keys every element takes, beside a child's own of 10.1:

- **`name`** - the original's, and needed.
- **`draw`** - `face`: the style draws it and nothing of its own picture is drawn (the scenes' "bare"); `own`: it is
  drawn as its `.gui` declaration has it - its sprite, its frames, the engine's text - inside the rectangle layout gives
  it (the scenes' "shown"); `both`: its own picture over the style's layers. Where no `style` is given, `own`; where
  one is, `face`.
- **`style`**, and for a picture drawn `own`: `fit` (`stretch`, `contain`, `cover`, `none` - its own size, in the middle -, `scale_down`, or `as_declared`, its own size at its upper left) and `material`.
- **`keeps_room = yes`** - its place is kept in the layout while its screen hides it: the cabinet's lists, hidden while a minister
  is chosen, come back scrolled where they were.
- **`tooltip`** - words of the mod's for an element whose screen says nothing of it: the land orders' missions. Where its screen answers, that is what is said.
- **`off_tooltip`** - why it is off, in the mod's words: written under whatever is said of it, its screen's words or the mod's, while
  it is off or greyed, and not twice where that says it already. A key that may be off for one reason has a key of the localisation;
  for several, `when` gives another, or it is bound.
- **`typed_in`**, an `edit`'s - a font of the interface files its line is drawn and typed in, in place of the one its `.gui` declaration names, which
  the original reads too: `typed_in = "bi_fx_m"`. It is a font by its name there, not a theme's typeface.
  Its line is in that font's own colour, **or in the one its style's `text` says**, the caret with it: `style = { name = typed text = { colour = @colour.rest } }` in a theme whose fields are light.
- **`hit`** (section 16), and **`states_of = "<element>"`** on any node: its style follows that element's states -
  a row lit as its button is. **It may name a container of the window** that has a `name`: the words of a row, lit wherever on the
  row the pointer is.

**A `list` drawn `face`** shows nothing of the ground its file gives it (`backGround`: the console's frame), its rows as ever.

Kinds' own keys: a `text`'s are section 9.4's, and `text`, the mod's words in place of its own as a button's, bound: `"[element:value.plain|signed]"`, its own figure
with its sign; what its screen says of it - its tooltip, whether it is shown - stays; an `icon`'s `as = meter` draws a progress icon's fill as a `meter` and
`as = ring` a pie's slices as a ring - with a `meter`'s `hole` and `sweep`, and `raise = 6`, how far the slice its screen chose
(`CGuiIcon.ChosenSlice`) stands out of it, lit, and `lift` with `lift_under`, the colour a slice too dark to be seen is mixed towards - each in the colour its screen gave it (what `StateOf` gives a scene today as `value` and `slices`) - the value a
progress icon's fill, and for any other icon its frame's share of its frames, unless it is given a `value`; a `list`'s are
`scroll = glide`, `rows` or `none` (as high as all its rows, for a `scroll` it stands in to move), `gap` (the room between one row and the next, none where
not given: a row's height is its card's alone), `across` (how many of a gliding list's rows stand side by side, the next under them; of `uneven` rows each line is as high as the highest in it) and `border` (how far in its rows begin, its file's where not given), `rail` (a style), `row_height`, `columns`, `fill`, `pin` (section 16); a `box`'s `from` (`left`, `right`,
`centre`: today's `openhoi_format`), `axis` (`across`, `down`), and **`scroll = glide`**: its elements never laid over one another, as the original's
box closes them up, but each whole and `gap` past the last, cut at the box and moved along it by the wheel and its `rail` - a list's block, at its foot, or at its right
where it runs down, where each declared element with no width of its own is as wide as the box; a `scrollbar`'s are below; an `icon`'s `as = flag` the plain flag of the country it
shows; a `window`'s are a window's (section 11); a `place`'s are a container's, for it
*is* one (section 11.4).

**An icon's `as = lines`** draws a chart's lines as its screen gave them (`CGuiIcon.Lines`), from the box's left to its right, `thick` wide with
a `glow` round each, one that never leaves nought in `flat`. **A ring's `palette`** gives its slices colours of the theme's in turn, in place of its screen's.

**A `scrollbar`** - a slider across or down - is drawn by its pictures, or with a `style` part by part, each eased between its own
states: `style` its track, `thick` across the bar's middle and `inset` from its end keys; `fill` the style of the track up to the
middle of what is moved; `thumb`, `less` and `more`, each `{ style width }`, `width` how long it is along the bar; and `mark`, the same, drawn where the thumb's middle
would stand at a value the screen marks on the bar (`CGuiScrollbar.Mark`: lend-lease's limit) while it marks one. It is pressed and moved
by the parts as they are drawn. The track, its fill and the thumb are lit with the pointer anywhere on the bar, an end key by itself; all
of it is `disabled` while its screen has it locked or greyed, and so is the element, for whatever asks its state (a padlock beside it).

## 11. A declared window and the original's names

    window = {
        name = "diplomatic_country_entry"
        ...
    }

**`name` is a window of the `.gui` files** - a `windowType` at the top level or inside another, a row's type a screen
makes with `CreateEntry`, a window of the mod's own in `interface/openhoi/*.gui`. The engine makes the window as ever,
from its type and by the same code (`CGuiWindow.Create`, `CreateEntry`), and where the mod declares it here, **builds
what is inside it from the declaration instead of the type's own children**. What follows is the contract.

### 11.1 The elements

- **An element named here is built as its `.gui` declaration says and takes from it everything this file does not
  give** [gui]: its sprite and frames, its font where no style gives one, its `shortcut`, its click sound, its
  tooltip's key, a list's `spacing`, a text's `maxWidth` where layout gives no width. The `.gui` file stays the
  element's birth certificate; the `.ui` file is its place and its face. So a mod never restates what the original
  declares, and a submod's change to the `.gui` element still reaches it.
- **A name is the asking window's own first.** Two windows put in one page may each have an element of a name - the intelligence
  screen's own figures and its target's both have a `value_active_spies` - and an `of`, a `shows`, a `states_of`, a `flag_of`
  and an `[element:...]` mean the one of the window whose declaration they are written in; then the page's; then another's.
- **Where it stands is the declaration's alone**: a place its screen gives it in its window (`CGuiObject.PutAt`, a marker beside the column it
  speaks of) does nothing here; what the place said is published as a fact.
- **The screen finds it as it always has**, by name, case aside, wherever in the tree it stands: under three
  containers, in a template, in a patch's block. The registry a window answers `Find...` from is by name alone.
  **No screen's code changes for a declared window, and none asks whether a window is declared** - the test of this
  design. Where a screen today has a branch for a scene (`IsScene`), the migration removes it (section 22).
- **An element the `.gui` window has and the declaration leaves out is not built**, and a screen asking for it gets
  nothing, quietly - as a scene's window does today. But leaving one out by accident cost rounds (the notes: "host
  everything the C# finds"), so **the declaration must say so**: `omit = { bg_icon old_frame }` in the window lists
  the names left out on purpose, and every other name of the type's that the declaration does not place is reported at
  load, by name. A window is clean when every one of its type's names is placed or omitted.
- **A name the `.gui` window does not have** is a part's own and binds nothing; an *element* kind given such a name is
  a fault (the window fails): there is nothing to build it from.
- **Two elements of one name** in one declaration: the second is reported and not built - but see variants, 11.5.

### 11.2 Windows inside windows, rows, and windows beside

- **A window inside a window** is an element of kind `window`, placed like any other; what is inside it is that
  window's own declaration (`window = { name = "country_info" ... }` at the top level), or its `.gui` children where
  it has none. Its declaration may be given for one parent alone, **`name = "country_espionage/country_info"`**,
  which stands before the bare name - the files give two screens' windows one name (today's `parent/window` in
  `scenes.txt`). So may a row's, for the window its screen makes it for: `goto_box/save_game_entry`, a type two lists share.
- **A window inside a window that comes and goes by itself** - its own declaration has an `enter` or a `leave` - keeps a surface of
  its own, its parent saying only where it stands: the log's drawer in the bar.
- **A window inside a window with a `place` of its own** stands by that, on the canvas, wherever the window that holds it stands;
  the outer declaration says only that it is there. The lists that come up beside a row of the unit panel, the order of battle's second view.
- **A row** is a window like any other, declared by its type's name. Its `height` (and `width`, where it does not fill
  its list) is what the list counts by; where the declaration gives none, the type's. A list lays its rows itself;
  a row's declaration never places itself.
- **A window a screen makes beside its window** - a dialog, a builder, an opener - is declared by its own name and
  says where it stands with `place` and the anchors of section 7: `place = { left = "window:country_production.left"
  top = "window:country_production.top" }`. That ends the scenes' published origins (`bi_prod_origin` and its kind).

### 11.3 A window's own keys

| key | |
| --- | --- |
| `name` | above |
| `style` | its ground: a page, a card, nothing |
| `place` | where it stands: `left`, `right`, `top`, `bottom`, `width`, `height`, `centre` - lengths, anchors, expressions; and `keep = { top right bottom left }`, kept on the screen so far in from its edges: moved in, and laid out no larger than that leaves, what scrolls in it giving way. Where not given, its `host` rectangle: where the `.gui` file and the screen put it |
| `layer` | `as_made` (where the engine draws it today) or `top`: over all else in what holds it from when it is shown, for the eye and the pointer alike - the multiplayer menu over the main menu's panel, which its file has after it. Over the whole interface a window is put by a `veil` that covers the screen |
| `omit` | 11.1 |
| `facts` | facts it begins with (13.4): `facts = { tab = resources }`, the tab shown before one is pressed |
| `enter`, `leave`, `change` | how it comes, goes, and shows new contents (section 14); a `when` of the window's may give another - an order given goes another way than one put away |
| `veil` | what lies under it while it is up (section 16) |
| `grip` | the named part a moveable window is dragged by (section 16) |
| `remember` | a name under which the place it was dragged to is kept while the program runs: the next window that names it comes up there, and stays there whatever it stood beside does |
| `deck` | the deck of windows it is a card of (section 11.8) |
| `tilt` | `with_hud`, `none` (section 15) |
| `move` | a time and an ease, or `{ approach }`: how it goes to another place while it is up - the unit's panel as the order of battle opens beside it; there at once where not given |
| `known_as` | a name others measure it by, `window:<name>`, that several windows may share: of the panel of one unit and that of several, the one last up |
| `tooltips` | `at_pointer`, `aside`: where its tooltips stand (today's `openhoi_tips_at`) |
| `prepare` | `at_load` (made, filled and drawn once behind the loading screen - today's `DrawUnseen`), `when_opened` |
| `controller` | a controller's name (section 17) |
| one container, or several nodes | its content; several are a `stack` |

A window's node is as large as what it declares, **never the size its file gave it** where the two differ: the file's
box taking clicks beside a card drawn elsewhere was one of the input traps (section 1.4).

### 11.4 What a screen makes at a place

A screen builds some elements itself and puts them at a `positionType`'s numbers: the diplomacy screen's continents
(`continent_offset`), its factions' boxes (`faction_start`), the production screen's sliders
(`domestic_eco_slider_start`), an event's options (`event_option_offset`), the orders windows' date. In a declared
window **a `place` of that name is a container, and what the screen makes there becomes its children**
(`CGuiWindow.AddBeside`, already built for the scenes):

    place = { name = "continent_offset" as = grid columns = 3 gap = 5
              item = { style = chip width = fill height = @size.chip } }
    place = { name = "alignment_origo" as = free origin = { @size.origo_x @size.origo_y } spread = @number.origo_spread
              item = { style = marker draw = both width = 20 height = 20 } }

**Rows made as they come into view** are put at a place one by one; `CGuiWindow.ArrangeBeside` says their order there, and
`CGuiWindow.RoomFor` how high the place may grow with the window kept on the screen: how many a screen makes.

**A place may also be an icon of the window's own** that is there only to say where: the battle window's `left_pos` and `right_pos`,
where each side's window hangs, whichever kind of battle's it is. The icon itself is not made.

`as` is any container kind. **`item`** is the style every such child is given, or a block of the keys it is given:
`style`, `draw`, `fit`, `least`, `width`, `height`, `text` - a button's words, where **`[element:self.country]`** is what the element put there shows - and `verbatim`, never a template: a window made there is drawn by its own type's
declaration, and an element is one element. A `place` the declaration omits leaves what the screen makes where the files
put it.

**In a `free` place** a screen may measure from the place's point - the alignment triangle's countries, so many of the
files' pixels from `alignment_origo`. **`origin`** says where in the place that point stands, **`spread`** how many units
one of the files' pixels is there: a smaller triangle keeps every country where it belongs. **A window put in one says
itself where it stands**, by the child's keys written at the root of its own declaration - `at`, `from`, `left`, `right`,
`top`, `bottom`, `margin` - which a `when` there may change: a faction's badge is over the triangle, or at its left or its
right, by its own symbol's frame, and its parent knows nothing of factions.

### 11.5 Variants and the one set of elements

A patch may move an element, restyle it, hide it, or put it in another block (section 12). Across a window's every
patch, **an element is built once**: the set of elements of a window is the union of what its declaration and all its
patches place, and a variant that does not place one has it hidden. That is what lets a switch of density restyle in
place (section 18), and it is why the same name in a block and in the block that replaces it is not "two of one name".

### 11.6 Three windows of BlackICE's, as they would be written

Written from the generators' own lists of what each scene hosts (`make_diplo_scenes.py`, `make_leader_scenes.py`);
the styles and templates named are the mod's, declared once elsewhere. They are illustrations to be proved in stage 1
(section 22), not files that exist.

**A row of the diplomacy screen's nations** - in the scenes a script of some 1,100 lines shared by fourteen files,
of which this row's part is `_lay_nation` and `_draw_nation`:

    window = {
        name = "diplomatic_country_entry"
        height = @size.row
        grid = {
            columns = nations  align = centre  style = row_strip
            button = { name = "country_button" hit = parent }           # the whole row chooses the country
            icon   = { name = "country_icon" col = flag draw = own fit = contain hit = none }
            text   = { name = "name" col = name as = @text.body codes = strip fit = shrink least = 11 hit = none }
            text   = { name = "threat" col = threat as = @text.figure codes = strip align = right hit = none
                       colour = "[element:threat.plain|ramp:threat]" }
            row    = { col = stocks gap = 1 hit = none
                icon = { name = "icon_energy" draw = own }   icon = { name = "icon_metal" draw = own }
                icon = { name = "icon_raremet" draw = own }  icon = { name = "icon_oil" draw = own }
                icon = { name = "icon_supplies" draw = own } icon = { name = "icon_fuel" draw = own }
                icon = { name = "icon_money" draw = own }
            }
        }
    }

    style = {
        name = "row_strip"
        layers = {
            warm  = { kind = fill colour = "#00000000" }
            under = { kind = line side = bottom colour = "#FFFFFF09" }
            mark  = { kind = bar side = left width = 2 inset = 2 colour = "#00000000" }
        }
        hover  = { warm = { colour = "#29120F73" } mark = { colour = @colour.lit } }
        chosen = { warm = { colour = "#2B110EBF" } mark = { colour = @colour.lit width = 3 } }
        transition = @motion.state
    }

The row is lit under the pointer because its button fills it and the row's style follows that button's states
(`states_of = "country_button"` on the grid, where it is not the first pressable child); it is `chosen` because the
diplomacy screen marks the chosen country's button so - a line in `CDiplomacyView`, in place of the scene comparing
each row's flag with a global.

**The diplomacy page** - its three columns and six sections, the triangle left where the engine draws it:

    window = {
        name = "country_diplomacy"
        style = page
        place = { left = "screen.left - @size.edge" right = "minimap.left" top = host.top bottom = "screen.bottom + @size.edge" }
        enter = { kind = drop from = top as = @motion.drop then = { sweep = rules } }
        leave = { kind = drop to = top time = 0.24 ease = in_cubic }
        tooltips = aside
        prepare = at_load
        omit = { ... }                         # the file's backgrounds and frames, by their names: the page draws its own
        column = {
            pad = { @size.margin @size.margin }  gap = @size.gap
            row = { block = header  height = 44  align = centre  gap = @size.gap
                text = { name = "headline_diplo" as = @text.page_title width = fill }
                button = { name = "mode_arrow_left" style = key_arrow }
                text = { name = "automation_setting" as = @text.label width = 150 align = centre }
                button = { name = "mode_arrow_right" style = key_arrow }
                button = { name = "close_button" style = key_close }
            }
            row = { height = fill  gap = @size.gap
                column = { width = @size.col_nations  gap = @size.gap
                    use = { template = section index = "01" title = "OPENHOI_DIP_NATIONS" height = fill
                        body = {
                            window = { name = "alignment" block = filters }       # the five list filters live in it
                            place = { name = "continent_offset" as = flow per_line = 3 gap = 6 item = chip }
                            grid = { columns = nations height = @size.row
                                button = { name = "sortby_name_button" col = name style = sort_head }
                                button = { name = "sortby_threat_button" col = threat style = sort_head }
                                use = { template = stock_sorts col = stocks }
                            }
                            list = { name = "country_listbox" columns = nations scroll = glide rail = rail height = fill }
                        }
                    }
                }
                column = { width = fill  least_width = @size.col_middle  gap = @size.gap
                    use = { template = section index = "02" title = "OPENHOI_DIP_ALIGNMENT" height = @size.triangle
                        body = { free = { block = triangle
                            place = { name = "faction_start" as = free item = faction_badge }
                        } }
                    }
                    use = { template = section index = "04" title = "OPENHOI_DIP_DECISIONS" height = fill
                        body = { list = { name = "decisions_listbox" scroll = glide rail = rail height = fill } }
                    }
                }
                column = { width = @size.col_nation  gap = @size.gap
                    use = { template = section index = "05" title = "OPENHOI_DIP_NATION" height = fill
                        head_more = { block = { name = BicePuppet } }             # bice/puppet.lua docks here
                        body = { window = { name = "country_info" height = fill } }
                    }
                    use = { template = section index = "06" title = "OPENHOI_DIP_ACTIONS" height = @size.actions
                        head_more = {
                            text = { name = "trade_automate_checkbox_label" as = @text.label }
                            checkbox = { name = "trade_automate_checkbox" style = switch }
                        }
                        body = { list = { name = "diploaction_list" scroll = glide rail = rail height = fill } }
                    }
                }
            }
        }
    }

    patch = {
        window = "country_diplomacy"
        when = { screen_narrower = 1700 }
        set = { node = "country_info" least_width = 420 }
        hide = { stock_sorts }
    }

Nothing in it is a number of the look: `compact` is this page with other `size` tokens, and where it should differ in
structure a patch says how. The dossier (`country_info`), the factions' boxes (`faction_box_window`) and the rows are
each their own `window`, a dozen lines or so apiece. What a scene worked out by arithmetic in `_lay_page` - the
columns, the list's height to the foot, the sort heads over the rows' columns - is layout's.

**The leader window**, with its search:

    window = {
        name = "leader_selection_panel"
        style = card
        place = { left = "window:unitpanel.right + @size.gap" top = "topbar.bottom + @size.gap" width = @size.leader_card }
        enter = { kind = rise time = 0.2 }  leave = { kind = fade time = 0.15 }
        tilt = with_hud
        column = { pad = @size.pad  gap = @size.gap
            row = { block = chosen  gap = @size.gap
                icon = { name = "selected_photo" draw = own width = 64 height = 84 fit = cover material = print }
                column = { width = fill gap = 4
                    text = { name = "selected_leader_name" as = @text.name fit = wrap lines = 2 }
                    row = { gap = @size.gap
                        text = { name = "selected_leader_skill" as = @text.figure }
                        icon = { name = "selected_leader_rank" draw = own }
                    }
                    box = { name = "selected_leader_traits" from = left height = 32 }
                }
                column = { gap = 4
                    button = { name = "promote" style = key }
                    button = { name = "demote" style = key }
                }
            }
            use = { template = leader_sorts }
            window = { name = "openhoi_leader_search" shown = "[fact.leader_search_open]" }
            list = { name = "leaderlist" scroll = glide rail = rail height = fill least_height = 240 }
            use = { template = leader_foot }
        }
    }

    window = {
        name = "openhoi_leader_search"
        row = { style = recess  height = @size.row  gap = @size.gap  align = centre  pad = { 0 @size.pad }
            edit = { name = "search_text" as = @text.body width = fill draw = face }
            checkbox = { name = "search_names" style = chip }
            checkbox = { name = "search_traits" style = chip }
        }
    }

The search's behaviour is the engine's own here (`Interface/Screens/CLeaderSearch`): the declaration needs no Lua.
A row (`leader_entry_land`) is declared as the nation's row above is.

### 11.7 What stands on the map: a battle's marker

The battle markers are a kind of their own (section 24). They are no window of the files: the engine makes one for each battle
and stands it over the battle's province (`openhoi_battle_marker`; `combatview.md`, section 8).

    marker = {
        name = "openhoi_battle_marker"
        reach = 30                                    # how far from its place a click on the map is a click on the battle, in units
        enter = { scale = { from = 0.6 to = 1 time = 0.35 ease = out_cubic } }
        free = { width = 92  height = 34
            picture = { style = way at = { 12 -17 } size = { 68 68 } turn = "[data.turn]" }
            row = { style = marker_card  at = { 0 0 } size = { 92 34 } gap = 4  align = centre  when = { data = "bad" style = marker_alarm }
                picture = { file = "[data.attacker_flag]" width = 24 height = 16 }
                meter   = { value = "[data.share]" form = bar width = 30 height = 3 colours = { @colour.good @colour.bad } }
                picture = { file = "[data.defender_flag]" width = 24 height = 16 }
            }
        }
    }

- A `marker`'s content is a tree as a window's is, made once and instantiated for each thing marked; its `data` (13.3) is
  what the engine hands for that one as it collects the hours, never read by the mod. **For a battle**: `attacker` and `defender`,
  the two sides' tags, `attacker_flag` and `defender_flag`, their flags' files; `share`, the attacker's, nought to one, `ours`, the player's own side's, and `percent`, the
  number written; which of `good`, `even` and `bad` it goes for the player, and `defends`, whether he does - only a battle he has a part
  in has a marker -; and `turn`, the way of the attack in degrees clockwise from north. A name it is not handed is reported at load.
- **The engine places it** with its middle on the place, or `offset` from it, as large on the screen at any zoom, after the camera has moved
  in the frame. What stands on the map is a node and no control: Godot snaps a control to whole units of its parent's, the map's,
  each many of the screen's pixels close in, which had the scene's markers step. A marker has no `place`; `reach`, `offset`, `enter` and
  `leave` are its own keys. It comes once: brought back into the view with the map, it is there. Out of the view it is hidden and costs nothing.
- **A battle of the player's allies** is a marker of its own, `openhoi_allied_battle_marker`; declaring it is what gives such battles a marker
  (`combatview.md`, section 8). Its `data` is `attacker`, `defender`, `attacker_flag`, `defender_flag`, and `known`: whether the player can tell who
  is winning; only then do `share`, `ours` - his friend's side's - and `percent` say it, being a half and nothing otherwise, and only then is one of `good`, `even`, `bad` so. Two keys are its alone: `most`, how many are shown at
  once, and `fades = { 300 400 }`, the camera's heights over which they are gone as it rises. `reach` is how far from its place it is pointed at.
- **`lift` and `lifts`** (2026-12-25): from far off a small battle lies under its own marker, so a marker may stand `lift = 16` units over its place from
  the camera's second height of `lifts = { 190 330 }` up, none below the first, eased between: close by it would lie on the counter over it. It is
  pressed and pointed at where it is drawn.
- **`views`** (2026-12-25, the user: "I'm not sold on these huge battle bubbles. They looked good when very zoomed in, not so much when zoomed out. We need like 2 views
  based on zoom"; the capability `marker_views`): a second view, small, from far off. Without it a marker is as it always was.

      marker = {
          name = "openhoi_battle_marker"
          views = { opens = 115 closes = 130 size = { 20 20 } grip = 3 as = @motion.marker_view }
          free = { width = 92  height = 34
              spacer = { style = battle_plate at = { 0 0 } size = { 92 34 }  far = { size = { 14 14 } } }          # narrowed about its middle
              label  = { text = "[data.percent]%" at = { 22 3 } size = { 48 22 }  seen_from = near }               # gone in the far one
              meter  = { form = ring value = "[data.ours]" at = { 36 7 } size = { 20 20 }  seen_from = far }        # there in the far one alone
          }
      }

  - **What the marker is laid out as is the near view**; a part says what is otherwise in the far one: `far = { at = { x y } size = { w h } opacity = n }`, each where it
    differs, `at` from the upper left corner of what holds it and its middle where it is without it, and `seen_from = near` or `far` for a part seen in the one alone.
    **A plate - a `spacer` whose style draws fills, lines, shadows, glows and bars - is narrowed**, each side so much nearer its middle, its corners' cuts and its lines as wide
    as they are; anything else is scaled, by the lesser of the two ratios. `size` in `views` is the far view's own box, in the middle of the marker's: what is pressed there, and the room it takes.
  - **It opens as the camera comes down under the height `opens`, and closes as it rises over `closes`**; between the two it stays as it is, so that it never goes to and fro at
    one height. The way is `time` through `ease`, 0.22 seconds in and out by a cube where not said, or a `motion` token's, by the theme's pace; **turned in the middle it goes back from
    where it stands**. What is seen from close by has gone before what is seen from far off comes, but for a moment both are faint. One out of the view, or made, is at once as the height has it.
  - **The pointer on a small one opens it**, over its neighbours, once it has been there for `wait` (0.08 seconds: nothing opens under a pointer swept over the map), and it closes
    as the pointer leaves it. An opened one takes the pointer on the small one's place and wherever it lies over no counter: a counter under it keeps its clicks.
  - **It is pressed on what is drawn**: its box as it is now, and `grip` past it (3 units), not a circle of `reach`, which such a marker does not ask.
  - **Nothing is laid out, painted or made as it goes.** Each part with a far view stands in a group of the renderer's, whose transform, alpha and visibility are set, and a plate's
    items are moved in by their vertex shader (`UiSqueeze.gdshader`, and the shadow's own); at either end nothing is done at all (`CUiFarView`, `CMarkerViews`, tested; `CUiCanvasPainter.Open`).
  - A `far` or a `seen_from` in a window, or in a marker without `views`, is reported and does nothing; so is a `closes` under its `opens`.
- **`turn` may be bound** on any node, and is of what is drawn and pressed alike.
- A marker takes a press only where it holds a `key`; the map is clicked through the rest of it, and a click within `reach` of
  the place is the engine's own: the battle's window.
- The kind is registered like a node kind, with the names of what may be marked (`openhoi_battle_marker` the first);
  another thing on the map - a port's sign, a plan's label - is section 21's procedure, not a new mechanism.

### 11.8 A deck of windows

The cards of a deck are windows of their own, made by their screens one for each event or message, of several types and
in several places of the interface. So a deck is no container (the first draft had it one, of children): **it is a key
of a window, and every declared window up that names the deck is a card of it.**

    deck = { name = "events" shown = 3 step = 28 narrow = 9 shade = 0.18
             move = { approach = 9 } raise = card_raised back = card_back }

- **Its order is the order the windows are drawn in**, which the engine gives them as it raises windows; the last drawn
  is the top card. It stands in its own `place`, the others behind it: each `step` higher and `narrow` further in at
  either side than the one over it and `shade` darker, as high as the top card so that its foot is hidden. Of those
  under it `shown` are seen; a deeper one is not drawn and takes no pointer. The strips' room is kept over the top card,
  inside its `keep`.
- **A card knows where it is by facts the engine publishes under it**: `deck_place`, `top` or `under`; `deck_many`, `yes`
  where there are others; `deck_count`. So what an under card shows is an ordinary variant - `when = { fact = {
  deck_place = under } }` - and what the variant does not place is hidden and pressed by nothing.
- **The action `deck = front`** brings a card to the top, `deck = back` puts the top one at the back, by moving what its
  screen holds it in within the interface's own order.
- **`deck = out`** takes the top card out of the deck, to stand `aside` units beside it - on its right and its left in turn,
  where there is room - moved by itself, answered as ever, its fact `deck_place` now `out`; the next card opens in its place.
  **`deck = in`** puts it on top again. A card taken hold of comes over whatever other card it lies under. There
  `deck_count` and `deck_many` say what the deck still holds.
- `move` is how a card goes to a new place in it, `raise` plays as it becomes the top card, `back` before it is put at
  the back. A card that goes (`leave`) is no card from the moment it begins to: those under it close up behind it.
- **It is dragged as one**, by its top card's `grip`; where it was put is forgotten with its last card.

### 11.9 A window of the engine's own

What the engine draws by itself, where no `.gui` file has a window for it, a mod may declare by the engine's name for it: a
`window` like any other, as large as the screen, that holds none of the original's elements and is **told what it shows as
facts** (13.4). The names are the registry's [engine], each with its facts; one a mod does not declare is drawn as it was.

| window | is | facts |
| --- | --- | --- |
| `openhoi_loading` | the loading screen, over its slideshow's pictures and under the black it fades to (`frontendlook.md`, section 2) | `number`, the step's, two figures, `--` before the first; `line`, its words without the points they end in; `share`, of the load's lines passed, nought to one, and `percent`; `finished`, `yes` once the load is over; `picture`, how many have come |

**The loading screen is up before anything of the install is read**: the `.ui` files are read for it by themselves, on a
thread of their own from the program's start, beside the load (`CUiEarly`), and its window is made as they are - a moment
after the first screen of a run is up, at once on every later one. So what it is drawn with is **the theme's own**: typefaces and pictures by their files, never
a sprite or a font of the `.gfx` files, and words as they are written, no key of the localisation, which is read under it.
What is wrong with the files is said once, by the game's own reading of them.

## 12. Templates, blocks and patches

### 12.1 A template

A template is a piece of tree with a name, parameters and holes:

    template = {
        name = "section"
        params = { index title }
        column = {
            style = well
            row = {
                height = @size.head  pad = { 0 12 }  gap = 12  align = centre
                label = { text = "$index$" as = @text.index }
                label = { text = "$title$" as = @text.title fit = shrink least = 14 width = fill }
                block = { name = head_more }
            }
            rule = { style = head_rule sweep = yes }
            block = { name = body }
        }
    }

    use = { template = section index = "01" title = "OPENHOI_DIP_NATIONS"
        body = { list = { name = "country_listbox" scroll = glide rail = rail height = fill } }
    }

- `params` lists the template's parameters; `$name$` in any value of the template is replaced by what the `use`
  gives, and in a key inside a block too - the name of a fact: `when = { fact = { $of$ = on } }`. One not given is reported, unless the template gives a default, in a block beside them (`params = { index title }  defaults = { note = "" }`).
- **`block = { name = ... }`** is a hole. A `use` fills it with a block of that name; unfilled, it holds what the
  template wrote inside it (its default), or nothing.
- A template may `use` templates; one that reaches itself is reported and cut.
- Templates are instantiated at load into the window's tree. There is no cost of a template while the game runs, and
  no limit on how many use one.

This is the scenes' `_section(r, index, title)` - and where that function is pasted into 187 scenes, a template
is one definition.

### 12.2 A patch

    patch = {
        window = "country_info"
        when = { density = compact }
        replace = { block = figures
            grid = { columns = 3 gap = @size.gap
                use = { template = figure label = "label_relation" value = "label_relation_value" }
                use = { template = figure label = "label_threat_us" value = "label_threat_us_value" }
                use = { template = figure label = "label_neutrality" value = "label_neutrality_value" }
            }
        }
        set = { node = "diplostatus_list" row_height = @size.row }
        hide = { faction_blurb }
    }

- `window` or `template` names what is patched. `when` (section 13) says under what; without it, always - how a
  submod adjusts a window.
- Four things a patch may do, and no others: **`replace`** a named block with a new one; **`add`** nodes to a named
  block without restating it - `add = { block = actions at = end ... }`, `at` being `start`, `end`, `before =
  "<node>"` or `after = "<node>"`; **`set`** keys on a named node; **`hide`** named nodes. A patch naming a block or a
  node that is not there is reported.
- **`add` is what a submod should reach for.** With `replace` alone a submod that puts one more key in a row restates
  the row, and two submods that each add one both replace it and one loses - the later Paradox games' whole-file
  replacement and its hand-merged compatibility patches, in small. Two `add`s to one block both apply, in the order
  of the layers.
- For a block to be replaceable it must be named: any container may carry `block = <name>` as a key of its own, as
  well as being a template's hole.
- Patches apply in the order of section 6; among one layer's, in the order read. Two that replace one block under
  conditions that may hold together are reported by the check.

## 13. What a window may show: states, conditions, sources, actions

### 13.1 The engine writes; the window shows

**The path from the game to a declared window is the one that exists.** A screen's class in `src/Screens` reads the
game where the interface may, asks `OpenHOI3.Interface` what each figure says, and writes it into the elements it
found by name: a text, a frame, a greying, a tick, a flag's country, a bar's fill, a list's rows. Nothing new reads
the game. A declared window differs in one thing: **the element tells its surface it changed** (a text other than the
one it had, another frame, shown or hidden), and the surface lays out or paints again exactly what depends on it.
Pushed, not polled: what a scene found out by asking `StateOf` every frame, a declared window is told once.

**When a window shows a change: no later than now, and for most of it a frame sooner than a scene does.** Asked by the
user: does "no binding to the game" mean the interface lags behind the game? It does not. The path, step by step
(`tick.md`, section 2):

1. The hour due runs on the worker, beside the frames. Nothing reads the game meanwhile - today, and here.
2. At the start of the first frame after it is done the hour is **collected**: what it told is told on the main
   thread, in order (`CSimulation.Collect`, `OnMain`).
3. **In that same frame** the HUD and the screens are processed: each screen reads the game and writes its elements,
   exactly as it does today and by the same code.
4. Each element that changed tells its surface, which is marked. **Before that frame is drawn**, every marked surface
   lays out and paints again (`CUiAnimator`, processed after the screens - a rule of the build, tested: a surface must
   never be resolved before the screens of its frame have written).
5. The frame is drawn with the new figures.

So a figure is on screen in the frame its hour is collected in - the frame the original's HUD and this engine's
`.gui` windows show it in. A scene shows it a frame later at best: its script asks `StateOf` in its own `_process` and
redraws from that, and whether it runs before or after the screen that wrote is not ordered. Paused, a click's effect
is on screen in the frame the command is done in, as now.

**Where something is shown later than it is known, and each is a choice, not a lag of the path**:

- **A transition or a `change`** (14.1): a colour eased, a figure rolled, a row sliding. The element holds the new
  value at once; the eye is led to it over a fraction of a second. Without a `transition` or a `change` it is
  immediate.
- **A native page's own data** (17.1) is gathered every two seconds, a quarter of a second after an order of the
  page's, and at once after `OpenHOI3.Refresh()` - exactly as a native page's is today (`nativepages.md`). BlackICE's
  own pages are as fresh as they are now, no fresher.
- **While an hour runs** the interface shows what it last showed, for at most that hour's running - today's rule and
  the original's hour a frame. A general binding would not show more: it would read the game as the worker changes it.

No case is known where a declared window shows the game later than the current HUD and screens do.

### 13.2 Conditions

`when = { ... }` holds conditions, all of which must hold. It may stand on any node (the node is there only while it
holds), in a style (a block of keys that apply while it holds: `when = { frame = 2 body = { colour = ... } }`), and on
a patch. The conditions [engine]:

| condition | holds when |
| --- | --- |
| `density = <name>`, `theme = <name>` | that one is chosen; a theme's children count as it |
| `screen_narrower = <length>`, `screen_wider = <length>` | the canvas is |
| `season = { from = { 12 1 } to = { 1 6 } }` | today, by the player's own clock, is from the one day of the year to the other, a month and a day each, both counted, past the year's end where the second is the earlier |
| `state = <state>` | the node is in that state; with `of = "<element>"`, that element is |
| `frame = <n>`, `frame = { <n> <n> }` | the element (or `of`) shows that frame, from one, or one of those |
| `rows = <n>`, `rows_over = <n>` | a list has that many |
| `shows = "<element>"` | the window has that element and its screen shows it, whether or not the variant on screen places it |
| `fact = { <name> = <value> }` | a fact is that (13.4); `none` where nobody has published it, or it was taken back |
| `data = "<path>"` | a page's data has something there that is not false, empty or nought (13.3); the path may hold bindings, `"puppets.[fact.chosen_country]"` |
| `screen_open = <name>`, `page_open = "<page>"` | that country screen is open - `any`, whichever it is -, or that native page's window is up |
| `not = { ... }` | none of those inside hold |

`density`, `theme`, `season` and the screen's width are resolved as the tree is built or the choice changes; the rest are
watched and cost nothing until what they watch changes. The diplomacy screen's faction badge standing upright at the
triangle's side where its picture's frame says Comintern or Axis is `when = { of = "faction_symbol_button" frame = 1
from = upper_left at = { 0 20 } }`, and its parts' places with it; its name down it is `|letters` (13.3). Nothing is
turned, so what is pressed and what is read stay upright.

### 13.3 Sources and bindings

A quoted text may hold **bindings** in square brackets, each naming a source of the registry [engine] and a path:

| source | gives | example |
| --- | --- | --- |
| `element` | what the engine wrote into a named element of this window: `text` (its words, escapes kept), `plain` (escapes taken out), `value` (a fill or a scroll, nought to one), `frame`, `rows`, `country` (a tag), `colour` (an icon's tint, a bar's own colour, or the theme's `code_X` of the first escape in a text, `#RRGGBB`; nothing while it is hidden) | `"[element:label_threat_us_value.plain]"` |
| `data` | what the window's page gathered: the table its `Collect` (or `Show`) answered (section 17); a list's entries counted from one, as its Lua counts | `"[data.focus.days]"` |
| `item` | inside an `each`, the row at hand | `"[item.name]"` |
| `fact` | a fact a screen or a controller published | `"[fact.chosen_country]"` |
| `loc` | the mod's words for a key built from other bindings | `"[loc:OPENHOI_FOCUS_[item.key]]"` |
| `setting` | the player's interface settings: `theme`, `density`, `scale` | |

A binding may be the whole of a key's value wherever the schema says "bindable": a `meter`'s `value`, a `picture`'s
`frame` or `sprite`, a `tint`. A path that leads nowhere shows as nothing and is reported once.

**Formats** follow a bar: `"[data.balance|signed]"`, `"[data.share|percent]"`, `"[item.days|whole]"`,
`"[element:name.plain|upper]"`. A **ramp** turns a number into a colour: `colour = "[element:threat.plain|ramp:threat]"`
with `ramp = { name = threat at = { 0 @colour.dim } at = { 1 @colour.warn } at = { 60 @colour.bad } }` in a theme -
the nations' threat figure, which the scene coloured in code. **`range:<least>:<most>`** gives a figure's share of the way
between two, held to nought and one, which is what a `meter` takes: `value =
"[element:label_relation_value.plain|range:-200:200]"`. **`letters`** sets a text's letters one under another. **`sentence`** gives a caption whose every word has a capital the capitals of a sentence, abbreviations left as they are. **`tidy`** makes one gap of several spaces and leaves none before a full stop or a comma, whatever colours
change between: a sentence the game puts together of parts. **`word:<n>`** is one of its words, counted from one, its colours taken out: a date's day in a column of its own. **`before:<sign>`** and **`from:<sign>`** are
a text's parts by the first of a sign in it - `before:(` a stock without the day's change in brackets, `from:(` the change alone, nothing where it has none. **`after:<sign>`** is
what stands past it, **`trim:<signs>`** the text without those at its end, **`first:<n>`** its first letters, **`places:<n>`** a figure with so many places, and
**`change`** the figure in its brackets with a minus where it has no sign, as the game writes a stock's loss by its colour alone. **`mix:<colour>:<share>`** mixes so much of a theme's colour into a colour bound:
`"[element:legend_color.colour|mix:white:0.45]"`. **`lift:<colour>:<least>`** mixes a colour darker than `least` (0.16 where not given, of
Rec. 709's lightness) towards a theme's, as far as it is under it, so that a black party shows on a black well; a colour's formats follow one another
(`|lift:unseen:0.16|mix:white:0.35`). Formats are
registered kinds; they never read the game.

**`each`** repeats a container's content for every entry of a list in `data`:

    flow = { each = "data.focuses" key = "item.key" gap = @size.gap
        use = { template = focus_tile }
    }

`key` names what tells one entry from another, so that when the data changes the entries that stayed keep their nodes
and their states, new ones are made and gone ones go. Without it, by position. **The tree is made with the entries in it**
(`CUiTreeBuilder.Repeat`): `item` is written out as the entry's own path in the data - `[data.rows.3.name]` -, `[item.at]` as its place
from one, `[item]` where the list is of words; a `when`'s `data = "item.on"` and an inner `each = "item.tiers"` likewise, and a
template used inside an entry takes `item` in its parameters and in its own tree. So nothing after the tree knows of it, and
the tree is made again only as a list's entries or their keys change, not as what they say does. The path may hold a fact,
`each = "data.topics.[fact.topic].body"`. **A name inside an entry is that entry's own**: a `states_of` finds the part of its own row.
`samples` says how many entries the check makes, which has no data. An `each` is for the mod's own data;
the original's lists are `list` elements the screens fill.

### 13.4 Facts

A fact is a named value of the interface's own, never the game's: which country a screen's dossier shows, which
filter was pressed last, whether the technology screen's home is up. The scenes kept 58 of them on the engine as
globals. Here a fact belongs to **the screen it is published under** and dies with it:

- a screen's code publishes what it already knows (`CCountryView.ChosenCountry` becomes the fact `chosen_country` of
  the diplomacy and the intelligence screens) - a line in the screen, and a row in the reference;
- a controller publishes its own (`ui.SetFact("market", key)`);
- an action publishes one (`press = { set = { tab = goals } }`), which is all a set of tabs needs: three keys set a
  fact, three blocks have `when = { fact = { tab = goals } }`.

Most of the 58 need no fact at all here: they said where a column or a page stood, and one layout over one tree knows.

### 13.5 Actions

A `key`'s `press`, and any node's `on_press`, is one of the registry's actions [engine]:

| action | does |
| --- | --- |
| `press = "<element>"` | presses an element of the engine's, as a click of it (a veil pressing Cancel; a whole card pressing its row's button); `"<window>/<element>"` one of a window beside this one, both put in another: the plans' prompt for a text is left by `tools/select` |
| `open_screen = <name>`, `toggle_screen = <name>` | a country screen, by the names a page's `host` takes (`nativepages.md`) |
| `toggle_page = "<page>"` | a native page's window |
| `set = { <fact> = <value> }` | publishes a fact |
| `act = "<action>"` with `value = "<text or binding>"` | asks the window's page to act: its `Act(action, value, player)` [lua] |
| `call = "<handler>"` | calls the controller's handler of that name [lua] |
| `close = yes` | shuts the window, as its own close does: by its screen, where that says how (`CGuiWindow.CloseAsked`: the order of battle, the lists of better types, the filter of traits, whose files have no such key), else by its own way out |
| `sound = @sound.x` | plays it |
| `deck = front`, `back`, `out`, `in` | puts the window at the front of its deck or at its back, takes it out to stand beside it, or puts it in again (11.8) |

Several may stand in one `press = { ... }` block and run in the order written. One that would read the game
(`press`, `open_screen`, `toggle_screen`, `toggle_page`, `act`) is kept while the interface is held and done as it is
let go, in its order, as a scene's is today (`CGuiWindow.HoldScenes`' kept calls).

## 14. Motion

Three kinds of motion, none of them a script's:

1. **A state's transition** - section 9.3.
2. **A window's coming and going.** `enter`, `leave` and `change` each take an animation or a list of them:

       enter = { kind = drop from = top time = 0.24 ease = out_cubic then = { sweep = rules } }
       leave = { kind = drop to = top time = 0.24 ease = in_cubic }

   The window itself moves, live and still drawing: **no picture of the screen is taken**, the user's rule for the
   scenes kept. As a window is hidden the engine holds it up for its `leave`'s length, taking no mouse and
   answering no shortcut, then puts it
   away - what `openhoi_going` and `GoInPlace` do today, with the length read from the declaration. Shown again while
   it goes, it comes back from where it stands. `change` plays where a screen shows other things in a window that
   stays up (`CGuiWindow.PlayChange`).
3. **A node's own animation**: `animate = { ... }` on any node, started by `on` (`shown`, `hidden`, a state's name, a
   fact's: each time that fact is published with another value) and optionally looping.

The kinds [engine], each with `time`, `ease` and `delay`, or `as = @motion.<name>` for a theme's time and ease:

| kind | |
| --- | --- |
| `fade` | opacity, `from` and `to`; on a node's own, with `layer`, that layer's alpha |
| `slide`, `drop`, `rise` | moved from or to an offset or an edge (`from = top`: from wholly past the upper edge of its place); a figure is so many units, a length as any other (a token, a sum), across for a `slide` and down for the others, **the other way below nought**: `slide = { from = -60 }` comes from sixty at its left |
| `scale` | about its middle or a named point |
| `turn` | degrees |
| `lean` | a `lean` group's own: degrees leant further, `from` and `to` |
| `reveal` | uncovered `from` one side, or from the `strip` its deck last showed of it (an event's card opening out of it), what is uncovered under a `colour` that thins as it ends |
| `sweep` | every `rule` with `sweep = yes` drawn out |
| `stagger` | the window's children one after another, each with an animation given (`step`, `each = { ... }`) |
| `pulse` | on a node's own: its opacity, or a `layer`'s, from one figure to another and back each `time`, without end (PAUSED; an urgent offer's glow). **Run by the renderer's own group, whose alpha alone is set: nothing is drawn again for it and nothing made**, so a light that swells is not a cost at rest |
| `flash` | a colour laid over and let go; on a node's own, over its words |
| `shade` | darkened, by how much `from` and `to` |
| `shut` | closed onto a line across it - squeezed about the level of `about`, a node's name or a state (the option `chosen`) - the line, `width` high in `colour` with a `glow` of `light` round it, drawn as high however far the window is squeezed |
| `sequence`, `together` | others, one after another or at once |

**A figure or a text that changes** has a fourth kind of its own, 14.1.

**`each_row`**, a time beside a row's window's `enter`: it begins so much later for each row over it in its list, a dozen at most.

An animation's `sound`, at a `volume` where it is a file of the mod's, plays as it begins. **A node's `animate`** is started
by `on = shown` - the node come to be there, its window opened or a variant that has it - by a state it comes into, or by a
fact (13.4) as it **changes**; what a window's `facts` begin with is no change, and plays and sounds nothing (found 2026-12-25: `leaving = no`
played the main menu's and the lobby's going, and Play's thunder, as each was made behind the first loading screen). At its
end the node is as it is declared. **What stands in it goes with it**, moved and faded: the parts painted there and the elements,
drawn by their own pictures or not, and where they are pressed. **A `sweep` that names no layer** fills the node's own meter, draws out its
rule, or runs its number up from nought in the form it is written: the end screen's points and their bars, a column after another by `delay`. There `sweep = { layer = <name> }` draws a line of its style out: an option's line
filling for the second it cannot be pressed.

**`stay = yes`** on a node's own: what it ended at stays until another of the node's plays - a slab that has gone is gone. **`on = shown` plays each time the window is opened**, and goes on
through a switch of look, which is no opening. **`back = yes`** makes a node's own go both ways: played out while what it is `on` holds - a fact that is `yes`, a state the node is in - and
**back as that holds no longer, turned round from where it stands** (`CUiToAndFro`, `CUiHeldPlay`, tested), by the same curve run backwards. It is added to whatever else the node plays, so neither cuts the other off. A node that is out, or on
its way, is reached by neither the pointer nor the keyboard, makes no sound for them and does not play its `shown`; hidden or first seen, it is at once where the fact has it. The main menu's bar on its way to the lobby. In a `sequence`, a layer's alpha is the last begun part's: a flash that flickers.

A named `animation = { name = seal ... }` at the top level is used by name. **Everything that moves runs by the clock
on the wall and is not held with the interface** (as `CWindowMotion.Unheld`): a motion reads nothing of the game.
**The eases are the standard set, taken whole and once** [engine], so that no one ease ever needs a registry entry
of its own: `linear`; the ten families usually called Penner's - `sine`, `quad`, `cubic`, `quart`, `quint`, `expo`,
`circ`, `back`, `elastic`, `bounce` - each as `in_<family>`, `out_<family>` and `in_out_<family>`;
`cubic_bezier = { x1 y1 x2 y2 }`, CSS's and the later Paradox GUI's same four numbers; `steps = <n>`; and, outside
time, `{ approach = <rate> }` (9.3). Each is a pure function of a line or two in `CUiMotion`, tested by its values
at given times, by its definition in the CSS easing specification where that has one.

*For the mod*: a published scale of durations and curves (Material's sixteen durations from 50 to 1000 ms and its
handful of curves) is a tested place to start `motion` tokens from, in place of figures chosen one at a time.

**Less motion** is a player's wish some have: every time nought, flashes kept, nothing sliding. It is an axis of the
same kind as larger text (section 8.3) and is listed with it as later (section 24): `motion` tokens overridden by a
context, no new machinery. *Also later, by section 21*: a switch of density moving each node from its old rectangle
to its new one where section 18 cross-fades - cheap, because every rectangle is kept.

**The original's `window_motion`** (`frontendlook.md`, section 8) is not applied to a declared window; one given both
is reported. It remains for `.gui` windows.

### 14.1 A value that changes

Asked for by the user, of the top bar's figures that roll to their new value in BlackICE's scenes: "I hope the new
engine will be able to hook animation like the one for numbers in the topbar." It is a declared capability of every
element that shows a text or a share, not a widget of the top bar's: **`change`** is a key of `text`, `button`,
`label`, `meter` and an `icon` drawn as a meter, and of a style, so a theme gives every figure of a kind one manner.

    change = { kind = roll as = @motion.figure stagger = 0.045 from = right
               up = { flash = @colour.figure_up } down = { flash = @colour.figure_down } }

**How the engine knows the old value and the new** [engine]. Nothing new is asked of a screen. The element is written
by its screen as ever; where what it is written differs from what it held, the element hands its surface **both
texts** - it kept the old one - and `Interface/Ui/CUiValueChange` works out the rest, with no engine and no game:

- **The text is split into characters, each with the colour its escapes give it** (`interface.md`, section 6); a flag
  or a sign in the line is one character. The split is kept for the new text, so a figure is parsed once a change.
- **Its number, where it is one**: the first number in the text with the escapes passed over - a sign, digits, the
  separators and the decimal mark as the text has them - times a thousand or a million where a `k`, `K` or `M`
  follows it (the game's own short forms). That gives the **direction**: `up` where the new number is larger, `down`
  where smaller, `same` where equal or where either text has no number. A text with several figures (`120/135`) is
  directed by its first; `number = <n>` names another, counted from one.
- **Its format is never touched**: units, separators, signs, a percent, the colour escapes and what stands around the
  number are the screen's words and are shown as written. A `count` (below) writes the figures between in the *new*
  text's own form - its decimals, its separator, its sign's place, its suffix - and ends on the screen's text, to the
  character.
- A `meter`'s old and new value are its shares: with `kind = count` it runs through those between.
- **A part's words bound to a fact or the page's data** change as an element's do, and play the same `change`.

**The kinds** [engine], each with `time`, `ease`, `delay`, or `as = @motion.<name>`:

| kind | shows a change as |
| --- | --- |
| `none` | at once |
| `roll` | each character that changed rolls over as a counter's wheel - the old one out, the new one in, upwards for `up` and downwards for `down` - one after another by `stagger`, `from` the `right` or the `left`; characters that did not change stand still; each goes six tenths of a line, the old fading as the new comes, and with `light` the new one is lit towards that colour as it lands, whatever colour its text gives it. BlackICE's top bar: 0.28 s, 0.045 s apart, from the right, eased out |
| `count` | a number runs from the old to the new through the figures between, for `time`; a text with no number changes at once |
| `fade` | the old words fade out as the new fade in, in place |
| `slide` | the old words leave and the new arrive, `from` a side, `by` a share of a line down or of the words across (all of it), the one `fading` out and the other in where asked |
| `type` | the new words typed in, `rate` letters a second, a block of `cursor` standing after the last while they come; then `wait` (`"..."`) ticks after them, a letter at a time, `wait_rate` a second and over again, until others come |
| `pulse` | the words, or the node with `of = node`, grow by `scale` and settle |
| `lift` | the node rises by `by` units and settles |
| `flash` | the words' colour, or with `of = <layer>` a layer's, goes to `colour` and back to its own - alpha with it |
| `sequence`, `together` | several of these |

**Figures are tabular** wherever a `roll` or a `count` stands (`figures = tabular`, 9.4, the default there): every
digit has the widest digit's advance. Without it a `count` through 1 and 8 would twitch the width of its text and of
whatever fits round it, and a `roll` could not stack the old and the new character in one cell. The check then knows
a figure's width from its count of digits. *Later, by section 21*: for a large change, running straight to near the
end and easing only the last stretch, as web counters do.

**By direction.** `up = { ... }`, `down = { ... }` and `same = { ... }` blocks inside a `change` add to it or change
its keys for that direction: a green flash as a stock grows and a red as it falls, a roll with no flash where the
words changed and the number did not. Colours are tokens and carry alpha; times are motion tokens.

**By the engine's clock, never the game's.** A change runs by the clock on the wall, in the one animator, which the
hold of the interface does not stop (section 19): at the top speed, where the hours run back to back and the HUD is
processed one frame in several, a roll still takes its 0.28 s. That is the scenes' lesson - the figures' roll
crawled at speed 5 until scenes were run outside the hold - made a property of the engine and not of each window.

**Where values change faster than the animation.** At the top speed a figure may change every frame or two. The rule:

- **The new value always wins, at once**: the element holds it, and anything that reads the element - a tooltip, a
  controller, a `when` - sees it, however far the animation has got.
- **A change that arrives during a change restarts from what is on screen**, not from the old value's start: a `roll`
  keeps the characters already landed and rolls the rest to the newest; a `count` goes on from the figure showing; a
  `flash` is lit again, not stacked.
- **`calm = <seconds>`** (0.5 where a theme gives none; a `number` token): a node whose changes come closer together
  than that stops playing them and shows each new value at once, with only its direction's `flash` held on, until it
  has stood unchanged for `calm`. So at the top speed the stocks tick over readably and are tinted by where they are
  going, and when the game is paused or slowed the next change rolls again. `calm = 0` plays every change.
- **Nothing is queued**: no animation is ever owed, so nothing is ever behind.

**The first value** a node is given, and one written while its window is hidden or coming in, is shown at once: a
window does not open with every figure rolling up from nought. `first = yes` has it play from nothing all the same: the loading screen's
line is typed in from the first.

**It costs nothing at rest.** A node is in the animator's list while its change plays and leaves it after; a figure
that did not change is one comparison of two texts in the frame its screen wrote it.

**The top bar's IC and manpower**, as the scenes have them (`ic_number`, `manpower_number` and their signs
`icon_ic_small`, `icon_manpower`, in `make_hud_scenes.py`'s wells), said once for every figure of the bar:

    style = {
        name = "figure"
        text = { as = @text.figure codes = theme fit = shrink least = 10 }
        change = { kind = roll as = @motion.figure stagger = 0.045 from = right calm = @number.figure_calm
                   up   = { together = { flash = { colour = @colour.figure_up time = 0.4 }
                                         lift = { of = node by = 1.5 as = @motion.quick } } }
                   down = { flash = { colour = @colour.figure_down time = 0.4 } } }
    }

    row = { style = stock_well  gap = 6  align = centre
        icon = { name = "icon_ic_small" draw = own }
        text = { name = "ic_number" style = figure width = fill }
    }
    row = { style = stock_well  gap = 6  align = centre
        icon = { name = "icon_manpower" draw = own }
        text = { name = "manpower_number" style = figure width = fill number = 1 }
    }

with, in the theme, `motion = { figure = { time = 0.28 ease = out_cubic } }`, `colour = { figure_up = "#85C775CC"
figure_down = "#F55C47CC" }` and `number = { figure_calm = 0.5 }`. The top bar's screen (`CTopBarText`, `topbar.md`)
is unchanged: it writes the two texts as it does today.

**A new kind of change** - an odometer that carries, a shake, a trail of the old figure - is section 21's procedure
with these parts: an entry in `CUiChangeKinds` (its name, its keys' schema, its capability and version) in
`Content/Ui`; an `IUiValueChange` in `Interface/Ui` - a pure function from the old and new characters, the direction
and the time since the change to what is drawn (each character's place, colour and alpha, or the text to show) and
whether it has ended; nothing in `src/` unless it needs a display-list command there is not; tests of its output at
given times, of a change arriving mid-way, and of `calm`; its row in the reference. The split of a text, the number,
the direction, the restart rule and `calm` are the engine's, shared by every kind, and a new kind writes none of them.

**Tested** (`tests/.../Interface/Ui`): the number and the direction of the screens' real forms of figure, with
escapes, separators, signs, `k` and `M`, written as fixtures in the files' syntax; each kind's output at given times;
the restart and `calm`; a `count` ending on the screen's text to the character.

## 15. Effects, materials and groups

The "crazy stuff". All of it is the engine's, registered, declared and tuned from data; a mod writes a shader of its
own only where no material of the engine's does.

### 15.1 Atmosphere

An `effect` part fills its rectangle with something that lives by itself, under or over what else is there:

| kind | from the scenes' | keys (each with `colour`, `amount`, `speed`, `seed` where they mean something) |
| --- | --- | --- |
| `embers` | the lobby's and the menu's | `rise`, `drift`, `size` |
| `searchlights` | the main menu's, worked out per pixel from each lamp | `lamps`, `sweep`, `width`, `behind` (a picture that holds the beams back) |
| `flak`, `tracers`, `horizon_flashes` | the main menu's sky: **built** | `rate` (so many a second), `size` or `reach` (how far tracers climb, how far a flash lights), `behind` (a picture as large as what the effect stands in, whose solid parts stand before it), `opens` (already going as it comes up) |
| `snow` | the main menu's, with its dates | `from`, `to` (days of the year) |
| `smoke` | the menu's | `scale` |
| `lightning` | what catches the front end's strikes (`CLightning`) | `gain` |
| `vignette`, `scanlines`, `grain` | plain overlays | |

**An effect is the engine's and may stay in the renderer's own language behind its declared keys.** It is not
promised as a `.shade` file: the searchlights (a second picture read blurred, the screen, added light, three beams
moved each frame) and the main menu's layers (three pictures, a blend and a screen read chosen by the look) want
more than a material's one function, and nothing of a mod's depends on how the engine writes them.

An effect stops when it is hidden, fades with its window (every one multiplies by what it is drawn through - the
scenes' lesson of the vertex tint is the engine's to keep, once), and draws nothing that shows the geometry it is
made of.

### 15.2 Materials

A material changes how a fill or a picture is drawn. By name, from the engine's [engine]:

| material | is | from the scenes' |
| --- | --- | --- |
| `brushed` | a dark metal with fine streaks across or down, darker to its foot, with a lip, a thickness and a hairline that follow the shape's cut outline (through `edge`, 15.4): `grain`, `streak`, `falloff`, `lip`, `hairline` | `hud_iron.gdshader`, `iron_slab.gdshader` |
| `tone` | a picture brought to one colour's range, its shape kept: `dark`, `light`, `lit` (the same under the pointer), `low`, `high` | `hud_tone.gdshader` |
| `print` | a photograph as an old print | `hud_print.gdshader` |
| `embolden` | a picture's light pixels spread | `tech_heads.gdshader` |
| `wave` | a flag waving | `hud_flag.gdshader` |
| `glass` | what is behind, blurred and darkened, within a picture's shape where one is given (`shape`, a picture parameter) | `Glass.gdshader` (the engine's own, already) |

**Each of these six is itself a file of the interface's shading language** (15.4), shipped with the engine, so the
language is exercised by the engine before any mod writes in it. Read against the shaders the look has now
(`blackice-art/research/scenes/SHADING-RESEARCH.md`: 23 distinct, of which 8 fit the first draft's subset unchanged,
11 with the additions since made to 15.4, and 4 are group effects or atmosphere and stay the engine's), the six pass. A mod's own material is declared once and used by
its name:

    material = {
        name = "bi_rust"
        shader = "interface/openhoi/ui/shaders/rust.shade"
        params = { amount = 0.35 tint = @colour.accent }
        fallback = @colour.key
    }

- `params` gives the shader's parameters their values: numbers, lengths and colours, tokens and expressions allowed,
  each checked against the type the shader declares. One the shader does not declare is reported; one it declares and
  the material does not give takes the shader's own default.
- **A parameter is a style value like any other.** Where a layer uses the material it may give parameters of its own
  (`body = { kind = fill material = bi_rust amount = 0.6 }`), a state may change them (`hover = { body = { amount =
  0.9 } }`), and a change is eased by the style's `transition` - colours with their alpha.
- **A picture is a parameter too** where the shader declares one (`param picture logo;`): the material's `params`
  gives it a sprite's name, `logo = GFX_bi_logo`.
- **Which parameters are a node's own.** One a layer or a state sets is set for each node; one only the material
  sets is the material's, set once for all its nodes. The first kind is counted against a budget (15.4), and a
  picture can only be the second kind.
- **A theme may have another in its place** (8.2): what a window names is what the material is for, not its shader.
- `fallback` is the colour the layer is filled with where the shader cannot be used: it failed its check, it needs a
  capability the engine lacks, or the renderer refused it. Magenta where none is given, and the cause reported once.
- A material laid on a picture layer shades the picture; on a fill, the shape.

### 15.3 Groups

A `group` draws its children together through one effect:

| effect | is |
| --- | --- |
| `tilt` | one plane turned and pushed by the map camera's motion (`CHudTilt.Forward`; the player's `interface_sway`, `gameoptions.md`) - the HUD's |
| `lean` | a plane leant back about an edge, in perspective, with its input passed through the same mapping - the lobby's slabs, the main menu's bar: `angle` (degrees, 0 to 85), `about` (`bottom`, `top`, `left`, `right`: the edge that stays) and `distance` (the eye's, from that edge), `dim` (how much darker the far edge is); with the map's camera at its full speed `sway_angle` more degrees and `sway` units against it. **Everything in it leans**: what the surface draws, the engine's elements, whole windows a screen puts there |
| `sway` | moved `sway` units against the camera's motion, sprung, the elements in it too; it holds no `key` of the mod's, whose place would not follow |
| `with_scene` | moved and drawn larger with the front end's scene (`frontendlook.md`, section 4) as that creeps in, so that what it holds stays on the picture; where that lies at rest is `window:openhoi_menu_scene`'s edges |
| `fade` | one opacity for the whole, so overlapping children do not show through each other |

**The HUD's plane is one setting, not each window's.** A mod turns it on and tunes it once, in `interface/openhoi/hud.txt`:

    plane = { pitch = 0.085  pitch_sway = 0.045  yaw_sway = 0.06  push = 0.012  sway = 7 }

- each at the camera's full speed: the turn about the screen's horizontal line as it comes down, the same as it moves down the map,
the turn about the vertical line as it moves across, how much nearer the plane comes, and the units it is moved against the camera;
the player's `interface_sway` takes a share of all of it. **`tilt = with_hud`** (a window's key) says the window is on it. Built so
(`src/Gui/CHudPlane.cs`; the sums `Interface/Ui/Groups/CUiPlaneMotion.cs`, tested): each part of the interface - a holder that fills
the screen, with the windows it shows; the bar at the foot and the minimap laid in it are one part - stands under a 2D node, given the
perspective's lean to the first order at the middle of what the part shows. Over a window as wide as the screen that is within a unit
of the perspective itself. **The nodes lean**, so what is pressed is what is seen, words stay sharp and nothing is copied from the
screen. The plane comes nearer by as much as it must to cover the screen as it turns. It follows the camera's own movement, by the
wall's clock, and is not held while the hours run; once settled it is exactly at rest and sets nothing.

**What a group forbids is checked**: a `glass` material, a veil, or any material whose shader says `reads screen`
(15.4), inside a `tilt`, `lean` or `fade` group would read the group's own buffer and not the screen (the notes'
section 22b), so it is reported at load and drawn without what it reads. Children's hit areas go through the group's
mapping, by the engine.

**A `lean` group stands on a plane of its own** (`src/Ui/CUiLeanPane.cs`, `CUiSurfaceGroups.cs`): a viewport that holds the group flat, in the window's coordinates and the screen's
pixels - the surface's painting of it, and over that the elements it holds. The group's item of the surface shows it through the mapping, so what the file puts after the group lies over it. A
control that draws nothing stands where the group is seen and hands the pointer on **brought back to the flat plane**, so a list is scrolled, a line is typed into and a key is pressed where it is
drawn, however the plane leans in that frame; the keyboard goes to what has it there. The hit table is of the flat plane and says of each area which group it is of (`CUiHits.Within`). The lean may
therefore move every frame - with the camera (`CUiSway`, told by `CUiSwayClock`), by an animation of kind `lean` - with nothing laid out, painted or hit-tested again. It is drawn while it is seen, and
kept through a switch of look.

**A plate may stand up off a leaning plane**: `raise`, nought to one, in a style or its state, on any node of the group (`Interface/Ui/Groups/CUiRaise.cs`, tested; `src/Ui/CUiLeanPlate.cs`, `UiRaise.gdshader`). The
group says how for all of them: `raise_by`, how many units it comes off; `raise_turn`, how much of the lean it gives up; `raise_near`, how much larger it is drawn; `raise_edge` and `raise_lip`, the colours of the front
that shows under it and of a line along that one's foot. It is the plate's part of the same flat picture, elements and windows with it, shown on a lean of its own over the rest, cut at its shape's corners; its shadow and its
glow are its style's, on the plane. **While the group is seen through - its own `fade`, or that of what it stands in - it is one picture**: the plane leaves out what a plate covers (`UiLean.gdshader`, by the plate's own sums in
`UiRaise.gdshaderinc`), so that a plate is not seen twice, up where it stands and flat where it lay; solid, nothing is worked out for it. (Two plates over each other, at their very edges as one lies down and its neighbour stands up, still show through.) It eases as the style does, nothing laid out for it, and it is pressed where it is drawn: the pointer over it is read back through it first.

### 15.4 The shading language

Decided (section 24): new interface looks are not written in the original's effect dialect, and never in the
renderer's. They are written in a small language of this engine's own, **engine-neutral, checked before it reaches a
renderer, and translated at load**. `.fx` translation (`shaders.md`) stays for the original's and a mod's effect
files, which have to take effect as they are; it is not offered for materials.

**The file**: `interface/openhoi/ui/shaders/**/*.shade` [mod], and the engine's own beside its other resources. One
file, one shader.

**What it is, said plainly: the function bodies of GLSL ES 3.00, less the list below, with a head and built-ins of
our own.** Expressions, statements, types and the standard functions mean exactly what the GLSL ES 3.00
specification says, so the semantics are not ours to write or to get wrong, an author's knowledge carries, and a
writer for any renderer is a printing of a checked tree. Ours are three things only: the head (`shade`, `kind`,
`reads screen`, `blend`, `param`), the entry point, and the built-in inputs.

**The precedent** is Skia's runtime effects (SkSL) and Android's AGSL, which made the same choice for the same
reason: a GLSL-like language of the host's own, one function that answers a pixel's colour, uniforms declared in the
file, colour uniforms marked as such, the feature set held down - loops the compiler can unroll, no preprocessor -
and the host, not the author, composing shape, clip and blend around it, because the shader is a stage of the host's
pipeline and not of the GPU's.

**No existing toolchain is adopted** (researched; `SHADING-RESEARCH.md`): Godot takes a canvas shader only as text in
its own shading language, so every option ends in a writer of Godot text that is ours. A compiler brought in - GLSL
to SPIR-V and back, WGSL through naga, Slang - solves getting one source onto several GPU back ends, which this
project does not need, adds a native dependency under `lib/`, and leaves that writer still to write, now from
machine-made text whose errors no longer point at the mod's line. Passing plain GLSL through to Godot unparsed lets
whatever Godot accepts leak into mods. Godot's own language as the format is the dependence this work removes. A
graph of nodes in Clausewitz syntax is what layers and materials with `params` already are, and as a replacement
for code it is unwritable by hand. What it has and has not [engine]:

| has | |
| --- | --- |
| types | `float`, `int`, `bool`, `vec2`, `vec3`, `vec4`, `mat2`, `mat3`; `color`, a `vec4` that is a colour as written (not multiplied by its alpha) |
| statements | declarations, assignment, `if`/`else`, `return`, `for` by the loop rule below; `const` at the file's level and inside functions |
| functions | the file's own, declared before use, no recursion |
| operators | arithmetic, comparison, logic, the conditional, swizzles, constructors |
| built-in functions | `abs sign floor ceil fract mod min max clamp mix step smoothstep sqrt inversesqrt pow exp exp2 log log2 sin cos tan atan` (with one argument and with two) `length distance dot cross normalize reflect` - and the engine's own, below |

| has not | why |
| --- | --- |
| a preprocessor, `#define`, `#include` | a file is read as it stands; what is shared is a built-in |
| arrays, structs, `while`, unbounded loops, `discard`, pointers, `out` parameters | each either varies between renderers or has crashed a driver's compiler (a uniform array indexed in a loop and an `out` parameter did, in the scenes) - transparency is an alpha of nought |
| vertex code, render states, passes, textures by path | the engine's: where and in what order a node is drawn is layout's and the surface's |
| implicit conversions | `1` is not `1.0`; a `vec3` is not a `vec4`: every one is written, and the checker says where |
| a local, a parameter or a function named as a built-in | `at`, `uv`, `step`, `noise`... are reserved: legal GLSL, refused here with a message that says so (three of the scenes' shaders have such locals) |

**The loop rule**, GLSL ES 1.00's (its Appendix A), which is what a compiler can always unroll: one loop index, an
`int`, initialised with a constant, compared with a constant, stepped by a constant, never assigned in the body. The
checker works out each loop's turns and **budgets the whole**: at most 256 turns in all through nested loops, and at
most 64 reads of a picture or the screen along any path of `surface()` - a three-by-three walk of a picture is 9.

**The shape of a file**:

    shade 1                                      // the language's version
    blend mix;                                   // how it is laid on what is under it: mix (default), add, multiply

    param float amount  = 0.35 : 0..1;           // name, type, default, range
    param color accent  = #B81712FF;
    param float grain   = 380.0;
    param vec2  lip     = vec2(2.0, 5.0);

    const float FOOT = 0.25;

    vec4 surface() {
        float streak = hash(floor(at.x / grain * 64.0));
        vec3 iron = mix(base.rgb, accent.rgb, amount * accent.a) * (0.92 + 0.08 * streak);
        iron *= 1.0 - FOOT * uv.y;                            // darker to the foot
        iron += 0.10 * (1.0 - smoothstep(lip.x, lip.y, edge)); // a lip that follows the cut outline
        return vec4(iron + 0.04 * hover, base.a);
    }

- `shade <n>` is the first line and names the language's version; a file of a later version than the engine reads is
  reported and its material falls back.
- **`blend`**, after the version, is `mix`, `add` or `multiply`. The engine's tail knows it: under `mix` the result
  is faded by multiplying its alpha; under `add` by multiplying its light (red, green and blue times the fade, as
  the scenes' searchlights had to); under `multiply` by mixing towards white.
- `param` declares what a material sets (15.2): a type (`float`, `int`, `bool`, `vec2`, `vec3`, `vec4`, `color`,
  `picture`), a default, and for a number a range the value is held to. A `color` parameter arrives with its alpha,
  as written. **`param picture name;`** is a second picture: read as `name(vec2)`, and blurred as
  `name_blurred(vec2, float)`, the float in the picture's own pixels; clear outside nought to one.
- **`vec4 surface()` is the one entry point**, and needed: it answers the colour of one pixel of the layer, red, green
  and blue as written and its alpha. After it, and not in it, **the engine applies the shape's edge** (cut corners,
  antialiased), **the layer's `alpha`, the node's `opacity` and its window's fade** (section 7): a shader cannot
  forget to fade with its window, which every scene's shader had to remember.
- **A second kind of file is reserved and not built**: a head line `kind group;` and a built-in `content(vec2)` -
  what the group's children drew, read at another place - for a group effect written in the language. Three of the
  four largest shaders the look has are this one kind (the HUD's tilt, the lobby's slab, the menu's bar): the
  group's picture read through a mapping, which a function moving a node's corners could not do right for each
  pixel. Until it is built the group effects are the engine's (15.3), and `kind` is refused with a message that says
  so. A file with no `kind` line is a `surface`.

**What a shader may read** [engine], each a read-only name; one a file uses that the engine does not have is reported
with the version that has it:

| name | type | is |
| --- | --- | --- |
| `uv` | `vec2` | where the pixel is in the node's rectangle, nought to one |
| `at`, `size` | `vec2` | the same in units of the canvas; the node's size in units |
| `pixel` | `float` | how many units one pixel of the screen is, here: for a line one pixel wide at any scale |
| `time` | `float` | seconds by the clock on the wall, unheld - never the game's clock or its speed |
| `seed` | `float` | a number of this node's own, nought to one, the same every frame: so two rows do not shimmer alike |
| `hover`, `held`, `chosen`, `checked`, `disabled`, `urgent`, `focus`, `open` | `float` | the node's states (9.3), each nought to one **as eased by the style's transition** |
| `changed` | `float` | one as the node's value changes (14.1), falling to nought over its `change`'s time; negative for `down` |
| `edge` | `float` | how far inside the node's shape the pixel is, in units, by the nearest side or cut; negative outside. What lets a lip, a thickness or a hairline follow a cut corner the style declares, without the cut said again as parameters |
| `base` | `vec4` | what the layer would draw here without the material: a fill's colour, or the picture's pixel **before the layer's `tint`** |
| `tint` | `vec4` | the layer's `tint` (white where it has none): for a sign drawn in a colour of the style's |
| `picture(vec2)` | `vec4` | the layer's picture read elsewhere than `uv`, nought to one over **the sprite's own frame** whatever sheet or atlas holds it; **clear outside nought to one**, and where the layer has none |
| `picture_blurred(vec2, float)` | `vec4` | the same, blurred by so many of the picture's pixels |
| `picture_pixel` | `vec2` | one pixel of the layer's picture, in `uv`: for an outline or a spread of a picture |
| `noise(vec2)`, `hash(vec2)`, `hash(float)` | `float` | value noise and a hash, the engine's. **The same on every renderer because they are integer hashes** the writer adds (bit operations on whole numbers, which GLSL ES 3.00 and Godot both have); the familiar `fract(sin(x) * 43758.5)` differs between GPUs with the precision of `sin`. Whole-number types need not enter the mod's language for it |
| `flash` | `float` | how bright the front end's lightning is this frame (`CLightning`) |
| `lit_for` | `float` | seconds since the front end's scene was first lit up, on the title music's drop; nought before it, a great many where there is none |
| `screen_uv` | `vec2` | where the pixel is on the screen, nought to one. **Only with `reads screen;`** |
| `screen(vec2)`, `screen_blurred(vec2, float)` | `vec4` | what is behind, at a place on the screen nought to one - `screen(screen_uv)` is what is behind this pixel; blurred by so many units. **Only in a file whose head says `reads screen;`** |

**Reading the screen is declared, because it has rules.** A file that says `reads screen;` after its version line may
call the two `screen` functions; its material is then one the engine orders as it orders `glass`: the screen is
copied afresh just before the node is drawn, the node is drawn after everything under it, and **it may not stand in a
`tilt`, `lean` or `fade` group**, where it would read the group's own buffer - reported at load, by the same check as
`glass` (15.3). A file that calls `screen` without the line is reported. It costs a copy of the screen for each such
node on screen, which the profile names.

**Reading, checking, translating - and where each lives.**

1. **Read and checked with no engine**, in `lib/OpenHOI3.Content/Ui/Shading` (`CShadeLexer`, `CShadeParser`,
   `CShadeChecker`): every name declared, every type agreeing, every loop's count constant, no recursion, every
   built-in one the registry has (`CShadeBuiltIns`, each with its types, its capability and its version), `screen`
   only where declared, a parameter never used (a warning). **Each report has the file, the line and the column**, in
   the validation log, as every reader's. A file that fails is not handed to any renderer.
2. **Written out for the renderer** by `CShadeGodotWriter`, in `lib/` beside the checker (decided, section 24): the
   checked tree printed as a Godot canvas shader. It writes text and references no engine, as the effect files'
   writer does (`Content/Shaders/CGodotShaderWriter`), and its output is tested line for line. **The mapping is
   decided here, not left to the writer**:
   - **What is the same for every node of a material** - a parameter only the material sets, a picture - is a plain
     uniform. A `color` there is written `: source_color`, so that it stays right if the 2D renderer is ever run in high
     dynamic range.
   - **What is a node's own** - `size`, `pixel`, `seed`, the states, `changed`, and a parameter a layer or a state
     sets - is a **per-instance uniform**, so that all nodes of one material share one compiled shader and one
     material and can be drawn together. Godot allows **at most 16 a shader, scalars and vectors only, no pictures**.
     So the writer **emits only the inputs a file uses** and **packs them**: the eight states are two `vec4`;
     `size`, `pixel` and `seed` one; `changed` rides with them; a node's own `float` parameters are packed four to a
     `vec4`. **The checker counts them and reports a file whose per-node values do not fit**, with the count.
   - `time` is the renderer's own clock; **`flash` is a global uniform**, set once a frame, not once a node.
   - `uv`, `at`, `edge` and the picture's frame are worked out by the writer's own head from what the renderer gives.
   - **The window's fade and the node's opacity reach the shader through a varying the writer emits in a vertex
     stage of its own**: in Godot's fragment stage the colour arrives already multiplied by the picture, which is
     why seventeen of the scenes' shaders each carried that varying by hand.
   - The engine's tail - the shape's edge, the opacities, the fade under the file's `blend` - is appended.

   `src/Ui/Materials` compiles what was written, keeps one compiled shader for each file, and sets uniforms by
   handles made once. **Another renderer is another writer**, and no mod's file changes.
3. **What the renderer refuses after that is the engine's fault, not the mod's** - but **Godot has no call that says
   whether a shader compiled**: its errors go to the log and nowhere else (an open proposal asks for one). Both ways
   round it were **tried on 4.7.1 (2026-12-21)**, headless (the dummy renderer) and with Vulkan's Forward+, on a
   shader that compiles and three that do not (a missing `;`, a `float` given to `COLOR`, an unknown function), and
   both work, **at the moment `Shader.Code` is set**, before any frame:
   - **The verdict: a sentinel uniform.** The writer always emits `uniform float openhoi_ok = 1.0;`; the compiled
     shader's `GetShaderUniformList()` holds it, and for a refused shader it is empty. This is what decides that the
     material falls back.
   - **The words: a logger.** `OS.AddLogger` with a `Godot.Logger` whose `_LogError` catches, while the code is set,
     an error of type shader (3) carrying the written text's line and Godot's message ("Expected a ';'.", "No
     matching function found for: 'nope'."), then the renderer's own "Shader compilation failed." The client maps the
     written line back to the `.shade` file's line by the writer's map and reports both.

   What Godot refuses later, in a driver's pipeline compile, is not caught by either; it has not been seen. Where a
   refusal is noticed it is reported as the engine's, with the file and the text written from it, and the material
   falls back. **It is also the strongest reason the checker is
   ours and strict**: it is the only place a mod's author can be told a file, a line and a column at all.

**Versions and capabilities.** The language's version is the file's first line. Each built-in name has a capability
of its own in the registry (`shade_screen`, `shade_noise`, `shade_flash`...), found by the checker from what the file
uses - a shader does not list them; a `.ui` file that cannot do without a material says `requires = { shade }`, or
the capability of the built-in it leans on, and falls back to its `.gui` windows whole where the engine lacks it
(section 6). **A new built-in input or function is section 21's procedure**: an entry in `CShadeBuiltIns`, its line
in the writer, a test of the checker and of the text written, a row in the reference.

**Later, the same language elsewhere.** A full-screen effect over the map, or a layer of the map's own, would be a
second kind of file with another entry point and other inputs - not designed here. Nothing in the syntax above is
the interface's alone, so that it can be.

**Tested** (`tests/.../Content/Ui/Shading`): the checker's every report by its text; the text written for each
construct and each built-in; every material the engine ships read, checked and written without a report. That a
material *looks* right is seen in the client.

## 16. Input, scrolling, veils, tooltips, keys

- **The hit area is the shape** [engine]. A node takes the pointer where its shape is, after its layout and its
  transforms, and nowhere else: not in its shadow or glow, not in a box its file once gave it. `hit = none` lets the
  pointer through (a picture over a row's button); `hit = { grow = 4 }` takes it a little past the shape (a thin
  rail); `hit = parent` makes the node's hit area its parent's whole shape - "the whole card is the button", which the
  user expects of every row and card.
- **Order is the file's**: a later node is over an earlier one, for drawing and for the pointer alike. A window its screen puts in, a
  list's rail and a scroll's hold go under whatever window the file places after them. **What a window draws itself lies
  under the rows of its lists**, which are controls over it: a figure on a row is the row's to draw. `order` on a
  node moves it among its siblings; `layer` on a window among windows. **Two hit areas of siblings that overlap are
  reported by the check**, unless the later says `over = yes`.
- **Clipping to a rectangle is free; clipping to a shape is a registered cost.** `clip = yes` on a container whose
  shape is a plain rectangle is a scissor. Where the shape has cut or round corners, or the container is turned, the
  children must be cut by a mask, which takes a buffer of the renderer's for that container - as a `group` does, and
  against "none for a part" (19.1). So `clip` cuts at the shape's **bounding rectangle** unless it says `clip =
  shape`, which is a capability of its own and which the check lists the uses of. A list's rows are cut by a
  rectangle.
- **Only an element or a `key` or a `field` takes a press.** A container with a style swallows the pointer over its
  shape (so the map is not clicked through a plate) unless it says `hit = none`.
- **A moveable window is dragged by its `grip`**, a named node - not by a press anywhere on it. Where the declaration
  names none, the window is not dragged. The part takes the pointer whether or not it has a style.
- **Scrolling.** A `list` with `scroll = glide` scrolls by the pixel, eased, a notch of the wheel 72 units, its rows
  cut at the box's top and foot (`CGuiListBox.Glides`, built for the scenes); `scroll = rows` a row at a time, as the
  original's. `rail` names the style its rail is drawn in; the engine lays the rail at the list's edge, sizes its thumb
  by the share in view, and drags it; the rail takes the pointer 4 units to either side of what is drawn. A list of rows of different heights scrolls by their heights
  (`ScrollFrom("")`); **`pin = "<a row's window>"`** keeps the rows over the first of that window in view and scrolls it and all
  under it together, each row as high as it is, the rail beside those alone (`ScrollFrom("window")`: the unit panel's; **`uneven = yes`** where none stay) - the list as
  high as all it holds, no higher than its window lets it be. A list in such a row takes `scroll = none`: there is one scroll. Its
  rows well outside the view are hidden, and where its screen says so (`CGuiListBox.AddLater`) not made until they come near it - of a list of `uneven` rows too, a row not made reckoned as high as the first. A `scroll` container does the same for the mod's own content (down; `axis` `across` and `both` are not built): the wheel
  anywhere over it, `wheel` units a notch, a `rail` as a list's, and `fade = 24` with `fade_colour` where there is more past
  an edge, and `restart = "[fact.topic]"` for what it shows: once that is another it stands at its top again. What glides is its content's group: nothing in it is drawn again. Rows well outside the view are not drawn.
  A `scroll`'s or a `view`'s foot `pad` alone is nothing to scroll to: with all it holds in sight it has no rail.
  **A rail's strip is kept free only while there is more than shows** (`CUiStrip`, `CUiBox.Strip`): the rows of a `list`, of a `table` and of a `box` that runs
  down, and what a `scroll` holds, end at the right edge as they begin at the left where nothing scrolls, and before the rail where something does. Nothing else has to know of it but
  a head over a list's columns, which has its room at the right by the state `scrolls`: `when = { of = "orders" state = scrolls pad = { 0 "@size.row_pad + @size.rail_width + @size.rail_gap" 0 0 } }`.
  A `scroll` whose own `pad` has room for its rail - a text's well - has it in that, and keeps nothing more. A rail that gives no `width` and `gap` takes the theme's `size.rail_width` and
  `size.rail_gap`, so that all of them stand alike.
  A list's place in a window that is rebuilt by its screen is the screen's to keep, as now.
- **A `view`** shows what is larger than itself both ways: its content is what stands in it and is shown - parts, elements, and
  whatever a screen has put in a window there - **enlarged to fill the view's width, between the `zoom`'s least and its most**, begun at
  its pad, in the middle where it is narrower. The wheel sends it down, across with Shift, eased as a `scroll` is; the pointer held on it
  moves it at once (`drag`, `yes`), over what it holds too: **a press is an element's own until the pointer has gone six pixels with the
  button down, and then counts for nothing**. `rail` at its right and `rail_across` at its foot are a list's. All it holds goes by
  one transform and is faded as one, none of it laid out or drawn again; words in it are drawn from distance fields. A screen that
  shows something else in the window puts it back at its corner (`CGuiWindow.ResetView`), a `scroll`'s place with it. It is
  kept as it is through a switch of look.
- **The engine's elements in a `scroll` stand in a hold of its own** (`CUiScrollHold`): cut at its rectangle, pictures, lists and rows
  with them, and moved by one position - gliding, none of them is placed again. The wheel over any of them, a row's own
  surface too, comes up to the scroll.
- **A veil** is a window's key:

      veil = { covers = screen dark = 0.45 blur = 12 press = "cancel_button" }

  `covers` is `screen`, `host` (what holds the window: the page it stands in), `view` (the country screen whole, its page and the map
  beside it, for a window made inside the page) or a named window; under the window, what is
  covered is darkened and blurred and takes no pointer; `press` names what a press on the veil does, an action, or
  nothing. The engine copies the screen for it at the right moment, puts a veiled window over the top bar where it
  covers the screen, and keeps it out of any group. **With no `blur` it is darkness alone and reads nothing back**; with one it
  takes the screen afresh where it is drawn - a country screen's backdrop has read it before, and the veil showed the map in
  place of the page. A window inside a window may have one too, `covers = host` lying over the window it stands in. The backdrop under a country screen (`screens_blur`,
  `screens_dark`) is the map look's, as now.
- **Tooltips stay the engine's**: every tooltip of an element is its screen's, chosen by the element's name
  (`tooltips.md`). A part of the mod's carries `tooltip = "<key or bound text>"`, drawn in the engine's box. The box's
  own ground is the style `tooltip`, where a mod declares one, coming in over its `transition`'s time (`CUiPlate`); with that style the lines between a tooltip's parts are drawn, in the
  style `tooltip_divider`, the colour escapes are the theme's, and no tooltip is higher than half the screen or the `number` token
  `tooltip_share` of it: what is more is scrolled with Alt and the wheel (`tooltips.md`, sections 3 and 8). A window's
  `tooltips = aside` puts its tooltips where a province's stand.
- **A `tooltip` on what is nothing to press** - a `picture`, a `label`, a `row` with a sign and a figure - is said while the pointer is
  on its rectangle, in what is in sight of a scroll, the uppermost one's. It takes no pointer: a key under it is pressed through it, and
  its words stand before the key's, being drawn over it.
- **Words drawn cut say the whole of themselves**, by themselves: a text cut with an ellipsis, at its edge or to its `lines`, a key's
  words, an element's drawn by its style, a table's cell and head. Nothing is declared for it. Where something else is said there the
  whole words stand over it as a heading, unless it has them already.
- **The keyboard.** A container with `walk = yes` lets the arrows move a choice among its pressable children and
  Enter or Space press the chosen one; the `focus` state shows it, on what is chosen and on every container with a face that it
  stands on; the pointer and the keys share the one choice: nothing else there is in `hover` until the pointer moves, which takes it
  back. A window its screen put there is gone to by the first button in it that can be pressed. No key is taken while something is
  typed into or another window's veil lies over the screen (`src/Ui/CUiSurfaceWalk.cs`). **The arrows are taken as input and not as keys nobody took**: the client stops them before
  those are asked for, for its speed (`Main._Input`).
  An element's `shortcut` is its `.gui` declaration's; a `key`'s is the engine's name for a key no screen or game key
  holds (as a page's is, `nativepages.md`, section 8).
- **While the hours run** every event but the camera's is held, as ever (`CSession._Input`): a declared window neither
  loses a click nor acts on one early.

## 17. Lua

Behaviour that is the mod's own and that data cannot say: a search, a filter, a page of the mod's own figures, a
picture drawn by rule. Three things, all in the Lua the mod's pages already run in (`modwindows.md`, `lua.md`).

### 17.1 A page behind a declared window

A native page (`nativepages.md`) whose window is declared here needs no `Fill` and no scene:

    return {
        window = "openhoi_bice_focus",
        host = "politics", dock = "BiceFocus",
        Collect = function(player) ... return focus end,          -- may ask the game; never while the hours run
        Show = function(data, player) return data end,            -- optional: what the window's [data...] sees
        Act = function(action, value, player) ... end,            -- where the game may be read; posts are the player's
    }

- `Collect` is what it is today: asked as the window opens, every two seconds while it is up, a quarter of a second
  after an `Act`, at once after `OpenHOI3.Refresh()`, **never while the hours run**. Only it and `Act` may ask the game.
- What `Show` answers (or `Collect`, where there is none) becomes the window's `data` source. It is read into a tree
  of plain values once per gathering and compared with the last: **only what changed is laid out or painted again**,
  and an `each` keeps its entries by their `key`. No JSON, no dictionary of the renderer's.
- `dock` names a node of the host's declaration - a `block`, by its name - instead of a scene's node.
- BlackICE's ten pages (`script/openhoi/windows/bice/*.lua`) keep their `Collect` and `Act` as they are and lose
  nothing but the scene that drew them.

### 17.2 A controller

A file of `script/openhoi/ui/` answers a table for one window, named by the window's `controller` key or by its own
`window`:

    local Ui = OpenHOI3.Ui
    return {
        window = "convoy_creation_window",              -- the ports a new convoy may sail from
        Changed = function(ui, name)                    -- a field typed into
            if name ~= "search" then return end
            local words = ui.Text("search"):lower()
            ui.List("list").Filter(function(row)
                return words == "" or row.Text("name"):lower():find(words, 1, true) ~= nil
            end)
        end,
    }

**Handlers** - each called for what happened, never every frame:

| handler | called |
| --- | --- |
| `Opened(ui)`, `Closed(ui)` | as the window is shown and hidden |
| `Changed(ui, name)` | a `field` or an `edit` was typed into, a `checkbox` ticked |
| `Pressed(ui, name)` | a `key` with a name and no `press` was pressed; or an action `call` |
| `Data(ui, data)` | the page's data changed |
| `Fact(ui, name, value)` | a fact it watches (`watch = { "chosen_country" }`) changed |
| `Rows(ui, list)` | a list it watches was filled again by its screen |

**`ui`** is the window. What it gives reads and changes **the interface only** - what is on screen - never the game:

| | |
| --- | --- |
| `ui.Text(name)`, `ui.Plain(name)` | an element's or a field's words |
| `ui.State(name)` | a table of its states: `shown`, `disabled`, `chosen`, `checked`, `frame`, `value`, `rows`, `country` |
| `ui.SetState(name, state, on)` | `open` and the mod's own states (`state = <name>` blocks in a style), for the mod's own parts |
| `ui.SetText(name, text)`, `ui.SetShown(name, shown)` | for the mod's own parts; an element's are its screen's and a call on one is reported |
| `ui.List(name)` | a list: `Count()`, `Row(i)`, `Filter(fn)`, `ClearFilter()`, `ScrollTo(i)` |
| `row.Text(name)`, `row.Plain(name)`, `row.State(name)` | a row's elements |
| `ui.Fact(name)`, `ui.SetFact(name, value)` | facts |
| `ui.Press(name)`, `ui.Act(action, value)`, `ui.Close()` | as the actions of 13.5 |
| `ui.Window(name)` | another window of the same screen |
| `Ui.Localise(key)`, `Ui.PlaySound(name)`, `Ui.Has(capability)`, `Ui.Theme()`, `Ui.Density()` | |

- **A handler runs on the main thread, between frames, and only while the interface has the game to itself** - never
  beside the hours' worker: an event that arises while the hours run (they are held anyway) reaches its handler as the
  interface is let go. It still may not ask the game: a class of the game's called from a handler raises a Lua error,
  as from a page's `Draw` (`modwindows.md`, section 3). What must ask the game goes through `ui.Act` to a page's `Act`.
- **A handler that fails** is reported once with its Lua error and not called again until the window next opens. A C#
  function never raises the error itself (`lua.md`).
- **A filter's function** is called once for each row when it is set and when the list is filled again, not as the
  list scrolls.
- **A handler's time is measured**; one that takes more than 2 ms is named in the profile (`OpenHOI3.Profile`) and,
  the first time, in the log. It is not cut short.
- A name the window does not have does nothing, answers an empty text, and is reported once - as `OpenHOI3.Gui` does.

`OpenHOI3.Gui` and a page's `Fill` (`nativepages.md`, section 4) stay as they are for `.gui` windows.

### 17.3 A canvas

    canvas = { name = triangle paint = "PaintTriangle" inputs = { "fact.chosen_country" "element:alignment.rows" } width = fill height = 380 }

    PaintTriangle = function(c, w, h, ui)
        c.Polygon({ w / 2, 0, w, h, 0, h }, c.Token("colour.well"))
        c.Line(0, h, w, h, c.Token("colour.accent"), 1)
        c.Text("AXIS", w - 8, h - 6, { as = "text.label", align = "right" })
    end

- The function paints through `c`: `Polygon`, `Polyline`, `Line`, `Rect`, `Arc`, `Text`, `Picture`, `Clip`,
  `Transform`, and `Token` to ask the theme. What it paints is **kept as a display list** and drawn every frame at
  no cost of Lua.
- **It is called again only when** its size, one of its `inputs`, the theme or the density changes. It reads the
  interface through `ui` as a handler does, and the game never.
- **It is never called every frame.** A picture that moves every frame is a material's or an effect's, which cost
  no Lua. Decided (section 24): a canvas painted each frame is not built now; the day it is wanted it is added as a
  capability by section 21.4, which says what a thing that runs every frame must bring with it.
- A canvas takes no input of its own; a `key` or an element laid over it does.

## 18. Choosing a theme and a density, live

- **Kept in `openhoi_settings.txt`** [settings], this engine's own file in the player's folder, beside the original's
  `settings.txt` and never in it (`gameoptions.md`, section 5): `ui_theme = "black_ice_amber"` and
  `ui_density = "compact"`, written once chosen. A name the mod being played does not declare is passed over and the
  default taken; the file is not rewritten for that. A mod with a `user_dir` has its own file, so its choice is its own.
- **The options' rows are the mod's to declare**, as every control of this engine's own is (`CLAUDE.md`): in
  `interface/openhoi/`, a window named `openhoi_interface_options` holding the elements `openhoi_theme_value`,
  `openhoi_theme_prev`, `openhoi_theme_next`, `openhoi_density_value`, `openhoi_density_prev`,
  `openhoi_density_next`, which the game options' screen finds by name and lays into its tab as it does the mod's other
  rows (`gameoptions.md`, section 5). The names shown are the themes' and densities' `title`s. With one theme and one
  density declared, or with no such window, there is nothing to choose and nothing is shown.
- **How small the canvas may be drawn.** The canvas is 1920 by 1080 or more, shown at the smaller of the window's two
  ratios to that: a window of 1024 by 768 had it at 0.53 of a pixel a unit, every text half its size. A mod may hold it:
  `canvas = { least_scale = 0.75 }`, between 0.25 and 1. A window that would shrink the interface further has **a smaller
  canvas instead** - 1024 by 768 one of 1365 by 1024 - and a larger one is as it was (`CUiCanvasSize`, `CUiCanvasScale`;
  followed as the window is resized). The interface's scale is laid on that as on any other. With no such line, or no
  mod's interface files, nothing is different [mod].
- **A density for a small canvas.** Where the canvas - after the interface's scale (`ui_scale`) - is narrower than a
  density's `below`, that density is had **whatever the player chose** - the least such `below` where several are;
  otherwise the one chosen, and `default` where none is or the name is not declared or not `offered`. The player's choice
  is kept and had again on a wider canvas. A settings file that still says `auto`, a choice until 2026-12-23, has
  `default`. The scale and a density are different things and both stay: the scale makes everything smaller, text too; a
  density keeps the text readable and takes the room from the gaps. BlackICE's is `small`, not offered: `compact` with
  the country pages over the whole width, a row for the alerts under the tabs, and a `least_text` of 9 pixels, below 1900.
- **A switch is live and restyles in place.** Choosing another theme or density:
  1. resolves the tokens again and every computed style that used one that changed;
  2. evaluates every `when` that names a theme, a density or a width; where one changed, replaces that block's
     **parts and containers** - they hold no state - and moves the **elements** it holds to their places in the new
     block; an element the new variant does not place is hidden, one it places that was hidden is shown (section 11.5);
  3. lays out and paints every window shown, in the frame. **One that is hidden is laid out as it is next seen, or before that
     in a frame that has the time**, three milliseconds of each (`CUiAnimator.Later`); a row's height is known at once - a number, a token, or a sum of them (`CUiLook.SettledNumberOf`) -, so a list
     goes by it.

  **No element is freed or made**, so what a screen holds is still what is on screen, and **what the player had is
  kept without being carried over**: a list's place, a chosen row, a tab, a text half typed, the chosen nation. A
  list's rows are restyled where they stand; its place is kept as a share of its length where the rows' height
  changed. The mod's own states and facts are kept by name. A window's `enter` does not play; the change cross-fades
  over `@motion.quick` where the theme gives it.
- **What is no surface and has a colour of the theme's hears `CUiClient.LookChanged`**: the country screens' backdrop, the main menu's scene. A
  material's parameters are taken from the new look where it stands. The loading screen takes the choice from the player's file as it comes up.
- **A change of the screen's shape** - a window resized, the interface's scale moved - runs step 2's width conditions
  and step 3.

## 19. How it is drawn, and what it may cost

### 19.1 The model

- **Retained.** A window's tree is built once (behind the loading screen where `prepare = at_load`), its templates
  instantiated, its styles computed. After that the engine holds: for each node its rectangle, its state set and its
  computed style; for each window or row **one surface**, a display list and a hit table.
- **One node of the renderer's for each surface and for each element; none for a part.** A row of the nations' list is
  today a window, a script, and for each of its eleven elements a host and the element: twenty-four nodes and a
  compiled script. Declared it is a surface and eleven elements, and the elements drawn `face` draw nothing themselves.
  The mod's own keys and fields are entries in the surface's hit table.
- **The exceptions, each a canvas item of the renderer's own and not a node of the tree**: a canvas item has one
  material and one way of blending, so **a layer with a `material`, or with a `blend` other than `mix`, is drawn by a
  canvas item of its own** under its surface, its node's values given as per-instance uniforms (15.4); a container
  with `clip = shape` and a `group` each take a buffer. The check counts all three for each window, and the budgets
  of 19.2 are measured with them.
- **The display list is modelled on RmlUi's render interface** - the one contract of this kind proven across a dozen
  renderers - in **two tiers** [engine]. *Required*: geometry compiled once to a handle, drawn with a translation
  and a picture, released; a scissor rectangle. *Optional*: a transform; a clip mask; layers pushed, composited and
  popped with a filter or a blend; shaders compiled to handles and drawn through. `CUiSurface` is the one
  implementation; the tiers are what "another renderer is another writer" comes to as a list of calls, and
  **geometry held by a handle is what lets a display list be patched where one node's commands stand** without the
  rest being built again.
- **Three kinds of change, each as cheap as it can be**:

  | change | examples | costs |
  | --- | --- | --- |
  | paint | a hover, a colour easing, a frame, a tick | the surface's display list patched where the node's commands stand; the surface drawn again |
  | layout | a text with `fit` changed, a node shown or hidden, a list's size, the screen's shape | measure and arrange again from the nearest layout boundary; then paint |
  | structure | a `when` on a block changed, an `each`'s data changed | that block's parts made again, its elements moved; then layout |

- **Pushed.** An element tells its surface when what it shows changed; a screen that writes the same words again every
  frame changes nothing and costs a comparison. Nothing asks an element how it stands in order to find out whether to
  draw.
- **One animator.** `CUiAnimator` holds what is moving - transitions, animations, eased scrolls - and advances only
  those, by the wall's clock, unheld. A window at rest is in no list and runs no code in a frame. An effect runs while
  shown, in the renderer, not in managed code per particle where a shader can do it.
- **No names at run time.** Every name - an element's, a token's, a state's, a shader parameter's - is made a number
  or the renderer's own handle once at load. No string crosses into the renderer in a frame, no dictionary is made in
  a frame, and the steady state allocates nothing: the scenes' 16 MB a second was exactly that (section 1.4).
- **Text is laid out once** for a given text, style and width, and kept until one of them changes.
- **The hold.** While the hours run the interface is held as ever: the elements are not processed and the screens
  write nothing. Surfaces are not under the hold and neither is the animator, so what is on screen goes on easing,
  pulsing and gliding at every speed, and nothing of it reads the game - there is no script to make that a promise
  that could be broken. What the hold walks is the elements alone: no hosts, and no scenes to set running one by one.
- **A hidden window costs nothing**: not processed (`CGuiWindow.FollowShown`), in no list, its surface not drawn.

### 19.2 Budgets

Targets to be measured on the first three windows (section 22) on an export with optimised libraries
(`docs/performance.md`), and written here as *measured* then. Until they are, they are aims and not facts.

| | target | the scenes' figure it is set against |
| --- | --- | --- |
| reading and resolving every `.ui` file of BlackICE | under 150 ms | some 20 ms a scene to compile, 224 scenes |
| a frame of the HUD at rest, the interface's own work | no managed allocation; no layout; no display list rebuilt | 0.24 MB a second on the main menu after the fixes |
| a country screen opened, already prepared | no frame over 25 ms (the `--perf` hitch line) | diplomacy's first opening held 400 ms before `DrawUnseen`; 25 to 31 ms for a technology folder |
| a row made | under 0.2 ms | row scenes of diplomacy some 48 ms for 150 rows; the engine's own list building 230 ms |
| the hold and the letting go, with every screen made | under 4 ms each | 4 to 7 ms after `FollowShown`; 70 ms before |
| a switch of theme or density with one country screen open | under 100 ms, once | - |
| a controller's handler | under 2 ms, reported over | - |

**Measure before believing any of them**, as the scenes taught: with the clock running and not only paused; a normal
start and not only a scripted one; and by a probe that does not cost what it measures.

## 20. Validation, the check and the tests

### 20.1 At load

Everything is checked as it is read, each report with its file and line, in the validation log
(`openhoi3_validation.log`, `logs.md`), through `CDiagnostics` as every reader's:

- a top-level key, a node kind, a key, a word, a token, a style, a template, a block, a parameter, a condition, a
  source, an action, an animation, an effect or a material **that nothing registers** - with the nearest names there
  are, as `built_in` reports a style;
- a value of the wrong type, a figure out of its range (held to it), an expression that does not parse;
- a window's elements: a name of the type's neither placed nor omitted, a kind that is not its `.gui` kind, an element
  kind given a name the type lacks, a name placed twice outside variants;
- a patch on a window, block or node that does not exist; a patch that replaces a window's root;
- a theme chain or a template that reaches itself;
- a `glass` or a veil inside a group (section 15.3); a `tint` on a picture that is no mask; a `window_motion` or a
  scene given to a declared window;
- a capability a file `requires` that the engine lacks;
- a shader that fails its check (15.4), each fault with its line and column; a material's parameter its shader does
  not declare or of another type; a shader that reads the screen inside a group.

### 20.2 `OpenHOI3.UiCheck`

A tool that needs no window, beside the savegame tool, in `tools/OpenHOI3.UiCheck`. It loads an install and a mod as
the client does (`mod=<name>`, or a player's folder as `savecheck.md` has it), resolves every declared window under
**every theme, every density and each of a list of screens** - 1920 by 1080, 1366 by 768, 2560 by 1080, 1680 by 1050
and 1280 by 1024, each at the interface scale of 1 and at the least, 0.5, the canvas stretched as the client's; `shapes=`
gives others (decided while building it: *Found while building UiCheck*) - and in every language the mod has words in,
lays each out, and reports as below. **The tool as built - its options, what it reads, measures and reports, and what
it gave - is `docs/uicheck.md`.**

| report | |
| --- | --- |
| missing | a name placed that the type lacks; a name of the type's neither placed nor omitted |
| does not fit | a text wider or taller than its room after its `fit`; a child that overflows its container; a `fill` with nothing left to take |
| too small | a text under `least_text` in the screen's pixels at that shape and scale; a hit area smaller than `least_hit` (a theme's `number`; 16) |
| cut off | a node, or part of one, outside its window's clip or the screen |
| overlap | two siblings' rectangles in a `free`; two hit areas of siblings without `over = yes` |
| not themeable | a colour or a bare length written in a window (section 8) |
| unused | a token, style, template or block nothing uses |
| differs | with `against=<theme>/<density>`: what changed place or size by more than a unit between two looks |

- **What the engine fills at run time the tool cannot know**, so a declaration gives it something to measure: `sample
  = "<text>"` on a `text` (where there is none, the `.gui` declaration's own text; where neither, the widest capital
  of its typeface times `sample_length`, 12), and `sample_rows = <n>` on a list. The mod's own labels are measured in
  every language the mod ships words for.
- **Text is measured from the typefaces' own files** - their advance widths and their pair kerning, read by a small
  reader in `Content/Gui` (`COpenTypeReader`) - without shaping, where the client asks Godot. The two may differ by a
  unit or two on a long line - more where ligatures form (`docs/uicheck.md`, section 4, measured); a text within two
  units of its room is reported as *close*, not as fitting.
- It writes its findings as lines, one each, and with `json=` as a file; it ends with a count and a non-zero exit
  where anything but *close*, *unused* and *not themeable* was found, so it can gate a pull request to the mod.
- `reference` writes `docs/uireference.md` from the registry (section 21) - with, for whoever arrives knowing them,
  a table of "in CSS / in the later Paradox GUI / here" for the words that differ.
- **If the *close* findings prove many**, the tool may shape text with the library Godot's own text shaping is built
  on (HarfBuzz, through its .NET package) - a reference of `tools/` alone, `lib/` untouched. Measure the difference
  first.

**In the client**, for what only live data shows: the developer switch `--uicheck` opens every declared window in turn
in the game given (`--load=`), under the theme and density chosen, lets each fill, and reports the same findings from
the rectangles actually laid out and the texts actually written, into the log. It is a run of the client: by the
rules for one (`CLAUDE.md`), and on the user's word.

### 20.3 Tests

By the library each tests, with fixtures written in the syntax and never lifted from a mod:

- `tests/.../Content/Ui`: the reader - every top-level key, layering by name, patches in order, each report of 20.1
  by its text; the registry - every entry has a schema, a capability and a version.
- `tests/.../Interface/Ui`: tokens through a chain and a density; a style through parents and states; a template with
  parameters and blocks; **layout as numbers** - each container's rule on small trees, rounding, `least` and `most`,
  boundaries; conditions; bindings and formats; a transition's and each ease's value at given times; hit testing
  through shapes and transforms; each of the check's rules on a tree made to break it; **the union of elements across
  patches**; a display list for a style, command by command.
- `tests/.../Lua`: a controller's handlers called for their events and for nothing else; a call that would read the
  game refused; a failing handler reported once.
- `tests/.../Docs`: `docs/uireference.md` is what the registry writes; `docs/enhanced-features.md` has a row for the
  folder, the settings' keys and every `openhoi_` name (the test that exists, `EnhancedFeaturesTests`).

What is Godot's - that a display list is drawn as it says, that an effect looks as it should - can only be looked at;
`--click` and a screenshot, with a control beside it, as for every screen.

### 20.4 Working on the files: reload on save, and the inspector

The port is the real cost of this design, and it is judged window by window, by eye (sections 2 and 23). A restart of
the client for each figure tried would be most of that cost. Two developer's tools, both for stage 0 or 1:

- **Reload on save.** The developer switch `--uiwatch` watches the mod's `interface/openhoi/ui/` (and its shaders)
  and, as a file changes, reads the files again and runs **the live switch's steps** (section 18): tokens and styles
  resolved again, parts and containers made again, **the elements kept**, every made window laid out, the shown ones
  painted. A file that fails is reported and what was on screen stays. A window whose *set of elements* changed is
  made again the next time its screen opens it, and says so. The machinery is section 18's, specified for another
  purpose; this is one more caller of it. It reads nothing while the hours run. (The later Paradox games are said to
  reload their interface files as they are saved - recalled, not read: Not established.)
- **An inspector.** In the client, drawn with the Dear ImGui that is already there, beside the interface's own
  inspector (`modwindows.md`, 6.9): the node under the pointer with **its file and line**, its rectangle and its hit
  area drawn over the screen, its states, and for each computed value **the token it came from and the layer -
  theme, density, patch - that gave it**; the surface's count of canvas items and buffers; the findings the check
  would report for the window as it stands. RmlUi's debugger is the model.

## 21. Adding a capability

The hard requirement: a new idea has a fixed way in. **A capability is one entry of one registry**, and the same
eight steps add any of them. Nothing is added any other way: no key read outside its schema, no special case for one
mod's window, no name of the renderer's in a schema.

### 21.1 What can be added, and where its code goes

| a new... | its declaration (`Content/Ui`) | its computing (`Interface/Ui`) | its drawing (`src/Ui`) | is written in a mod as |
| --- | --- | --- | --- | --- |
| container | `CUiKinds`: an `IUiContainerKind` schema | an `IUiArranger` (measure, arrange) | nothing | a node kind |
| part or widget | `CUiKinds`: an `IUiPartKind` schema | an `IUiPainter` writing display-list commands; a measure where it has a size of its own | nothing, unless it needs a new command | a node kind |
| display-list command | - | a command in `CUiDrawList` | its case in `CUiSurface` | never: only painters use it |
| key on an existing kind, or style key | the kind's or the style's schema | where it is read | - | a key |
| layer kind | `CUiLayerKinds` | an `IUiLayerPainter` | - | `kind = ...` in `layers` |
| value type, token group | `CUiValueTypes`, `CUiTokenGroups` | its resolving | - | a value, `@group.name` |
| state | `CUiStates` | who sets it | the element raising it, where it is the engine's | a block in a style |
| condition | `CUiConditions` | an `IUiCondition` (what it watches, whether it holds) | - | a key of `when` |
| source, format | `CUiSources`, `CUiFormats` | an `IUiSource` (a path to a value, and when it changed) | the screen publishing it, for a fact | `[source.path|format]` |
| action | `CUiActions` | - | its doing, through `CGuiContext` | a key of `press` |
| animation kind, ease | `CUiAnimations` | an `IUiAnimation`: what it sets at a time, as a pure function | - | `kind = ...` |
| effect | `CUiEffects`: its keys' schema | - | `src/Ui/Effects/C<Name>Effect.cs`, an `IUiEffect` | `effect = { kind = ... }` |
| material of the engine's | `CUiMaterials`: its name and parameters | - | a `.shade` file shipped with the engine (15.4) | `material = ...` |
| shading built-in: an input or a function | `Ui/Shading/CShadeBuiltIns`: its name, types, capability, version | - | its line in the writer; the uniform set in `src/Ui/Materials` where it is an input | a name in a `.shade` file |
| way a value's change is shown | `CUiChangeKinds` | an `IUiValueChange` (14.1) | - | `change = { kind = ... }` |
| marker on the map | `CUiMarkerKinds`: its name and its `data`'s fields | - | the engine placing it (`src/Map`) | `marker = { name = ... }` |
| thing that runs every frame | 21.4 | 21.4 | 21.4 | 21.4 |
| group effect | `CUiEffects` | its mapping of a point, for hit testing | its drawing | `group = { effect = ... }` |
| Lua function or handler | - | - | `lib/OpenHOI3.Lua/Global/CLuaUi` | `ui....`, a handler's name |
| axis beside theme and density | `CUiAxes` | its place in the tokens' order | the options' row's names | a top-level block, a `when` key |

### 21.2 The eight steps

1. **Say what it is for, generically.** One paragraph in this spec, in the section it belongs to: what it draws or
   does, its keys, their types, ranges and defaults, what it does at its limits. If it can only be described by
   naming one mod's window, it is not a capability yet: find the primitive under it. If it can be built from what
   exists - a style, a template, a canvas - it is a mod's file and not an engine change.
2. **Register it** in its registry in `lib/OpenHOI3.Content/Ui`, one class in its own file, with: its **name** as a mod
   writes it; its **schema** - each key, its type, range, default and whether it may be bound; its **capability
   name** (the name itself, unless it belongs to a family) and **the engine version that adds it**. From this alone
   the reader validates it, reports its unknown keys, and the reference lists it.
3. **Compute it** in `lib/OpenHOI3.Interface/Ui` with no engine: its measure, its arrangement, its display-list
   commands, its value at a time - whichever it has. A new display-list command is added only where no combination of
   the existing ones draws it.
4. **Draw it** in `src/Ui` only if step 3 could not: an effect, a material, a new command's case, an action's doing.
   This is the only step that may name Godot, and a painter never needs it.
5. **Test it** without Godot: its schema's reports (an unknown key, a figure out of range), its computing as numbers
   or commands, and, for the check, a rule if it can be got wrong in a way the check could see.
6. **Document it**: run `OpenHOI3.UiCheck reference`, which writes `docs/uireference.md` from the registry - every
   kind, its keys, types, defaults, capability and version; the test of section 20.3 fails until the committed file is
   what the registry writes. Add its paragraph of step 1 here, and a row in `docs/enhanced-features.md` where it gives
   a mod a new name beginning `openhoi_` or a new file.
7. **Use it once, for real**, in the mod's files, with `requires` naming it; check it with `UiCheck` under every theme
   and density, and in the client with `--click` and a control.
8. **Land it**: `docs/built.md`, the worklist, `changelog.md` for modders. A capability is never removed or changed in
   meaning; one that was wrong is kept, marked `superseded_by` in its registry entry, reported where used, and a new
   one added beside it.

### 21.3 Worked example: a meter of blocks

BlackICE's intelligence screen shows a country's spies as ten blocks, so many lit; its priorities as three. The
scenes draw each in their own `_draw`. Suppose `meter` had only `form = bar` and `ring`.

1. *What it is.* "`form = blocks`: `count` blocks in a row (1 to 64; 10), `gap` between them (`@size` or 2), each lit
   where its index is under `value` times `count`, rounded to the nearest; `colours = { lit unlit }`; with `partial =
   yes` the block the value ends in is lit in part." Generic: it names no screen.
2. *Register.* `lib/OpenHOI3.Content/Ui/Kinds/CUiMeterKind.cs` already has `form`; its word list gains `blocks`, and
   the keys `count`, `gap` and `partial` are added to its schema with their ranges and defaults, marked
   `capability = "meter_blocks"`, `since = <the next engine version>`. `value` is already bindable. Nothing else is
   needed for `count = 80` to be reported and held to 64, or `gaps = 2` to be reported as unknown with "did you mean
   `gap`".
3. *Compute.* `lib/OpenHOI3.Interface/Ui/Painters/CUiMeterPainter.cs`: for `blocks`, its measure is `count` blocks of
   the height's width where no width is given; its paint writes `count` rectangle commands, each in `lit` or `unlit`,
   and for `partial` a clip and one more. Existing commands suffice.
4. *Draw.* Nothing.
5. *Test.* `tests/OpenHOI3.Tests/Interface/Ui/MeterBlocksTests.cs`: a value of 0.34 over ten blocks lights three;
   0.35 lights four (the nearest, a half going up); `partial` clips the fourth at half; the rectangles' places at a
   width of 100 and a gap of 2, in numbers. `tests/.../Content/Ui/MeterSchemaTests.cs`: the two reports of step 2 by
   their text.
6. *Document.* The paragraph goes into section 10.2's `meter`; `UiCheck reference` adds the three keys to
   `docs/uireference.md` under `meter`, with `meter_blocks` and the version.
7. *Use.* In BlackICE's `interface/openhoi/ui/intelligence.ui`:

       requires = { meter_blocks }
       ...
       icon = { name = "spy_bar" as = meter form = blocks count = 10 colours = { @colour.lit @colour.off } }

   and `UiCheck mod=BlackICE` over both densities: at `compact` the ten blocks are narrower than `least_hit`? They take
   no press, so nothing is reported.
8. *Land.* A line in `changelog.md`: "Interface language: `meter` may be `form = blocks`."

The same eight steps, with step 4 doing the work, add an effect: `snow` is a schema in
`Content/Ui/Effects/CUiSnowEffectKind.cs` (its `amount`, `speed`, `colour`, `from`, `to`), nothing in `Interface`,
`src/Ui/Effects/CSnowEffect.cs` drawing it, a schema test, a row in the reference, and one use.

### 21.4 A capability that runs every frame

Nothing of a mod's runs every frame in this design, on purpose (section 19). The day something must - a canvas a
script paints each frame, a controller's `Tick` - it comes in by the eight steps and **brings these with it**, each
checked by whoever reviews it:

1. **It is opt-in by a key**, registered with a capability of its own, so a file that uses it says so in `requires`
   and the check can list every use.
2. **It runs only while its node is shown**, is in the animator's list only then, and leaves it when hidden.
3. **It runs by the wall's clock, unheld, and reads nothing of the game** - enforced as a handler's is: a class of the
   game's called from it raises a Lua error.
4. **It has a budget in its registry entry** (a time a call), is measured every call, and is named in the profile
   and once in the log where it goes over; a rate (`rate = 30`) below the screen's own where it can do with one.
5. **It allocates nothing in the engine for each call**: what it is handed is made once and reused, and its test
   counts the allocations of a thousand calls.
6. **A test shows a window at rest still costs nothing** without it.

The pipeline for it exists from stage 0: the animator's list is where it would be registered, and the display list is
what it would write.

## 22. The migration

### 22.1 What carries over, piece by piece

**The kit's helpers** (`tools/openhoi/ui/scene_kit.py`, and their copies):

| in the scenes | here |
| --- | --- |
| the constants `RED`, `LIT`, `REST`, `WHITE`, `DIM`, `OFF`, `GOOD`, `BAD`, `MID`, `WELL`, `TILE`, `SLOT`; `STENCIL`, `MONO`, `TEXT` | a theme's `colour` and `font` tokens |
| a generator's `M`, `GAP`, `AW`, `BW`, `CW`, `ROW_H`... | `size` tokens, and containers' `fill` |
| `_font`, `_words`, `_msdf`, the glyph warm-up | the engine's: typefaces loaded once, words localised at load, the drawing chosen by the engine |
| `_collect`, `el`, `_st`, `_txt`, `_plain`, `StateOf` | gone: elements are named in the tree and tell their surface; `codes = strip` |
| `_ease_lights`, `light`, `lit_names` | a style's `hover` and `transition` |
| `_r`, `_rect_of`, `_put`, `_fit_in`, `_lay_out`, `laid < 12`, `_columns`, `_list_width` | layout |
| `_cut` | `shape = { cut = ... }` |
| `_lay_plate`, `_plate`, `_lay_card`, `CardCatch`, `_soft_shadow`, `_shadow` | styles `page` and `card`: a `brushed` fill, lines, a shadow that takes no pointer |
| `_section` | the template `section` (12.1) |
| `_strip`, `_recess`, `_tile`, `_well`, `_slot` | styles |
| `_key`, `_key_for`, `_pm`, `_tool` | the style `key` and its children |
| `_switch`, `_stepper`, the options' `slider`, `field`, `tab`, `apply`, `back` | styles on `checkbox`, `button`, `scrollbar`, `edit` |
| `_rail`, `_cab_rail` | a list's `rail` |
| `_text`, `_width`, `_fit`, `_clip`, `_wrap`, `_rich_wrap` | section 9.4 |
| `_tone` | `codes = theme`; a `ramp` |
| `_chevron`, `_vchevron`, `_sign`, `_badge`, `_star`, `_counter`, `_arc_poly`, `_frame` | masks, in the mod's own sprite sheet, tinted; or a `canvas` |
| `_figure`, `_runs`, `_chars`, `_value`, `ROLL_TIME`, `ROLL_STAGGER` | `change = { kind = roll ... }` (14.1), its times a theme's tokens |
| `_flag` and the waving flag | `icon` drawn `own`, the `wave` material |
| `_sig`, `queue_redraw`, `set_process(false)` | the model of section 19 |
| `_notification` with a tween on `drop`; `openhoi_going` | `enter`, `leave` |
| `_mouse`, `_on_top`, `_quiet`, `Catch`, `mouse_filter` | section 16 |
| `Engine.set_meta('bi_...')` | one layout; facts where a fact is meant |
| `_make_tilt`, `_swayed`, `_cover`, `hud_tilt.gdshader` | `tilt = with_hud`; the `tilt` and `sway` group effects |
| the event deck (`_stack`, `bi_deck`, shuffle, seal) | the `deck` container; a named `animation` |
| the main menu's flat bar in a view, shown in perspective, with buttons laid over | the `lean` group |
| embers, searchlights, flak, tracers, snow, smoke | `effect` parts |
| `hud_iron`, `iron_slab`, `hud_tone`, `hud_print`, `tech_heads`, `hud_flag` shaders | the materials of 15.2, each a `.shade` file |
| `battle_marker.tscn`, `openhoi_battles`, `openhoi_place`, `openhoi_reach` | a `marker` (11.7) |
| the ports' search, the pages' data and `PageAct` | a controller; a page's `Show` and `Act` |

**The engine's pieces** built for the scenes:

| built | becomes |
| --- | --- |
| `CGuiListBox.Glides`, `ScrollFrom`, `ScrollToOffset`, `Filter`, `Resize`, the culling of rows out of view | kept: a list's `scroll`, `pin`, a controller's `Filter`, layout's sizing |
| `CGuiWindow.AddBeside` | kept: `place` (11.4) |
| `GoInPlace`, `EndGoingInPlace`, `HideGoing`, `ShowAgain`, `SceneGoing`, `Leave` | kept, reading the time from `leave` and not from a script |
| `CCountryView.DrawUnseen`, `FilledUnseen`, the builders' kept rows, the kept lists | kept: `prepare = at_load` |
| `CGuiWindow.FollowShown`, `ShowQuietly`, `Grips` | kept (`Grips` gives way to `grip` for declared windows) |
| `CHudTilt`, `CInterfaceMotion` | kept: the one plane (`CHudPlane`, `CUiPlaneMotion`), fed by `hud.txt` and no longer by a scene's meta - done 2026-12-22 |
| `CScreensBackdrop`, `Glass.gdshader` | kept: the backdrop, veils, the `glass` material |
| `CLedgerView.Page()` and its kin, an icon's `Lines`, a pie's `slices`, an icon's `colour`, `picture` | the statistics' gone, a `table` in their place (10.2); the rest an `icon`'s `as` |
| `CLobby.Majors()`, `ChooseMajor`, `LoadingSave`, the loading screen's `openhoi_line` | sources and actions of the lobby's and the loading screen's windows |
| `CTooltips`' `openhoi_tooltip`, `openhoi_tips_at`, `openhoi_view`; `CTooltipBox.MakeBackdrop` | a part's `tooltip`, a window's `tooltips`, the style `tooltip` |
| `interface/openhoi/sounds.txt` | kept |
| `CGuiWindowScene.cs`: `MakeScene`, hosts, `State`, `StateOf`, `CSceneState`, `HoldScenes`, the kept calls, `openhoi_ready` and the other hooks; `CWindowScene`, `CWindowSceneReader`, `CWindowScenes`; `CGuiContext.LoadScenes`; `CGuiObject.BareMeta`; every `IsScene` branch | **removed at the end** (22.4), but for the kept calls, which the actions of 13.5 use |

### 22.2 The order

**Stage 0 - the frame, with nothing to see.** The reader, the registry and its validation; tokens, themes,
densities; styles and layers; `row`, `column`, `grid`, `stack`, `free`; `label`, `rule`, `picture`, `spacer`, `key`;
the elements `button`, `icon`, `text`; the surface and the display list; `UiCheck` with *missing*, *does not fit*,
*overlap*; the reference written from the registry; **the shading language's reader, checker and writer, and the
material `brushed` written in it** - so the pipeline for shaders is there from the start and the first plate drawn
goes through it; the animator, with transitions and a value's `change`; **reload on save and the inspector**
(20.4), since every later stage is worked with them. The definitions stage 0 is written to are read: Clay's passes, Yoga's
measure and rounding, the flexbox loop and the CSS definitions (10.1, 9.2, section 7), and the refused shader is
tried (15.4). Tests throughout. No window of the mod's
changes.

**Stage 1 - three proofs**, each ended by the user looking and by the budgets of 19.2 measured:

1. **A confirmation dialog** (`DefaultDialog` and `DefaultConfirm`, today `dlg_yesno.tscn`: a veil, a card, two flags, a wrapped text, Cancel and a red
   OK, a rise in and a sink out). Small, used everywhere, and it proves the whole pipeline end to end - file to
   surface to press - together with `veil`, `enter` and `leave`.
2. **The leader window** (`leader_selection_panel`, its rows `leader_entry_land`, `_naval`, `_air`, its trait filter
   and the mod's search windows): lists, rows, `glide`, a rail, `columns`, a `box` of traits, the whole row a button,
   an `edit` box, a card beside a card. It proves rows by the hundred and what they cost.
3. **Diplomacy, at `default` and at `compact`** (`country_diplomacy` and the thirteen windows in and beside it): nested
   windows, `place` containers, the engine's own markers in a `free`, badges on end, a docked page (BlackICE's puppet
   chip), patches, and **the live switch** with the screen open.

If the third cannot be said without a special case in the engine, the language is changed before a fourth window is
ported, and this spec with it.

**Stage 2 - by family, the cheap and frequent first**, each a generator and its scenes retired together: the dialogs
and the events' and popups' cards (`deck`); the HUD - top bar, alerts, the bar under the minimap, the log, the
outliner and its rows (the `tilt` plane, the figures' `change`, 14.1); the remaining country screens, **one change at a time on
the dense ones** as the production screen taught - first the page as it is, then, alone, anything that would improve
it; the province view, the unit panel, the order of battle, the cards, the battle window; the orders windows; the
statistics and strategic warfare (the statistics' `data`); the options and the multiplayer menu; BlackICE's own pages
(their Lua kept); the loading screen; the tooltip; the battles' markers (`marker`). The rest of the engine's
materials are written as the windows that need them come up (`tone` and `print` with the first photographs, `wave`
with the dossier's flag, `glass` and `reads screen` with the first veil); **a mod's own `.shade` files are open from
the start** - the engine's are nothing else.

**Stage 3 - the front end**: the lobby, then the main menu, with `lean` and the atmosphere effects. If either
cannot be said, the language is changed until it can (section 21), or the framework is thought again - no scene is
kept for it. To learn that early and not at the end, **a sketch of the main menu's bar in a `lean` group - no art,
three keys that lift and take clicks through the mapping - is tried during stage 1**, beside the third proof.

**Stage 4 - the removal** (22.4).

For each window: the declaration is written; `UiCheck` is clean for it under every theme and density; its scene's
line is taken out of `scenes.txt`; the user looks at it beside a screenshot of the scene's; its `.tscn` is deleted in
the same commit as the last window of its generator, and the generator with it.

### 22.3 What the mod holds at the end

`interface/openhoi/ui/` - a theme file, a styles file, a templates file, a file a screen; the masks' sprite sheet and
its `.gfx` entry; `script/openhoi/ui/` - a handful of controllers; the pages' Lua as it is; `sounds.txt`, `hud.txt`,
`maplook.txt`, `frontend.txt` as they are. Gone: `interface/openhoi/scenes/` (224 scenes, 11.7 MB), `scenes.txt`, the
`.gdshader` files, and `tools/openhoi/ui/` (30 generators, 23,345 lines) - replaced by one line in the mod's notes:
run `OpenHOI3.UiCheck`.

### 22.4 What the engine removes at the end

Only once no window of BlackICE's `scenes.txt` is left **and the user says so**: `CGuiWindowScene.cs` but for what
22.1 keeps; the scene declarations' three classes and their reader; `LoadScenes`; the hooks `openhoi_ready`,
`openhoi_going`, `openhoi_page`, `openhoi_urgent`, `openhoi_dimmed`, `openhoi_leaving`, `openhoi_line`,
`openhoi_battles`, `openhoi_place`; the metas `openhoi_element`, `openhoi_size`, `openhoi_bar`, `openhoi_format`,
`openhoi_picture`, `openhoi_draws`, `openhoi_view`, `openhoi_tooltip`, `openhoi_tips_at`, `openhoi_tilt`,
`openhoi_reach`; every `IsScene` branch in the screens; `frontendlook.md`'s section 10, its
rows in `docs/enhanced-features.md`, and the test's list with them. The battle markers are a `marker` by then
(11.7). **After this a mod's `.tscn` is not read at all**: scenes are not supported beside the language.

**Removing the scenes takes a feature from any other mod that used it.** None is known to; it is an enhanced game's
feature and no departure from the original, so it needs no entry in `docs/compatibility.md`, but it needs a line in
`changelog.md` and the user's word.

## 23. Risks

| risk | what is done about it |
| --- | --- |
| **The port outweighs the language**: 23,000 lines of tuned layout said again, each window judged again | the three proofs first, with their cost counted; family by family; the old scene beside the new window until the user has looked; nothing "improved" during a port |
| **A window the language cannot say** | it is a gap in the language, closed by section 21 - never a scene; `free` and `canvas` meanwhile; stage 1's third proof is chosen to find this early |
| **The language grows without limit** | every entry registered, schemaed, versioned, tested and in the reference, or it does not exist; a mod's wish is met by a primitive |
| **Godot's limits shape the materials**: 16 per-instance uniforms, one material a canvas item, no word on a failed compile | the mapping is decided in 15.4, the checker counts and reports, a layer with a material has its own canvas item (19.1), and the failed-compile mechanism is tried before stage 0 relies on it |
| **A shading language of our own is a compiler to keep** | a strict subset, checked in `lib/` with tests, a thin writer; the engine's own materials are its first users, so a fault shows in stage 0; a file that fails falls back to a colour and says where |
| **The front end cannot be said, and there is no scene to fall back on** | a sketch of the leaning bar tried in stage 1, not left to stage 3 |
| **The check's text widths differ from the client's** | *close* findings; `--uicheck` in the client for the truth |
| **Two systems at once during the migration** | a declaration stands before a scene and the pair is reported; no new scene is written once stage 1 is passed |
| **A regression in speed** | the budgets of 19.2 measured at each proof, on an export, with the clock running |
| **The team's second objection only half met**: OpenHOI3 is still a Godot program | said plainly in section 5: the mod is free of it; the engine's seam is the display list, and `src/Ui` is small by design |
| **The look drifts** as it is said again | tokens taken from the kit's constants figure for figure; a screenshot of each scene kept until its window is accepted |
| **A theme nobody tests** | `UiCheck` opens every window under every theme and density on every change to the mod |

## 24. Decided, and what is still open

### Decided (2026-12-21, the user)

1. **Faces are built from building blocks** - the primitives of section 9 - wherever possible, declared by the mod.
   The engine has widgets only for what has behaviour of its own (list, scroll, view, deck, chart).
2. **Proved step by step**: the confirmation dialog, then the leader window, then Diplomacy at both densities (22.2).
3. **A live switch restyles in place** (section 18).
4. ~~**`auto` density is the default**, BlackICE's compact below a canvas 1600 wide~~ **Changed 2026-12-23, by the user**:
   the player chooses between `default`, which a new player has, and `compact`; on a canvas too narrow for them a compact
   one is had by itself, whatever is chosen, and the canvas is not shrunk under 0.75 (section 18). The interface's scale
   (`ui_scale`) stays its own slider.
5. **A larger-text axis: later**, by section 21.
6. **The least text size is 11 pixels of the screen** (9.4): the default of a theme's `least_text`.
7. **Every colour carries transparency**: `"#RRGGBBAA"`, `"#RRGGBB"` meaning opaque, `{ r g b a }` in 0 to 255 with
   the fourth optional (section 7, with how alpha composes with opacity and a window's fade).
8. **The files are `interface/openhoi/ui/**/*.ui`.**
9. **A shading language of our own**, not `.fx`, for new interface looks (15.4): in the pipeline from stage 0, the
   engine's materials written in it and shipped first. `.fx` translation stays for the original's effect files.
10. **No canvas painted every frame for now.** What matters is the way in for whatever is needed later: 21.4.
11. **Scenes will not be supported.** If the main menu or the lobby resists porting, the framework is rethought; no
    scene is kept. A window the language cannot say is a gap in the language to close.
12. **The battle markers get a declared kind of their own** (11.7).
13. **The older means are kept** for `.gui` windows - button looks (`buttons.txt`), `window_motion` and `window_view`
    (`windows.txt`), `built_in` styles, a page's `Fill`: this work adds to what is there.
14. **The options' rows for the theme and the density are the mod's to declare** (section 18).
15. **The user and this project write these files**: the whole interface is being reworked on this framework, which
    has to be optimised, solid and able to say everything the scenes achieved. There is no review by others to wait
    for before stage 0.
16. **A figure's change is a declared capability of any element** - roll, count, fade, pulse, lift, a flash by
    direction - as the top bar's rolling figures are in the scenes (14.1).
17. **A text held to the least size that still does not fit wraps** onto another line, its row growing; the check
    reports it, since a figure that has to wrap is a design to fix, not a layout to accept.
18. **Shaders end `.shade`.**
19. **The shading language's writer lives in `lib/`** beside its checker, as the effect files' writer does, tested
    line for line; compiling and binding its uniforms stay in `src/Ui/Materials`.
20. **`calm`** (14.1) starts at half a second and is set by eye at the top speed.

### Decided (2026-12-21, from the two researches the user approved folding in)

`blackice-art/research/scenes/SHADING-RESEARCH.md` and `WHEEL-RESEARCH.md`, both outside this repository.

21. **The shading language stays our own, and is defined as GLSL ES 3.00 function bodies less 15.4's list**, with
    SkSL and AGSL as its precedent. No existing standard or toolchain is adopted: the target is Godot's text, and
    what each toolchain adds is back ends this project does not have. No native dependency.
22. **Its gaps are closed** (15.4): `hash(float)`, `edge`, `screen_uv`, `param picture` with a blurred read,
    `blend`, `picture_pixel`, `picture_blurred`, `tint`, `exp2`, `log2`, `inversesqrt`, file-level `const`, the loop
    rule and its budget, reserved built-in names, `base` before the tint, `picture()` clear outside nought to one.
    With them the six engine materials are `.shade` files; the atmosphere of 15.1 is not promised as such.
23. **The mapping to Godot is the spec's** (15.4, 19.1): per-node values as packed per-instance uniforms, at most 16,
    counted by the checker; `flash` global; colours `: source_color`; integer hashes; the fade's varying written by
    the writer; a layer with a material or a blend on a canvas item of its own. `kind group;` with `content(vec2)`
    is reserved for group effects.
24. **No interface framework is adopted** (section 3): each fails the names contract, the licence, the library split
    or the one renderer. Definitions are borrowed, code is not.
25. **Layout runs widths before heights**, in Clay's order of passes; `IUiTextMeasure` takes a width and a mode; room
    under a least and a most is shared by the flexbox loop; edges are rounded, not sizes (10.1). (Overflow and the
    rounding's grid were then decided otherwise than first written: items 33 and 34.)
26. **`approach`** is the frame-rate-independent easing the first draft called a spring; `spring` is kept for a real
    one, not built (9.3). The standard set of eases whole, with `cubic_bezier` and `steps` (section 14).
27. **Tokens may name tokens; theme and density are two instances of one axis mechanism** (section 8). Less motion is
    listed beside larger text as a later axis (with item 5).
28. **Defined by reference**: colour mixing by CSS's `color-mix(in srgb)`, expressions by `calc()`, a shadow by CSS's
    box shadow, a gradient's angle by CSS's convention, a picture's `fit` by `object-fit` (sections 7 and 9).
29. **Added**: a patch's `add` (12.2); `figures = tabular` (9.4, 14.1); a `step` on a text's shrink (9.4); a `blend`
    key on layers (9.2); `clip = shape` as a registered cost (section 16).
30. **The display list is modelled on RmlUi's two-tier render interface** (19.1).
31. **Reload on save and an inspector in the client**, in stage 0 or 1 (20.4).
32. **A refused shader is noticed by a sentinel uniform, and worded by a logger** (15.4), both tried on 4.7.1.

### Decided (2026-12-21, the user, on the sources read)

`blackice-art/research/scenes/LAYOUT-SOURCES.md` (outside this repository): Clay's and Yoga's sources and the CSS
specifications read, confirming items 25 and 28 and correcting them where this says.

33. **Too little room: children shrink**, the widest first (Clay's rule), never under their least - a text's widest
    word, so a text in a row may wrap; only what still does not fit is reported. The first draft's "never shrink" is
    gone (10.1).
34. **Edges are rounded to the screen's pixels**, after the canvas's stretch and the interface's scale, a half going
    up, so edges and lines are crisp at every scale. **A mod may say otherwise for a part**: `snap = pixel | unit |
    none` on any node, style or layer; what is moving is drawn unsnapped and snaps at rest (10.1).
35. **Colours mix premultiplied by alpha, as CSS's `color-mix(in srgb)`** - in expressions, transitions, gradients
    and ramps alike; `lighten` and `darken` are ours, towards white and black with the alpha kept (section 7).
36. **A shadow's spread on a cut corner** grows the shape outward with the cut kept the same length; spread floored
    at nought; an outer shadow cut out of the shape itself, as CSS (9.2).
37. **From CSS, for layers**: a gradient's `from` at its starting point (the bottom at nought degrees); a picture's
    `fit` gains `none` and `scale_down`; `contain` and `cover` centred, `cover` cut at the shape (9.2).

### Still open

Nothing.

### Found while building stage 0

`lib/OpenHOI3.Content/Ui`, 2026-12-21. Where the text above proved unreadable or silent; each is how it is built, to
be confirmed or changed.

- **`params = { index title note = "" }` cannot be read** (12.1): the original's syntax takes a bare word among pairs
  for a key missing its `=` (`clausewitz.md`, section 2). Built: `params = { index title }` for what a use must give,
  `defaults = { note = "" }` for what it may. A `$name$` neither declares is a fault that fails the template.
- **"Reported with the version that has it"** (section 6) can be said only of a capability the engine has a row for;
  of one it has never heard of it says that it is not its own. A published list of capabilities by version would close it.
- **A file whose `requires` fails** leaves out its windows, styles and templates - and, built so, its patches and
  markers, trees that may use what is missing - as if they were not written: a layer behind may still give those names
  (BlackICE's window under a submod's), where the text reads as if the `.gui` declaration always stands. Alike with one mod.
- **One key, several meanings, read as the union of their words and types**: `align` (a container's children, a child
  against its parent, a text's words - a `row` inside a `column` says both with one key), `size` (a text's figure, a
  `free` child's `{ w h }`), `at` (a `free` child's place, a picture's fit point), a button's `fit` (its picture's or its
  words'), a `deck`'s `shown` (a count) beside every child's (yes or no). `Interface/Ui` must say which wins where both apply.
- **`place` is a window's key (11.3) and an element (11.4)**: in a window's own block it is the key; a `place` element
  stands inside a container. **A `positionType` is declared at the top level of the `.gui` files**, not in a window, so
  a `place` binds one of those and is not among a window's names to place or omit.
- **A `when` on a node holds the node's keys** beside its conditions (13.2's badge, `turn = -90`), set while they hold,
  though 13.2's text says only that the node is there while it holds; a style's `when` addresses its layers as a state does.
- **Where some things are written**, unsaid and built so: a style's own state `state = { name = pinned ... }` (17.2); an
  ease a word, or `{ cubic_bezier = { x1 y1 x2 y2 } }` or `{ steps = n }`; a ramp a theme's repeatable `ramp` key; an
  animation or change written under its kind's name is of that kind (`together = { flash = { ... } }`), and
  `flash = @colour.x` takes a colour alone; a theme's style with `parent = <its own name>` inherits the next of that name
  behind it, the theme's chain then the top level; of two themes saying `default = yes` the frontmost is taken, the
  other reported.
- **21.3's example spans two kinds**: step 2 changes `CUiMeterKind`, step 7 writes `form = blocks` on an `icon` drawn as
  a meter. Built: the icon takes the meter's keys from the one place, so the rows reach both. A word added to an existing
  key later than the key needs its own version (`WordSince`), which step 2 does not name.
- **Every entry is registered as of 1.1.0**, though `Interface/Ui` and `src/Ui` build none yet, so `requires` cannot
  tell a capability specified from one drawn. Proposed: a row whose computing or drawing is not built takes a later
  `since` until it is.
- **Not given here, left open**: the group effects' keys (15.3: registered with none); a `marker`'s fields (taken as
  `attacker_flag`, `defender_flag`, `share`, `going`, `player_in`); the parameters of the engine's materials but
  `brushed`'s (any is let through to the shading check). A patch's `set` keys are checked by name against the node's
  kind, their types when `Interface/Ui` applies them; a token alias that closes a circle depends on the chain chosen,
  and is `CUiTokens`' to report.

### Found while building the shading language

Stage 0's reader, checker and writer (`Content/Ui/Shading`) and `brushed` (2026-12-21). Every written text below was
compiled by Godot 4.7.1, headless (the dummy renderer, which parses and reports as the others do): `brushed` with no
param and with every param set for each node, a file using every built-in and every head line, both other blends, and
the statements' forms - each compiled, and each listed the sentinel. Not seen in a windowed renderer.

- **Godot allows its fragment built-ins in no other function.** `UV`, `TEXTURE`, `TEXTURE_PIXEL_SIZE`, `SCREEN_UV` and
  `FRAGCOORD` are refused in a function of the shader's own (`TIME` is not); `TEXTURE` handed as a sampler argument
  raises an internal error. So the writer makes `uv`, `at`, `edge`, `base` and `screen_uv` in `fragment()` and hands
  each to every function that reaches it, as parameters it adds; and **the layer's picture is read from a uniform of
  its own, `ui_picture`**, its frame in the sheet a node's own value. For `src/Ui/Materials`: still one compiled
  shader for each file, but one material for each picture it is drawn with; and the layer's rectangle is drawn with
  UVs nought to one over it.
- **Godot's constructors and operators are not all GLSL's**: no `mat2(a, b, c, d)` (written as its columns), no
  `mat2(m)` (refused - an assignment copies), no `^^` (written `!=`, the same between bools). A vector made from
  whole numbers has them written `float(...)`. The language takes the forms both read alike: a scalar constructor
  takes one scalar; a matrix one number, its columns or all its numbers.
- **15.4's packing does not add up, and leaves out what the tail needs.** "`size`, `pixel` and `seed` one; `changed`
  rides with them" is five numbers in four; and the shape's edge needs **the shape** (each corner's cut, a round as
  minus its radius - four numbers), `base` needs **the fill's colour** and **the picture's frame**, `tint` its colour.
  Built: what a file uses, widest first, each into the first four-number slot with room (`CShadeInstancePacking`);
  size, pixel and shape always (two slots). `brushed` takes 4 slots, 8 with every one of its params set for each node.
- **Which params are a node's own is the material's use, not the file's**: the checker is given that set and counts
  it; the material's reader has to check each use again with its own.
- **`flash` as a global uniform**: Godot has a global uniform declared in the project's settings or added by the engine
  (`GlobalShaderParameterAdd`). The dummy renderer compiled a shader naming one that did not exist; a windowed one is
  not tried. The engine adds `ui_flash` before the first material is compiled either way.
- **The written text's names**: the file's own begin `s_`, the writer's own `ui_` - neither meets a word of Godot's or
  the other - and the sentinel is `openhoi_ok`, as decided.
- **Where the engine's materials live** ("beside its other resources"): built as `ui/shaders/*.shade` at the
  repository's root, beside `fonts/` - a proposal. An export takes a file Godot does not import only by its include
  filter, so `*.shade` has to be added there when the client first reads them.
- **A param's default given as a token** (`param vec4 band = @colour.accent;`) is not in 15.4's text: built as
  allowed for numbers and colours, left for the material to resolve, the uniform written without a default.
- **The "has" table and "GLSL ES 3.00 less the list" disagree** on what neither names. Built: `switch`, `%` (undefined
  on negatives in GLSL ES 3.00), the bitwise operators, indexing, an assignment or `++` within an expression,
  overloading the file's own functions, a function returning nothing, a prototype and a name shadowing another
  (Godot refuses some) are refused, each with a message; `break`, `continue`, `++`/`--` and the operator assignments
  as statements, and `^^`, are allowed. `shade 1;` with a semicolon and `kind surface;` are read.
- **The budgets' "in all" defined**: a loop of n turns counts n times its body's turns (one, where the body has no
  loop); loops one after another add; a branch counts its dearer side; a call counts what the function costs. Reads
  are counted the same way. A loop over 256 by itself is reported once, at the loop.
- **Defined where 15.4 said "the engine's"**: `hash` is a 32-bit integer mix of the float's bits (minus nought as
  nought), its upper 24 bits over 2^24; `noise` value noise over it; `edge` the least of the four sides' distances and
  each corner's cut or round; the edge antialiased over one screen pixel; `picture_blurred` and `screen_blurred` read
  the mipmap level of so many pixels, so both samplers are mipmapped.
- **Capabilities, for the registry**: `shade` (the language, `uv`, `at`, `size`, `pixel`, `time`, `base` and GLSL's
  functions), `shade_seed`, `shade_states`, `shade_changed`, `shade_edge`, `shade_tint`, `shade_picture`,
  `shade_flash`, `shade_screen`, `shade_noise`, and `shade_group` reserved; each built-in's version is the language's,
  1. `CShadeBuiltIns.All` is the table `CUiRegistry` includes.
- **Not checked**: that Godot's `TIME` rolls over after an hour by default (`rendering/limits/time/time_rollover_secs`),
  which "seconds by the clock on the wall" would then mean.

### Found while building Interface/Ui

`lib/OpenHOI3.Interface/Ui` (2026-12-21), the folders `Tokens`, `Conditions`, `Bindings`, `Tree`, `Styles`, `Shapes`,
`Layout`, `Motion`, `Hits`, `Draw` and `Check`. Where the text above proved silent or wrong; each is how it is built, to
be confirmed or changed.

- **Names section 5 gives were taken.** `Content` already has `CUiTokens` (a block of tokens as written), `CUiAxes` (the
  registry's rows) and `CUiAnimation` (a declaration); `Interface/Ui`'s are `CUiLook` (the tokens resolved for one context
  of each axis), `CUiAxisContexts` and `CUiAxisContext` (the axis mechanism), `CUiAnimationPlay`, and `CUiRgba.Mix` for
  section 7's `CUiColour.Mix` (`CUiColour` is the colour as written, whole numbers). The painter is `CUiDrawListBuilder`.
- **21.1's interfaces are not built** (`IUiArranger`, `IUiPainter`, `IUiLayerPainter`, `IUiCondition`, `IUiSource`,
  `IUiAnimation`, 14.1's `IUiValueChange`): each kind is a case of a switch in the one class that computes its family. A
  new kind is that case and its test; the interfaces come the day a kind needs one outside this library.
- **The order of resolution, generically**: for each axis in the registry's order, its chosen context's chain root first,
  then that axis's contexts of the chosen name given inside every earlier axis's chain, root first - 8.3's order for
  theme and density, and a third axis's with no new machinery. Where several densities' `below` are over the canvas's
  width, the least `below` is taken. A name not declared takes the default.
- **Stand-ins not named in 8.2**: nought for a `number`, no motion for a `motion`, 16 for a `text`'s size. A colour token
  of the wrong group, an expression's division by nought (CSS: infinity) and an anchor not known are reported once and
  come to magenta or nought. `clamp(x, low, high)` is `max(low, min(x, high))`, the low bound winning where they cross,
  as CSS's. **An expression that holds a share or measures from `parent`** is worked out on the way down, as a share is.
- **A style's order** (9.3 says only that later state blocks stand before earlier, `disabled` before all): the chain's
  keys root first, layers merged by name; then the node's own keys (its words', `opacity`, `pad`, `snap`, `change`); then
  the chain's `when`s that hold; then the states, each in the place its block first stands along the chain, its blocks of
  the whole chain merged root first, `disabled` last. So a hover lights a node that set its own colour, and a child's
  `hover` changes its parent's where it stood. A state's layer `kind = none` takes the layer away; a state naming a layer
  the chain has not is passed over (reported at load).
- **The keys of several meanings** (*Found while building stage 0*): on a node that writes words (its kind takes `as`),
  `align` is its words' - `start` and `end` as left and right - and it stands where its parent's `align` puts it; on any
  other leaf `align` is where it stands itself; on a container, its children's. `size` of one figure is the words'; a
  pair, the node's box. `at` is a place only in a `free`; elsewhere a picture's fit point, and a picture layer's always.
  `fit` by its word, the words' and the picture's being apart. `shown = no` leaves a node out; a `deck`'s figure is the
  deck's.
- **A `when` on a node** (13.2): one of conditions alone says whether the node is there; one that also holds keys sets
  them while it holds and leaves the node there - the faction badge stands either way and is turned for frame 1.
- **The tree**: a filled hole stays a node, drawing nothing, its children laid out as its parent's, so a patch may still
  name its block; a window's root is the window, holding its several nodes as a stack; a window inside a window is made
  from its own declaration, the placement's keys before the declaration's, and that window's patches applied to it.
  **A `use`'s keys that are no parameter** (`height`, `col`, `style`) are set on the template's root, several roots put in
  a `stack` that takes them. **A parameter's value is read again as its key's type** (`Content/Ui/Values/CUiParamText`,
  added for this: bare first, then quoted); inside a block of keys (a `hit`, a `when`) it stays as written.
- **Patches** (12.2): the task's "remove" is 12.2's `hide`, built so. `replace` of a container puts the new nodes in its
  place, one new node taking the block's name; of a hole, its children. A patch on a template applies to each use as it
  is made. Two elements of one name once patches are applied: the second reported and not built.
- **Layout's defaults the text left open**: across a direction a child stands at the start (Clay's), not stretched (CSS's
  default) - `align = stretch` or `width = fill` widens it. A text's `fit` is `wrap` where none is given, so a text in a
  column wraps. A `spacer` fills both ways; a `rule` fills across and is one unit high. A `scroll` lays out as a clipping
  column (a row for `axis = across`, a stack for `both`); a window, a `group`, a `deck` and a `view` as a stack; a
  `place` as the container its `as` names, a `free` where none. A `free` child that says no place takes its `.gui`
  declaration's rectangle, and its size where it gives none; `at` from a point puts the child's own upper left there.
- **Widest-first shrinking defined**: each round the widest come down to the next widest, or by their share of what is
  still short, whichever is less. Clay's own loop shares over every child that may shrink and finds the next widest only
  once the widest has been met in the children's order - not what 10.1 means, not copied. What shrinks: `fit` and `fill`
  children; a `fill` starts from its least, and the flexbox loop runs only where there is room to spare.
- **Decision 17 against `least`**: a `shrink` that reaches the least size in the screen's pixels and still does not fit
  wraps; one stopped by a mod's own `least` above that floor is cut with an ellipsis. An `ellipsis` or a `clip` text raised
  to the floor that then does not fit wraps too; an `overflow` never does. A text's least is its widest word whatever its
  `fit`.
- **`snap = none` between neighbours**: an edge it shares with a snapped neighbour in a row or a column takes that
  neighbour's rounded edge. A text's box is rounded outward on all four edges. Layout gives both rectangles, `Rect`
  snapped and `Exact` not; the painter draws a node its motion is moving at `Exact` unless `moving = snapped`.
- **Grids**: a child whose `col` stands before the cursor starts a new row; rows are as high as their highest child
  unless `rows` gives them; a `columns` set's `align` (`left`, `centre`, `right`) sets each cell's child across it.
- **A window's place** (11.3), `CUiWindowPlace`: two edges stretch it, an edge and a size or `centre` and a size place
  it; an axis its place does not size is as large as layout makes the window; a share is of the screen.
- **Motion's own figures**: an approach has arrived at 0.999 of the way; a `spring`, not built, moves as an approach of 12.
  A `drop` comes from the top, a `rise` from the bottom and a `slide` from the left where nothing is said, a bare figure
  being so many units that way; `fade` and `scale` go nought to one coming and one to nought going; a part of a
  `sequence` not yet begun holds where it starts; a `pulse` loops unless told; a `flash` is lit at once and let go over
  its time. A `change` with no time takes a quarter of a second; a `pulse` grows by 1.1, a `lift` raises by 2; `pulse`
  and `lift` go out and back along half a sine. A roll sets the old and new texts against each other from their ends, a
  character counting as landed once past half its turn when a change restarts from what is on screen. Under `calm` the
  flash is held at full until the figure has stood for `calm`, then let go over the flash's time.
- **A number in a text** (14.1): a separator between thousands is a comma, an apostrophe or a space with exactly three
  digits after it; a decimal point is a full stop; `k`, `K` and `M` are taken only where no letter follows, so "12 km"
  and "5 Men" are not shortened. A `count`'s figures between take the new text's decimals, separator, plus and suffix,
  and its colour; it ends on the screen's text to the character.
- **Hits**: an element, a `key` and a `field` take a press; a container with a style swallows the pointer; a part
  without (a label, a picture) takes none. A free child's `turn` and a style's lift and scale move the area as they move
  what is drawn. Overlap is tested on the outlines, all convex.
- **Drawing**: the list writes a part's words always and an element's only where it is drawn `face` (`draw` is `face`
  where a style is given, `own` where none), an element drawn `own` or `both` drawing its own words and picture. A
  `glow` is a shadow command of no offset whose blur is its reach and whose side is given; a `bar` stands at the left,
  two units wide, where nothing is said; a `line` along a side runs between that side's cuts, `inset` and half its width
  inside the shape. Inside a `group` the children's alphas are not multiplied by the group's opacity, which the group
  applies once. A meter's lit colour is the words' and its unlit clear where `colours` gives none; a ring is ours, two
  thirds hollow. A roll's characters are drawn one text run each, placed by the measure's advances.
- **The check** (20.2): *close* is within 2 units; `least_hit` 16 pixels where a theme gives none; *left out* is judged on
  the union of every variant; *hit not drawn* compares an element's area with where the engine says it takes the pointer,
  which the client and the tool must hand it; *blur in a group* is a veil, or a material that reads the screen - the
  engine's by the registry, a mod's by its shader's head - inside a `tilt`, `lean` or `fade` group or a window on the
  HUD's plane. Each rule is a function of a window laid out (`CUiLaidWindow`).
- **Registry versions** (the proposal of *Found while building stage 0*, taken): `CUiVersion.Later`, 1.2.0, is the version
  a row waits at while its computing or drawing is not built; 1.1.0 is a row `Interface/Ui` computes. At 1.2.0 now: every
  action (13.5's doing is `src/Ui`'s), every effect of the atmosphere and of a group, the marker kind and the top-level
  `marker` and `effect`, the materials but `brushed`, the kinds `scroll`, `view`, `deck`, `group`, `field`, `canvas` and
  `effect`, and the keys `states_of`, `tooltip`, `on_press`, `press`, `shortcut`, `walk`, `each`, `key`, a window's
  `layer`, `veil`, `grip`, `tilt`, `tooltips`, `prepare` and `controller`, a list's `scroll`, `rail`, `row_height`,
  `columns`, `fill` and `pin`, a box's `from`, an icon's `as`, a place's `item`, an edit's and a field's `hint`, and the
  shading built-in `content`. A file that uses one is told it came in 1.2.0, and one that `requires` it keeps the
  original's windows. The shading built-ins' versions are their language's, language 1 being engine 1.1.0
  (`CUiVersion.OfShade`); `CShadeBuiltIns.All` is now the registry's `ShadeBuiltIns`. The specification's own examples
  read clean on a 1.2.0 registry, as their tests now read them.

### Found while building src/Ui

`src/Ui` (2026-12-21): `CUiClient`, `CUiBuilder`, `CUiSurface`, `CUiCanvasPainter`, `CUiAnimator`, `CUiInspector`,
`CUiWatch`, `CUiCheckRun`, the measure, the typefaces and the pictures answered from Godot, the engine's shadow and mask,
and `Materials/`; and, engine-free and tested, `Interface/Ui/Draw/CUiCanvasPlan`. Where the text above proved silent or
wrong; each is how it is built, to be confirmed or changed.

- **The client cannot be run headless to its main menu or a game**: the loading screen waits for frames drawn
  (`RenderingServer.FramePostDraw`), which the dummy renderer never sends. So **`--uicheck` runs alone** (20.2 had it "in
  the game given"): in place of the main menu and any game it reads the words and the interface files on the main
  thread, makes every declared window by its name as a screen does, under every theme and density in turn by the live
  switch, and reports what it built, laid out, drew and found, then quits - 1 where a window was not built from its
  declaration, a switch made or freed an element, or a finding is more than a note. Nothing fills the elements there, so
  it also does what a screen and the pointer would - each text written, each button hovered - then sets them back and
  waits for rest; reads the files again with the window up; and tries a refused shader (below). Its run of the dialog of
  22.2 is the stage's proof. In a game, as 20.2 has it, it is not built.
- **Godot 4.7.1 compiles a shader when its uniforms are first asked for, not as `Shader.Code` is set** (headless,
  2026-12-21; 15.4 step 3 has it at the setting): the logger listens until `GetShaderUniformList()` has answered. Godot
  names the line where it noticed the fault - after a missing semicolon, the next statement's - which the writer's map
  takes to the file's (`brushed` broken on purpose: written line 75, the file's 27, "Expected a ',' or ';'").
- **What a canvas item draws** (19.1), worked out with no engine (`CUiCanvasPlan`): a run of plain commands one item; a
  material's layer, a shadow or glow, and a mask each an item of their own; a run of one other way of blending one item;
  and a group item for each clip, transform and `group`, holding what is drawn under it - each item drawn in its parent's
  order. **Patched**: two plans of one shape are compared item by item, and only an item whose commands are not the very
  commands it had is cleared and drawn again; a group whose transform, clip or opacity moved (a lift easing) is set again,
  not made again; a clip or a transform where there was none, or another count of items, makes the whole again.
- **The elements are Godot's controls over the surface**, the surface the window's first child: an element drawn `own`
  stands over every face, a later node's too, and a node's `order` and `turn` neither reorder nor turn an element's
  control. One drawn `face` is made bare as a scene's bare element is - built at no opacity, marked `openhoi_bare`.
- **Pushed, by hooks on the elements** (13.1, 19.1): `CGuiObject.Surface` is told by a button's look (hovered, held,
  disabled, greyed), its frame, its being chosen and its words; a text box's words; an icon's frame and fill; a change
  of greying; and Godot's own signal of being shown or hidden. The surface compares in the animator's turn, after the
  screens: other words, or another shown, lay the window out again; other states ease its face. The animator stands at
  the tree's root, processed always, its priority after every screen's, and is not processed at all at rest (shown by
  `--uicheck`: after a write and a hover were set back and the motions ended, it advanced nothing).
- **The hit area**: a button of a declared window takes the pointer by its hit area (`CGuiObject.HitShape`, the shape
  drawn, `hit = parent` and `grow` with it); any other element by its rectangle, as ever. The surface takes the pointer
  only over the mod's own `key` or `field` and a styled container that swallows it - never over an element's area, which
  the element's control has - so the map is clicked through the rest.
- **An element that writes no words yet is as large as its `.gui` declaration**, the layout builder's rule - and that is
  the size it was **made** at, not the one layout last gave it, which fed each layout's result into the next and grew a
  plate by its pad at every switch (found by the proof). So the original dialog's empty title is 500 wide; the proof's
  window is 540, and a screen's title fits it.
- **A window's size and place**: laid out first at the canvas's size, placed by its `place` - where none, at its host's
  corner, as large as it lays out - and laid out again at the size the place gives it where it gives one. That size is
  what a list counts a declared row by (`CGuiWindow.DeclaredSize`, in `MoveTo`). A declared window is not dragged: its
  `grip` is not built (section 16).
- **A window placed in a declared window and declared itself** is inlined into the outer tree by `Interface/Ui`: its
  `CGuiWindow` is made, holding the elements the outer tree places of its type, laid out and drawn by the outer surface
  (`CGuiWindow.LaidBy`); one with no declaration of its own is built from its `.gui` file and placed as an element.
- **Words**: a typeface is drawn at whole sizes, Godot's font size being whole, and measured so; a text token's `size`
  is taken as that size in units (8.1's "the capital's cell" is not otherwise defined). Lines are broken by the same
  greedy breaking the measure uses. `codes = keep` takes the original's shared `colorcodes` table (a declared text is in
  no font of the files, so no font's own table), `theme` a `colour.code_X` token, `strip` takes them out. An ellipsis
  and a `clip` cut by characters. A tabular digit is centred in the widest digit's advance.
- **Fills**: a polygon is drawn plain and Godot draws it unsmoothed, so each edge that is neither across nor down - a cut
  corner - is smoothed by a line one screen pixel wide along it. A gradient is vertex colours, each the premultiplied mix
  at its point, interpolated straight between: exact where the two colours' alphas agree.
- **The shadow** is the engine's `UiShadow.gdshader`: a Gaussian of a deviation of half the blur, by the error function
  of each pixel's distance from the shape's edge - exact along a straight edge, a corner by its distance rather than the
  two-dimensional blur, so "within 5%" is not established at a corner. A glow from a side is kept outside that side. A
  mask is `UiMask.gdshader`.
- **Materials**: compiled once for each file and each set of parameters its layers set for each node (the layer's own
  keys); `tint` is the layer's own (`CUiDrawMaterial.Tint`, added for it); `flash` is set by the front end's lightning in
  any frame it changes; `changed` is the flash's strength while a change plays, negative for a fall - an approximation of
  15.4's "falling to nought over its change's time", which `CUiValueChange` does not give; a file that reads the screen
  relies on Godot's own copy of what is behind, not tried.
- **The scale of a pixel** headless is 1: the dummy window is of no size that means anything (its canvas 1920 x 1920).
- **Not built, each said once in the log when met**: `clip = shape` (cut at the bounding rectangle), the group effects
  (drawn as they are, at the group's opacity), the `overlay` and `mask` blends (laid on by mixing), a `cover` picture cut
  at a shape that is not a rectangle (cut at the rectangle), a style's sound given as a file (the game's own sounds by
  name are played), a `key`'s actions, facts, a page's data and an `each`'s item. Nor a window's `enter`, `leave` and
  `change`, a node's `animate`, what a screen makes at a `place`, a shield, the states `urgent`, `focus` and `open`, a
  window's `open` and `close` sounds and `once`.
- **Registry versions**: those rows, computed and not drawn, now wait at 1.2.0 with the rows *Found while building
  Interface/Ui* moved there - `enter`, `leave`, `change` (a window's), `animate`, the kinds `place` and `shield`, the word
  `shape` of `clip`, the words `overlay` and `mask` of `blend`, the conditions `fact` and `data`, the sources `data`,
  `item` and `fact`, the states `urgent`, `focus` and `open`, and a style's sounds `open`, `close` and `once`. **Drawn
  at 1.1.0**: the containers `row`, `column`, `grid`, `flow`, `stack`, `free`; the parts `label`, `rule`, `picture`,
  `spacer`, `key`, `meter`, `use`; the elements `button`, `checkbox`, `icon`, `text`, `edit`, `list`, `box`,
  `scrollbar`, `window`; every layer kind and the `mix`, `add` and `multiply` blends; shapes, states `hover`, `held`,
  `disabled`, `chosen`, `checked`, `empty`; transitions and every kind of a value's `change`; tokens, themes,
  densities, the conditions and sources left; the material `brushed` and the shading language's built-ins.
- **Section 18's settings and the options' rows are not built**: `ui_theme` and `ui_density` would be `openhoi_settings.txt`'s
  (`Content/Settings`), outside this piece. The live switch is (`CUiClient.Choose`), reached by the inspector and by
  `--uicheck`; a density had by the canvas's width is, and a change of the canvas's width restyles.
- **The inspector's key is Ctrl+Shift+U** (proposed). It shows 20.4's node under the pointer with its file and line, its
  rectangle and hit area drawn over the screen, the words laid out, each key of its face with where it came from, each
  token it names with the layer that gave it, the surface's commands and canvas items, the elements built, and the
  check's findings; it chooses the theme and the density live and reads the files again.
- **`--uiwatch`** watches each layer's `interface/openhoi/ui/` and reads the files again on the main thread a quarter of
  a second after the last `.ui` or `.shade` written. A window whose new declaration fails, or places other elements, is
  kept as it was and says so (20.4).
- **Seen in the client only headless**: no frame of a declared window has been looked at by eye; the proof is the
  display list, the canvas items and the findings `--uicheck` prints. The run also prints the dummy renderer's own
  error on every button's translated `buttonstate.fx` material ("custom_samplers"), which is the engine's button look
  under that renderer and not this work's.

### Found while building UiCheck

`tools/OpenHOI3.UiCheck` and `lib/OpenHOI3.Content/Gui/COpenTypeReader` (2026-12-21; `docs/uicheck.md`). Where the text
above proved silent or wrong; each is how it is built, to be confirmed or changed.

- **The shapes are screens, not canvases.** 20.2's list - 1440, 1728, 1920 and 2560 wide by 1080 - took the canvas to be
  1080 high always. The client's stretch (`canvas_items`, aspect `expand`) keeps the base of 1920 by 1080 whole and
  widens or heightens it: a 4:3 or 5:4 screen gives a canvas 1920 wide and taller than 1080 (1920 by 1440, 1920 by 1536),
  so a canvas 1440 or 1728 wide by 1080 is never met at a scale of 1. And the screen's own pixels matter apart from the
  canvas: 1366 by 768 is the canvas of 1920 by 1080 at 0.711 of a pixel a unit, where `least_text`, `least_hit` and the
  rounding of edges come out otherwise. **Taken**: 1920 by 1080, 1366 by 768, 2560 by 1080, 1680 by 1050 and 1280 by
  1024, each at the interface scale of 1 and at the least, 0.5 - ten looks a theme, a density and a language.
- **The exit**: 2 where the files' reading reported anything (20.1) or a look reported a token no layer gives; 1 where a
  finding but a note was made; 0 else. A name of the type's neither placed nor omitted is reported at load
  (`CUiElementCheck`), so it ends the run 2, and the tool also lists it as *left out* under its window. **Missing is never
  the tool's**: a name the type lacks fails the window at load (11.1), and a window that failed is built from its `.gui`
  declaration and not opened.
- **Close only where something else sized the room.** A text as wide as its words want (`fit`, the default) has its words'
  width for its room and was *close* everywhere; now *close* is a text whose room a fixed width, a fill or its parent gave
  it (`CUiCheck.Fits`).
- **Wrapped at the floor, defined.** Pass 3 marked a wrapping text raised to the least size as wrapped wherever it took
  more than one line - a paragraph that wraps at its own size too. Now: where it takes **more lines than at its own size
  in the same room** (`CUiLayout`). A single word raised and still wider than its room is *does not fit*, not wrapped.
- **`least_hit` is for what a player presses**: 20.2 says a hit area, and every element takes the pointer (*Found while
  building Interface/Ui*), so a text or an icon 12 high was *too small*. Now judged for a `button`, `checkbox`, `edit`,
  `scrollbar`, `key` and `field` alone (`CUiCheck.Sizes`); the hit table is as it was.
- **Hit not drawn, in the tool**: where the engine places an element is the box layout gave it (section 5's
  `CUiBuilder`), so the rule compares that box with the drawn shape's hit area - a style's lift, scale or turn, or a hit's
  `grow`, moving one from the other - at rest.
- **A text token's `size`** ("the capital's cell", 8.1) is taken as the em, Godot's font size: an advance is its units
  over the em times the size, a line the ascender less the descender over the em times the size, as Godot's font height
  is - unrounded, where FreeType rounds a dynamic font's ascent and descent to whole pixels. **A `gui` font** in a `.ui`
  text is that font's typeface at the token's size: the size and the narrowing the client works out for the `.gui` font's
  own text (`interface.md`, section 6) are not applied. Both are for `src/Ui` to confirm.
- **An element whose style names no typeface is written in its `.gui` font** (11.1): the tool sets it on the box after
  `CUiLayoutBuilder` builds it, which does not; the client's builder will need the same, and it may belong in the
  layout builder as a function beside `Words` and `Declared`.
- **The stand-ins' table is copied**: which shipped file stands for which typeface is `src/Gfx/CShippedTypefaces`, Godot's,
  which the tool may not reference; `CShippedStandIns` holds a copy kept in step by hand. Moving the table into
  `Content/Gui` would end the copy.
- **The sample** of a text a screen fills - twelve of the widest capital - is one word and never wraps, so such a text
  narrower than it is *does not fit*: what it is meant to say. It is a `text` element's alone; a button that says nothing
  is sized by its picture. `text` and `sample` are the language's words where the key is one, as written where not.
- **Densities are tried by name at every screen where they can be had**: not where the canvas is under some `below` and
  has another by itself, nor one not `offered` on a canvas over its own (since 2026-12-23). A density
  declared only inside a theme is no context of the density axis (`CUiAxisContexts.Of`) and is not tried.
- **`size = { @size.key @size.key }` is refused** by the reader ("a size token, where `size` wants a number"), where
  `width` and `height` take tokens - met writing the fake mod. Left as it is; a box's `size` of tokens would be a change
  to the schema.
- **Kerning is read** (20.2 said without it): set beside HarfBuzz on the shipped typefaces, advances alone were up to 0.84
  of an em off on a line, and with the pair kerning of `GPOS` the widths are HarfBuzz's to the unit where no ligature
  forms (`docs/uicheck.md`, section 4).
- **Not built**: *unused*, *differs*, `reference` and `sample_rows` (a list's rows are a later version's).

### Found while building the dialog

Stage 1's first proof (2026-12-21): BlackICE's `DefaultDialog` and `DefaultConfirm` in its `interface/openhoi/ui/`
(`black_ice.ui`, the theme and the styles; `dialogs.ui`, the two windows and a template they share), and what they
needed in `src/Ui`. Where the text above proved silent or wrong; each is how it is built, to be confirmed or changed.

- **A window's coming and going is done to the window itself** (`CUiSurface`, section 14): its offset moves the
  `CGuiWindow`, its opacity is the window's modulate, its scale and turn about its middle - so the engine's elements in
  it move and fade with its face, live, no picture taken. It plays `enter` as the window is first put up shown, and each
  time it is shown again but quietly (`ShowQuietly`); a row put back in its list does not come in again.
- **Going needs whoever frees the window** (14's "the engine holds it up"): a window is hidden or freed by its screen, and
  a hidden one is not drawn. Built for the windows made for a moment: `CGuiWindow.GoDeclared` begins the `leave` where the
  window stands and answers its length; `CGuiWindow.FreeGoing(holder, window)` frees what holds it after that, or at once
  where it declares none; `Leave()` does the same for itself. Going, the window and all in it take no pointer, and
  `IsLeaving` says it is no longer up. The dialogs' closers go through it (`CConfirmDialog`, the offer's, the trade's, the
  lend-lease and construction prompts, the law's). **A window a screen hides and shows again** (a country screen, a
  menu) does not yet play its `leave`: that needs its screens to hide it through the engine, the next proofs'.
- **The veil** (`CUiVeil`, section 16) is a control, the window's first child and so under all of it: what lies under it
  read back live by a screen-reading shader, darkened by `dark` and blurred at the screen's halving matching `blur`
  (`log2(1 + pixels / 2)`, five taps) - every frame, never a copy kept. It is placed over what it covers in the window's
  own coordinates each time the window moves, so it stays still while the window rises, and each time what holds the window
  does or changes its size - a page takes a resized canvas's size after the windows over it are laid out; it fades with the window. It takes
  every press there; `press` says what one does as the button comes up. `covers` a named window is not built (it covers the
  screen).
- **A window whose veil covers the screen stands over all the interface** (16): `CGuiWindow.PutUp(opener, window)` puts
  it in the session's place for such windows (`CGuiContext.OverAll`, over the in-game menu, under the tooltips) and not in
  its opener - left there, a dialog of the unit panel's had the top bar bright and pressable and an event's window over
  it. It stays its opener's: hidden, shown and freed with it. An event that comes up meanwhile waits under the veil. The
  openers of the dialogs go through it; the main menu has no such place, and there a window stands in its opener.
- **Godot asks what the pointer is over only as the mouse moves**, so what a veil came up over kept its tooltip over the
  dialog: the surface asks again (`Viewport.UpdateMouseCursorState`) as a veil comes up and as it goes.
- **A press's actions** (13.5): an element's name, or a block's `press` and `sound`, are done by the surface for a `key`
  and a veil; the rest of the actions, and an element's `on_press`, wait at 1.2.0. `CGuiButton.PressFrom()` presses a
  button as a click of it would, its sound with it.
- **A `.gui` `shieldtype` is an icon** in the client - the dialogs' flags (`LeftShield`, `RightShield`) - so the kind
  `shield` is built as an icon is, with every element's keys and none of an icon's own. Drawn `own` it is the original's
  shield - the flag through the sprite's mask, at the sprite's own size and place, whatever box layout gives it - so
  **`as = flag`** (ours) shows the country's plain flag filling its box (`CGuiIcon.PlainFlag`), as the dialog's scene drew it.
- **The veil goes under the surface**: made while the surface is set up, before the builder puts the surface first in its
  window, it is put first after that (`PutVeilUnder`) - drawn over the surface, it hid the card and showed only the flags.
- **A style that inherits may leave a layer's `kind` to the layer of its name it inherits** (9's `parent`): the style sheet
  merged layers by name already; the reader no longer asks every layer for a kind, and the cross check reports a layer
  with none where no style of its chain gives it one (`key_lit = key` with its body's colour alone).
- **A text drawn `face` with no words yet takes no room** (*Found while building src/Ui* had it as large as its `.gui`
  box): its style draws only its words, so an empty title is not 500 wide - the dialog's card overran its 680 while its
  title was empty.
- **The check's numbers**: `UiCheck` clean on both windows under 30 looks (12 notes, *not themeable* lengths), and
  `--uicheck` with no fault. A key 44 high was *too small* at 1280 x 1024 and half the interface scale (15 pixels); 48.

- **Measured** on an export, BlackICE 1936 as Italy, paused (2026-12-21; `--perf` phases: the game menu, Resign pressed, at
  rest, Cancel): the files read in 15 ms; opening, the worst frame 23.6 ms (22.6 on the run before; the aim is 25), the 99th hundredth 5.6; at rest nothing
  allocated over the menu's own 16.0 KB a frame. Not measured: with the clock running.

### Found while building the leader window

Stage 1's second proof (2026-12-21): BlackICE's `leader_selection_panel`, its rows, its trait filter and its search in
`interface/openhoi/ui/leaders.ui`, their scenes and generator gone. Each is how it is built, to be confirmed or changed.

- **A window a screen puts in another** (11.2): a `window` node naming a window of the files' top level that is no child of
  the type - the search's key and strip, a row's deployment - is *placed*, not built: the check gathers it
  (`CUiSet.PutIn`), the tree does not make its content into the window that holds it, and when the screen adds it the
  outer surface seats it (`PutIn`), gives it the width of its node and lays out again as it is shown, hidden or resized.
  Not put in yet, it takes no room.
- **The width is given, the height declared**: `CUiSurface.Give` is what a list gives its rows and an outer window one put
  in it; the width last given a window of the name is what the next is first laid out in.
- **A list** (16): `scroll = glide`, and `rail = { style thumb width gap }` (or a thumb's style alone) - a strip at its
  right kept free of rows, the file's bar let go, the rail a control of its own (`CUiRail`): a tree of two nodes painted as
  any other, its thumb dragged, `hover` and `held`. A rail wants `glide`. `columns`, `row_height`, `fill` are not built (`pin` is since the unit panel).
- **Facts** (13.4): `CGuiWindow.Publish(name, value)`; a condition and `[fact.x]` ask the window, then each window it stands in.
  First: `sort_reversed`, with the sort key marked `Chosen` by its screen - what the scene had worked out by listening to
  presses. **A condition's `of` and an `[element:x]` binding are watched**: any change of that element lays the window out again.
- **An icon `as = meter`** is lit by its fill or its frame's share of its frames; it is drawn `face`.
- **An icon's `fit`** (10.3) was specified and not built: `contain` and `stretch` scale the control as a whole, its hit area
  with it; `cover` is said not to be. **A picture given an icon later never moves it** (`CGuiObject.Place`, `NaturalSize`).
- **An element's file size is no least**: on an axis the declaration sizes, it may come down to nothing - a traits' box 570
  wide in its file pushed a row past its window.
- **A face stays where it eased to**: at the end of a transition the node went back to the face it was laid out in - a lit key
  went dark after half a second, the dialogs' too.
- **Standing beside a window a scene draws**: `window:unitpanel` is answered from where its scene told it is drawn
  (`CGuiWindow.TellDrawnAt`), a declared window from its place; a window whose `place` names one follows it as it moves.
- **A way out of a window hidden and shown again**: `GoInPlace` and `EndGoingInPlace` go by the surface where there is one.
- **A style that inherits adds its new layers over those it inherits**: one wanted under them is declared, clear, in the parent.
- **Laid out once seen**: a window as high as it declares, in a given width - a row - is not laid out until it is visible;
  trees and style chains are kept for each look (`CUiClient.TreeOf`). A row's pass is some 0.28 ms and 240 KB, and a list
  of 150 made each at least twice. The animator resolves in one frame what the first resolved uncover, and stays processed at rest.
- **Made ready behind the loading screen** (`CUiClient.ShowUnseen`): one of each declared window drawn once - 11 in 90 ms -
  as a material's shader, the masks' and the typefaces cost the first window opened 25 ms. `prepare` is not built.
- **Freed by steps** (`CFreeBySteps`): 150 rows freed at once held the frame 36 ms.
- **Measured** on an export, BlackICE 1936 as Italy, paused, some 150 leaders: opening, the first time and again, no frame
  over 25 ms by its own work - the collector's pauses, 33 to 55 ms on a heap of 1 GB, come with any window or none; at rest
  the median allocated a frame is what it is with the unit's panel alone (24 KB); the wheel's worst frame 6.5 ms, closing's
  7.6. `--perf` writes any frame over 25 ms. Not measured: with the clock running; the scenes' own figures beside these.

## Not established

- **That every window can be said.** Three are argued here from their generators (the dialog, the leader window,
  Diplomacy); the rest are read, not tried. Stage 1 is the test.
- **The budgets of 19.2.** Aims set against the scenes' measured figures; none measured.
- **That 15.4 is enough for the six materials the look has now**: read shader by shader in the research (23 distinct
  shaders: the mod's 8 files and 15 written into scenes, and the engine's 5), not written and run.
- **A refusal in a driver's pipeline compile**, after the shader's text is accepted: neither the sentinel nor the
  logger sees it (15.4); not met.
- **That 16 per-instance uniforms, packed, are enough** for `brushed` with every state it uses and its parameters a
  state eases: counted by the checker (4, and 8 with every param set for each node) and compiled headless; not yet
  drawn.
- **Godot's tween's ease names as Penner's set**: recalled; the eases here are defined by their own functions
  (section 14), so nothing leans on it.
- **Layout's borrowed rules are run against cases worked by hand, not against the sources' own code**: Clay's passes,
  the flexbox loop, Yoga's measure and rounding and the CSS definitions were each read in their source (section 7,
  9.2, 10.1); `CUiLayout` is written to them and tested on their known cases - CSS Color 5's mix, 9.7's freezes, the
  33/34/33 row, a scale of 1.5 - but no case was run through Clay, Yoga or a browser beside it.
- **Widest-first shrinking beside weighted growing**: each is one source's rule; that the two sit well together in
  one row - a `fill` child at its least while `fit` children shrink - is argued, not tried.
- **`snap` in motion** (drawn unsnapped, snapping at rest): that the last fraction of a pixel eases without a
  visible settle is to be judged by eye.
- **Recalled, not confirmed, and nothing here leans on them**: that the later Paradox games reload interface files
  on save and how their shader files are shaped (their wikis could not be read); the licences of naga and glslang
  beyond their listings (neither is adopted); another engine's pass-through shader entry point.
- **Any measured speed of RmlUi or another candidate** in a setting like this: none is published; section 3's
  comparison is reasoning from how each is built.
- **That the lobby's and the main menu's perspective can be a `lean` group**: the sketch in stage 1 is the test.
- **Every form of figure the screens write** (14.1): the number is read as the scenes' `_value` reads it - a sign,
  digits, a decimal mark, `k` or `M` - which served the top bar; the other screens' figures are not surveyed.
- **What the check's metrics-only text widths miss**, in units, for the mod's three typefaces. *Measured* for the
  shipped ones against HarfBuzz (`docs/uicheck.md`, section 4): nothing where no ligature forms, up to 0.29 of an em on a
  line of three ligatures; against Godot's own drawing - its pixel grid, its rounding of ascent and descent - not
  measured, and BlackICE's own typefaces not tried.
- **Whether a `lean` group can pass input through its mapping as exactly as the lobby's scene does**, for elements of
  the engine's - the scene pushes events into a view of its own; a group must map them itself.
- **The names in the examples** are the original's and BlackICE's where they are elements and windows (taken from the
  generators' lists of hosted names, not checked against the `.gui` files one by one); tokens', styles', templates'
  and facts' names, and the anchor `window:unitpanel`, are proposals.

## Not built

**Built, stage 0** (22.2): `lib/OpenHOI3.Content/Ui` - the reader, the registry, layering by name and the check at load
(sections 5, 6 and 20.1), tested in `tests/.../Content/Ui`, called by the client in `CGuiContext` beside the scenes'
reader (`CUiClient.Load`, then `CUiOlderMeans.Check`), in an enhanced game whose layers have the folder alone;
`lib/OpenHOI3.Interface/Ui` - tokens, conditions, bindings, the tree, styles, layout, motion and a value's change, hits,
the display list, the canvas items that draw it and the check's rules, tested in `tests/.../Interface/Ui`; and
`src/Ui` - the builder of the engine's elements, the surface drawing the display list and taking the pointer, the
animator, the materials compiled from `.shade` (`brushed` shipped in `ui/shaders/`), the live switch, `--uicheck`,
`--uiwatch` and the inspector (*Found while building src/Ui*); and `tools/OpenHOI3.UiCheck` (20.2, `docs/uicheck.md`),
which runs the reader, layout and the check's rules over an install and a mod with no window, tested in
`tests/.../Tools` - but *unused*, *differs*, `reference` and `sample_rows`. With no `interface/openhoi/ui/` no client is made and
every window is built as it always was. **A row of the registry at 1.1.0 is one computed and drawn**; those not both wait
at 1.2.0.

**Built, stage 1's first proof** (*Found while building the dialog*): a window's `enter` and `leave`, its `veil`, a
`key`'s and a veil's `press` with the actions `press` and `sound`, and the `shield` kind; BlackICE's `DefaultDialog` and
`DefaultConfirm` declared, their scene's line out of its `scenes.txt`.

**Built, its second** (*Found while building the leader window*): lists gliding with a rail, windows a screen puts in
another, facts, icons as meters and fitted, a box's `from`, windows beside one another.

**Built, stage 2's first family** (*Found while building the events' and the messages' cards*): decks, grips, scrolls, a
node's own animations and the mod's own sounds.

**Not built**: everything later - a window's `change`; the window keys at 1.2.0; an element's
`on_press` and the other actions, controllers and `each`; the `group` effects but `lean` and `sway`, `canvas`, `field`; the atmosphere's effects and the
material `glass`; the settings' `ui_theme` and `ui_density` and the options' rows (section 18).

### Found while building Diplomacy

Stage 1's third proof (2026-12-22): `country_diplomacy` and the thirteen windows in it, in BlackICE's
`interface/openhoi/ui/diplomacy.ui`, at `default` and at `compact`, switched live with the screen open. Fourteen scenes and
their generator of 1,236 lines gave way to one file of some 600 and the theme's tokens. What the language had not, and now has:

- **A `place` is built** (11.4): what a screen puts there - by the `CGuiWindow.AddBeside` it already called - becomes nodes of
  that window's own tree, named `place#n` in the order put, and leaves it as the screen frees it. `item` as a block, `origin`,
  `spread`, and a put-in window's own place keys are this proof's; a badge's `turn = -90` is gone from the text above.
- **`at`, `size` and `origin` take lengths** - tokens and expressions - as 10.1 always said of a `free`'s child; the reader had
  taken bare figures alone.
- **`states_of`** (10.3), **a window's `sweep`** (14: every `rule` with `sweep = yes` drawn out from its left),
  **`tooltips = aside`** and **`prepare = at_load`** (11.3), the formats **`range`** and **`letters`**, a box's **`axis`**, an
  icon's **`as = flag`**, are drawn and at 1.1.0. The anchor **`minimap`** is the game's own, where it rests; `topbar` is still
  the empty rectangle.
- **`codes = theme` is the theme's colours alone**: a letter it gives no `code_X` is written in the words' own colour, no longer
  in the original's - whose black is unreadable on a dark plate. `keep` is the original's alone.
- **A list's own `columns` was not needed**: a head and rows that each hold a `grid` of one `columns` set stand true so long as
  their inner widths are the same, its `fill` tracks included. The key waits at 1.2.0 for a set with `fit` tracks.
- **A list's rail belongs to the window the list stands in**: added to the declared window at the root it stood at the wrong
  place, and stayed when a window inside was hidden.
- **A screen that is a whole window over several columns** - the original's `alignment`, whose filters stand in one column and
  whose triangle in the next - is laid over the page's columns in a `stack`, measured by the same tokens.
- **A docked native page** (`nativepages.md`, section 7) names a dock of the host's scene. Where the host is declared, its
  declaration places the page's window by name, as any window a screen puts in; `dock` is not looked at.
- **What the screen says of itself** that a scene had worked out: `CDiplomacyView` marks `Chosen` the row's button, the member's
  flag and the marker of the country shown, the lister last pressed and the panel's part shown. Nothing of the original's look
  changes with it.
- **A country screen goes by its declared `leave`** as it went by its scene's (`CCountryView.Close`).

- **A node's own colour is handed to its shader as four figures, never as Godot's `Color`**: one given to an instance is turned
  into linear light, though the canvas is not drawn in it, so `#BEC2C9` came out as 131, 138, 149 and a brushed plate at a fifth of its light, its streaks gone - in
  every material, mask and shadow of the three proofs, until the user missed the iron. A plain uniform's is left as it is.

- **A button's own picture is fitted too** (10.3): `fit = contain` keeps its ratio, as an icon's; stretched to a box not of its
  shape, a round flag was flat.
- **`wave` is built**, the second of the engine's materials, and **an element's `material`** for an icon drawn `as = flag`: the
  picture is the element's own node, drawn through the material where it stands. For any other element it is not yet had.
- **A page over other windows is solid**: at the old plates' 0.97 an event's window left open under it showed through as a paler
  rectangle with its words in it.

**The choice** (18): `ui_theme` and `ui_density` are read as the interface is loaded; the rows are BlackICE's
`openhoi_interface_options`, itself declared, on the Video tab, in force as an arrow is pressed and put back by Back.
`--click=`'s step `look:compact` does the same in a scripted run.

**Measured** on an export, BlackICE, Italy, 1788 x 1056, against 19.2's budgets, milliseconds a frame:

| | paused: median / worst | clock at the top speed: median / worst |
| --- | --- | --- |
| no screen open | 2.8 / 4.7 | 3.7 / 22 |
| opening | 3.5 / 24.3 | 4.8 / 37 |
| open, at rest | 3.5 / 4.5 (29 with a collection) | 4.5 / 34 |
| the switch to compact, and back | 15 and 12 of restyling, 112 surfaces | 15 and 13, 116 surfaces |

The switch is inside its 100. Opening paused is inside its 25. With the clock running the worst frames are the game's own - a day
turned, the borders - and collections of 17 to 25, which the same run has with no screen open; an earlier run of the same had
61 as the screen opened. **At rest the surfaces make, lay out and paint nothing**: what a press sets easing has settled within
0.7 seconds. The screen itself still writes its figures every frame, as in the original's look (some 40 KB a frame, 150 once a
country with actions open to it is chosen).

**Not clean in `UiCheck`**: 63 findings under 30 looks. Most are of a window no screen has written to yet, the words its `.gui`
declaration gives an element measured in its place; the page is told it runs past the screen's edge, which it does on purpose.
Left to do: compact's figure titles on a canvas under 1600, and French and German sort heads.

**The `lean` sketch** (22.2), beside it: three keys on a leant plate in the page's header, no art, tried in a game and not kept.
A `group` with `effect = lean` is drawn flat into a buffer of its own (`src/Ui/CUiLeanBuffer.cs`), as large as the group and some
room round it, and shown through `UiLean.gdshader`; its keys lit under the pointer and were pressed where they are drawn. **The hit
areas need no reading back**: a perspective keeps straight lines straight, so each outline's corners go through the same mapping
(`CUiLean`) and everything that asks where a node is pressed has the answer. So the main menu's bar can be said. **What is
missing for it**: an element drawn `own` in a leaning group - its picture is a node of its own, not in the buffer, so only what
the surface draws leans - and the lean itself moving, for the bar's entrance. `tilt`, `sway` and `fade` wait at 1.2.0.

### Found while building the events' and the messages' cards

Stage 2's first family (2026-12-22): `EventWindow`, `Event_Province_Window`, `DefaultPopup` and `CombatStartPopup` in BlackICE's
`interface/openhoi/ui/events.ui`, at `default` and at `compact`; four scenes and their generator of 967 lines gone. Built for
them, and now at 1.1.0: a window's `deck` (11.8) in the place of the container of that name, its `grip`, a place's `keep`; the
kind `scroll`; the animations `reveal`, `flash`, `shade` and `shut` of a window, an animation's `sound`, a node's `animate`; a
sound that is a file of the mod's; the action `deck`; a `key`'s `tooltip`; a picture layer's `source = own`; a text's
`leading`, and `shrink` onto several lines. Where the text above proved silent or wrong:

- **A window of a declared width was as high as its words wrapped to in another.** It was laid out at its own wish, then at
  its place's width *and that first height*: a card 600 wide stood on 190 units of nothing, and a deck's cards under it hung
  out below. The width is given first and the height taken again from what it holds there (`CUiWindowPlace.Lay`, which the
  check uses too); a place that says its height is laid out twice as before. A `fill` along the direction measured is nought
  in a wish: a card as high as it holds has no `height = fill` in it.
- **What a variant leaves out is what it or anything it stands in leaves out.** An element in a container that a `when` took
  away stayed shown and pressable, only the element's own `when` being asked.
- **`host` is where the screen put the window** (`CGuiWindow.MoveTo`), not only where its file does: the player's choice of where
  event windows come up.
- **A screen that hides its window to let it go** goes by `GoDeclared` where the window is declared; a screen that has an answer
  says which by the button's `Chosen` and the fact `answered`.
- **A text its own element draws** (`draw = own`: a battle's sides, with their flags) is as large as that draws it.
- **A text is broken at the width it was counted at**: its box is rounded outward, and a title a third of a unit short of one
  line was counted on two and drawn on one.
- **A message a declared popup shows is never cut** by the fix that keeps popups on the screen: it scrolls. The original's
  cascade of popups is not applied to it either.
- **A window's clip is set on the renderer's item** as a `reveal` plays, its shadow with it, and again each time Godot draws the
  control, which sets it back.
- **`ElectionResultPopup`** and its cabinet's rows, `minister_entry2`, followed the same day, a card of the messages' deck: its
  pie `as = ring`, the slices the screen gave drawn from three o'clock against the clock, where the engine asks which one the
  pointer is on. Its key stands under the winner's name: a message is under the HUD, whose log covers the screen's foot.
- **`--click=`'s step `event:940075`** fires an event in the middle of a script.
- **Measured** on an export, BlackICE, Italy, 2026-12-22, against 19.2's budgets, milliseconds a frame (`--click=` with
  `event:`), paused, median / worst: one event coming up 3.2 / 20.9; two more, a deck of three, 2.8 / 32 of which 29.5 the
  collector's; shuffled 2.4 / 5.2; an option pressed 2.8 / 37 of which 31 the collector's; at rest what the menu allocates with
  no window. With the clock at the top speed: 3.8 / 28, 3.9 / 23, 3.9 / 25 and 3.9 / 24, where the same run with no card up has
  3.6 / 20 and frames up to 31 of its own. `UiCheck` finds nothing on the four but notes.
- **Not built**: `scroll` across; `animate` of an element drawn by its own picture (its layers move, the picture stands); an
  element drawn `own` inside a `scroll` is moved with it and not cut at its edge.

### Found while building the in-game interface

Stage 2's second family (2026-12-22): the top bar and the Wiki's key beside it, the alerts, the diplomatic offers, the bar at the
screen's foot with the map modes and the tools, the message log, the outliner and its rows, BlackICE's readouts and its tab, the
tooltip's ground - in `interface/openhoi/ui/hud.ui` and `bice.ui`, at `default` and `compact`, and on a canvas too narrow for the
one rail, by a patch. Eighteen scenes and their generator of 1,590 lines gone. What the language had not, and now has: the plane;
the anchor `node:`; a node's own `layers`; `notch`, `ends`, `shift`, a file's `frames`; a container's `hover`; the state `urgent`;
`pulse`, and a `fade` of one layer; a roll's `light`; `data`, `screen_open`, `page_open`; the actions `open_screen`,
`toggle_screen`, `toggle_page`; the material `tone`; the style `tooltip`. Where the text above proved silent or wrong:

- **A figure in a box of fixed width and height is rewritten where it stands** (10.1's boundary, now used): only its own words are
  fitted and painted again. Every other change of words lays the window out, which for the top bar, whose figures change each day and
  its date each hour, would have been its cost at speed.
- **A change is not calmed there** (`calm = 0`): the user wants the figures to roll at the top speed too, each change going on from
  the characters already landed.
- **What a condition or a binding watches of an element** is what it could read - frame, words, rows, fill, country, states - not
  that the element was told of anything: a key others depend on is lit under the pointer with no layout. A condition of a style's own
  on `frame` or `rows` watches the element it stands on.
- **The canvas is known once a window is in the tree**: one made before that, for another width, kept its patches for the wrong one.
  The first window up on another canvas has every surface taken again.
- **A list as high as its screen makes it**: `CGuiListBox.SetHeight` tells the surface, and a list given no height has that.
- **A declared key's `tooltip` was never shown**: the window round it, an element too, answered for it and said nothing. The deck's
  keys with it.
- **A picture part's keys under a `when`** were laid out and not drawn.
- **The page behind a readout answers words, not figures to be worded**: `Bice.Words` in the mod's Lua fills its localisation's
  texts, so the declaration holds no sentence.
- **`openhoi_tilt`, the scenes' tilt through a copy of the screen, is gone** with the scenes that used it, and the engine's carrying
  of the minimap and the panels by it.
- **Words that show their changes stand in a canvas item of their own** (`CUiDrawSeam`): sharing one with the rest of the bar, a
  figure rolling over had every word of it drawn again each frame.
- **Measured** on an export, BlackICE, Italy, 1916 x 1076, 2026-12-22 (`--click=` with `perf:`), against 19.2's budgets. **At rest,
  paused, the declared interface takes 0.00 ms and allocates 0.0 KB a frame**, PAUSED swelling all the while. Opening and shutting
  the outliner and the log, the pointer over tabs and keys, the camera moving and the plane settling: no frame over 24 ms, 2.6 of it
  the interface's own as the outliner opens. With the clock at the top speed and the figures rolling, its median is 0.3 ms and some 150 KB
  a frame (0.5 before the seam); frames up to 41 ms, the collector's 26 in the worst and the borders and the events' cards in the
  rest. A switch of density restyles 164 surfaces in 72 ms.
- **`UiCheck`** finds the plates that run past the screen on purpose, rows 16 high at half the interface's scale, and an
  English date that wraps on a canvas under 1400.
- **Left out, or to judge by eye**: the stocks' figures no longer lighten a little as the pointer is over their well - the well does;
  the zoom keys beside the minimap are as wide as the tools over them. Compact is narrower and not lower: the screens still drawn by
  scenes hang from the bar's present height.

### Found while building Politics

Stage 2's third family, its first screen (2026-12-22): `country_politics`, the eleven windows in it and its rows, in BlackICE's
`interface/openhoi/ui/politics.ui` at `default` and `compact`; seventeen scenes and their generator of 1,319 lines gone. What
the country screens share - the page, its head, a section, the small keys and rows - went out of `diplomacy.ui` into
`pages.ui`, which both read. What the language had not, and now has, each in its section above: a scroll that holds the
engine's elements, a list as high as its rows, `keeps_room`, `shows`, an element's `colour` and the format `mix`, `text_columns`,
`flag_of`, a ring's `hole`, `sweep` and `raise`, a gradient's and a meter's colours bound, the veil of a window inside a
window, and that window's height given by its node. Where the text above proved silent or wrong:

- **An icon ignored its hit area**: `hit = { grow }` and `hit = none` were a button's alone. An icon goes by it now too.
- **A value in a list, filled in by a template's parameter, lost that its key may be bound.**
- **A list's rows were as wide as the list and began at its file's border**, so they ran under the rail; the border is taken off both
  sides now.
- **What the scenes worked out between them the screen says**: which party the pointer is on - in the pie, the legend or a
  bar - or the ruling one, its name, colour, share and organisation, and each row's own, are facts `CPoliticsView` publishes
  (`politics.md`, section 11). The scenes matched them by colour, through values kept on the engine.
- **The organisation bars** are a window of the original's over the legend. The line of the table draws the bar and the figure, and the
  game's own icon lies over it, drawn by nothing, for its tooltip.
- **The choices go by their own `leave`**: their screen hides them by `HideGoing` and shows them by `ShowAgain`, as the log's drawer.
- **A window whose file says `fullScreen`** was laid out over the screen inside its node, and **a button whose file turns it** - for the
  flag it draws - took the pointer a quarter round from where its style drew it. Neither reaches a declared window now.
- **The first opening held a frame 99 ms, 7 of them the language's**: BlackICE's pages docked in the screen gathered for the first
  time there. They are gathered behind the loading screen with their host now (`nativepages.md`, section 7).
- **Measured** on an export, BlackICE, Italy, 1916 x 1076, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst, and
  whether a collection was in the worst:

  | | paused | clock at the top speed |
  | --- | --- | --- |
  | no screen open | 1.2 / 3.6 | 2.2 / 21 |
  | the first opening | 1.6 / 19 | 2.7 / 37, the game's own hour and borders in it |
  | open, at rest | 1.5 / 3.3; the language 0.00 and 0.0 KB | 2.0 / 30, the language 7 |
  | the cabinet scrolled | 1.7 / 19 | 2.1 / 27 |
  | a law's choice opened, shut | 1.8 / 18, 1.7 / 45 of which 42 a collection | 2.1 / 27, 2.2 / 23 |
  | a minister's | 1.7 / 42 of which 38 a collection | 2.0 / 23 |
  | the ring and the table under the pointer | 1.7 / 25 | 2.1 / 25 |
  | opened again | 1.6 / 6.8 | 2.1 / 44, the game's hour in it |
  | the switch to compact, and back | 216 surfaces in 73 and 56 of restyling | |

- **Tried in the game**: a law enacted, a minister replaced, a country liberated and an occupation policy applied (Britain in a save of
  1960), the puppets' list; a page docked in a host drawn unseen is filled once the host is laid out, or it is drawn nought by nought.

### Found while building Intelligence

Stage 2's country screens, the second (2026-12-22): `country_espionage`, the windows in it and its rows, in BlackICE's
`interface/openhoi/ui/intelligence.ui` at `default` and `compact`; ten scenes and their generator of 1,243 lines gone. What the
language had not, and now has, each in its section above: a name meant by the window that asks, `slant`, blocks in their style's shape
with an `edge`, an icon's own `value`, a text's `colour`, `lift` as a format and a ring's key, and a grid's count by a token. Where
the text above proved silent or wrong:

- **One window's declaration took another's.** `country_info` is a window of the diplomacy screen's and of this one's; declared by its bare
  name for diplomacy, it was built here too, over a page still drawn by scenes - a declaration by the bare name stands before a scene
  for `parent/window`. Both say their parent now (`country_diplomacy/country_info`): **a window whose name two screens
  share is declared for its parent**, patches too.
- **Names met across windows put in one page** (11.1): they were looked up over the whole surface, the first of the name answering.
- **The party shares beside the ring** the scene worked out from the pie's slices. The original has no list there; the screen
  publishes them as facts, the largest first (`espionagescreen.md`, *Ours*), and ten lines of the declaration show them.
- **A figure whose whole tile answers with its tooltip** is a text with `hit = parent`, in the row beside its words: the words then give way to the
  figure's true width, where the scene kept a fixed room for it.
- **Columns that must fit a narrow canvas** are `min(token, share of the screen)`: four columns side by side each keep the least of what they hold, and
  the page ran past its own edge on a canvas of 1,368.
- **A `gap`, a `least_width` and a grid's count did not know the screen**: `gap = "min(4, screen.right * 0.003)"` came to nought. They are measured as every other length is.
- **A label bound to a long key** (`[loc:X_[element:y.frame]]`) is measured by `UiCheck` as written, unbound: give such a label a width.
- **Measured** on an export, BlackICE, Germany, 1936, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst, and
  whether a collection was in the worst:

  | | paused | clock at the top speed |
  | --- | --- | --- |
  | no screen open | 3.0 / 4.7 | 3.3 / 28 |
  | the first opening | 2.1 / 25 | 2.8 / 32 |
  | open, at rest | 1.9 / 19; the language 0.00 and 0.0 KB | 2.6 / 30, the borders' refresh in it |
  | the nations scrolled | 2.1 / 3.6 | 2.3 / 24 |
  | a nation chosen | 2.1 / 9.4 | 2.4 / 34 |
  | the list filled again: the majors, all | 1.8 / 9.3, 2.0 / 37 of which most a collection | 2.2 / 30, 2.6 / 29 |
  | sorted | 2.1 / 5.2 | 2.6 / 29 |
  | a priority stepped | 2.3 / 25, a collection | 2.6 / 33 |
  | opened again | 2.1 / 31, a collection | 2.7 / 60 |
  | the switch to compact, and back | 311 surfaces in 99 and 90 of restyling, at the budget's edge: every row the list keeps is one | |

- **Tried in the game**: filters, a faction, a sort, our priority at home, at the target and on a mission by the left and the right button,
  the ring under the pointer, the cabinet scrolled, what a country builds and its research seen, an event over the page (Germany in 1936, the USA in a save
  of 1960). Not tried: the coup, which no run could attempt; the way in and out by eye.

### Found while building Theatres

Stage 2's country screens, the third (2026-12-22): `country_theatres`, the theatre chosen in it, its forces and its rows, in
BlackICE's `interface/openhoi/ui/theatres.ui` at `default` and `compact`; six scenes and their generator of 675 lines gone. What the
language had not, and now has, each in its section above: the pictures in a text's line (9.4, which had promised them), and the state
`odd`. Where the text above proved silent or wrong:

- **A window a screen puts in a window that stands in another** - the forces, in `selected_theatre`, in the page - was not placed: only the
  window with the surface was watched. Every window the surface lays out is now.
- **A hole filled with nothing** (`automation = { }`: a page without the automation's steps) was built right, but the check against the
  `.gui` files still counted what the hole holds by default, and failed the window.
- **A template's defaults stand in a block of their own**, `defaults = { }`, as stage 0 built them; 12.1 had them among `params`.
- **A `screen_narrower` in a patch of a row's did not hold**: the row is built before it is in the tree, where the canvas was taken to be
  1920 wide. It is as wide as the client last saw it.
- **A live switch laid out every window made, seen or not**: with the fifth screen 370 surfaces, at its budget's edge since
  Intelligence. What is hidden waits now (section 18).
- **What the screen says of itself**: `CTheatreView` marks `Chosen` the row of the theatre shown. The scenes compared names over a value
  kept on the engine.
- **Measured** on an export, BlackICE, Italy, 1936, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst, and
  whether a collection was in the worst:

  | | paused | clock at the top speed |
  | --- | --- | --- |
  | no screen open | 3.1 / 4.8 | 3.3 / 44 |
  | the first opening | 1.4 / 26, the language 4 | 2.5 / 30 |
  | open, at rest | 1.3 / 18, a collection; the language 0.00 and 0.0 KB | 2.0 / 17 |
  | another theatre chosen, and back | 1.4 / 29, a collection; 1.4 / 23 | 1.7 / 27; 1.9 / 44 |
  | a front's stance stepped | 1.4 / 3.0 | 1.8 / 19 |
  | the forces scrolled | 1.4 / 4.1 | 1.9 / 32 |
  | opened again | 1.4 / 25, a collection | 1.7 / 29 |
  | the switch to compact, and back | 370 surfaces in 19 and 16 of restyling, 34 of them seen | 434 in 51 and 37 |

- **Tried in the game**: theatres chosen, ours and an ally's (whose Build is greyed), a stance stepped, a theatre's needs built, a front's
  go-to, the wheel, an event over the page and Escape under it, a canvas of 1,368, both densities (Italy and Britain in 1936). Not
  tried: a theatre with an objective or an invasion, which neither had; the way in and out by eye.

### Found while building Technology

Stage 2's country screens, the fourth (2026-12-22): `country_technology`, its home of the folders and the bar over an open one, the tree's
cards, the theories and practicals, the technology chosen, the queue, the leadership's sliders and the key of BlackICE's Sliders AI, in
BlackICE's `interface/openhoi/ui/technology.ui` at `default` and `compact`; nine scenes, two shaders and their generator of 1,667
lines gone. What the language had not, and now has, each in its section above: `view`; a `scrollbar` drawn by styles; a picture's `crop`; the
materials `print` and `embolden`; an animation begun by a fact. Where the text above proved silent or wrong:

- **A picture drawn through a material was stretched over its node**, whatever its `fit`, and a picture its screen gave an element was
  not found by a material at all. The material is given where the picture is fitted and what of it shows, and the picture itself.
- **A button whose sprite has several frames, drawn as `source = own`**, showed all of them.
- **`shows` of a window on its way out** still held until it had gone: the page changed a quarter of a second late. A window is shown
  until it begins to go.
- **What stands in a hold was taken out of it and put back at a switch of look.** Of the tree's seven hundred cards that was 450 ms on an
  export. A view is the same one under another look, and keeps what it holds; and a hidden surface keeps its old tree until
  it is next laid out.
- **A rail eased from its style to itself as it was made**, two thirds of a second of drawing for nothing.
- **What the screen says of itself** (`technologyscreen.md`, section 8): the name and the level of a card apart, the folder whose tree is
  up, the country's leadership without the heading's words. The scenes cut the texts up. The theories and practicals are put at the
  places their files name, so a declaration sets each where it wants it.
- **What is only there for its tooltip**: the original's heading of the sliders is one text of words and figure; the page writes
  the two itself and lays the original's over them at `opacity = 0`.
- **Measured** on an export, BlackICE, Germany, 1936, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst; the worst
  of nearly each is a collection of some 20:

  | | paused | clock at the top speed |
  | --- | --- | --- |
  | no screen open | 2.8 / 4.7 | 3.3 / 21 |
  | the first opening | 2.3 / 25 | 2.7 / 31 |
  | open, at rest | 1.6 / 26, a collection; the language 0.00 and 0.0 KB | 2.7 / 24 |
  | a folder opened from the home; another | 1.8 / 24; 1.6 / 25 | 2.9 / 43; 2.2 / 19 |
  | its tree scrolled; dragged | 1.9 / 24; 1.8 / 20 | 2.2 / 19; 2.3 / 20 |
  | a technology chosen; its research started | 1.7 / 25; 1.7 / 24 | 2.2 / 23; 2.1 / 23 |
  | a slider dragged | 1.8 / 27 | 2.1 / 23 |
  | back to the home | 1.9 / 25 | 2.4 / 21 |
  | opened again | 1.6 / 25 | 2.0 / 32 |
  | the switch to compact, and back | 2,921 surfaces in 21 and 20 of restyling, 87 of them seen | 64 and 51 |

- **Tried in the game**: every folder opened, back to the home, a tree dragged and scrolled, research started by the panel's key and
  stopped by the queue's, the queue reordered, a slider dragged, locked and set to its need, the Sliders AI opened, an event over the page and
  Escape under it, both densities switched live, a canvas of 1,368. Not tried: a technology started by a double press, which the script's
  presses do not make; the way in and out by eye.
- **Left as it was**: the Sliders AI's own window is still the original's look. Some folders' headings are shaved at their foot in the mod's
  pictures.

### Found while building Production

Stage 2's country screens, the last (2026-12-22): `country_production` with its rows, the division designer with its `brigade_picker`, the flotilla's, the
air wing's and the brigade's builders with their panels and tables, the confirmation of an order, the convoys' settings, ports and details, and the
lend-lease - thirty-three windows in BlackICE's `production.ui`, `builders.ui` and `production_dialogs.ui` at `default` and `compact`; thirty-two scenes and
their three generators of 2,794 lines gone. The sliders' and the queue's looks went out of `technology.ui` into `pages.ui`, a slider one template for both
screens. What the language had not, and now has, each in its section above: a `scrollbar`'s `mark`; the formats `before` and `from`; `text_pairs`; a
button's own `text`; an element's `fit` of `none` and `scale_down`. Where the text above proved silent or wrong:

- **A pad and a margin did not know the screen**, as a gap had not: `pad = { 0 "screen.right * 0.2" }` came to nought. A node's own are measured as
  every other length is.
- **An icon could be fitted to its room or left at its corner**, not stand at its own size in the middle of it: a unit's counter came out a third as large.
- **A place its screen sets each hour** - the marker of a route that stood still - would move an element out of its layout. The declaration alone
  places it (11.1), and the screen says which column it meant.
- **Tables whose heads, pinned line and rows are four windows** line up by one expression for a column's width, a share of what the screen leaves the
  table; nothing is published, nothing measured, and a cell of a set size costs its layout nothing. A `columns` set (10.1) would say it better and is
  still not built.
- **A window over a page that must fill rooms the page keeps** - the picker, a builder's panel - is laid over the whole of it with the same tokens.
- **A narrow canvas** takes the page in two columns by a patch: the industry over all the rest, scrolling as one, beside the orders and the queue. The scene ran
  over the map there.
- **The build windows had no way out**: hidden with the control they stand in, they were gone at once. They go by their own `leave`, as the dialogs do.
- **The rows once wider than their list** measured themselves in their first frames, by the first parent wide enough. A row here is as wide as its
  list by layout, whatever was open before.
- **The screen worked its figures out each frame**, 1.1 MB of it at rest: the needs, the costs, what may be ordered. They are asked again where a
  command has run, as its lists were.
- **Measured** on an export, BlackICE, Italy, 1936, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst; most of the worst are
  collections:

  | | paused | clock at the top speed |
  | --- | --- | --- |
  | no screen open | 2.9 / 4.1 | 3.1 / 37 |
  | the first opening | 2.5 / 27 | 2.8 / 54, the game's hour in it |
  | open, at rest | 2.5 / 12; the language 0.01 and 0.5 KB | 2.8 / 34 |
  | the queue scrolled; a slider dragged | 2.6 / 23; 2.8 / 27 | 2.8 / 27; 2.8 / 25 |
  | the designer opened; brigades put in | 1.6 / 21; 1.8 / 16 | 2.4 / 20; 2.4 / 20 |
  | the air wing's, the flotilla's, the brigade's | 1.5 / 16; 1.5 / 16; 1.5 / 17 | 3.0 / 23; 2.3 / 37; 1.7 / 21 |
  | a type picked in each | 1.7 / 31; 1.8 / 17; 1.7 / 14 | 2.4 / 26; 2.2 / 30; 1.9 / 35 |
  | transports ordered; the convoys' settings | 2.1 / 17; 2.3 / 18 | 2.2 / 26; 2.3 / 19 |
  | opened again | 2.0 / 21 | 2.1 / 19 |
  | the switch to compact, and back | 3,197 surfaces in 26 and 25 of restyling, 43 of them seen | 64 and 62 |
  In a save of 1960, the USA's, with hundreds of lines in its queue: opened 2.0 / 23, at rest 2.0 / 8.5 and 16 KB a frame - what it is with no
  screen open, where Italy's page had 1,121 before the figures waited for a command - the queue scrolled 2.1 / 4.0, opened again 2.1 / 44, a collection.
- **Tried in the game**: sliders dragged, locked, set to their need; the queue reordered, a line's cancel asked for; a theatre's needs built; the automatic
  deployment switched; a division put together, a template taken, a type picked in each builder, a ship's equipment opened; transports ordered; a convoy's
  goods changed, the ports listed for one's origin and its end; the Sliders AI opened; an event over the page; the page opened after the five other
  screens; both densities switched live, a canvas of 1,368; trades, lend-lease and its limit in the save of 1960. Not tried: a unit ordered by Start
  production, typing in the ports' search, a trade's or a gift's cancel looked at, a route standing still, the way in and out by eye, the builders on a
  canvas of 1,368.
### Found while building the panels at the screen's side

Stage 2 (2026-12-22): BlackICE's three automatons - Sliders AI, LS Sliders AI, Trade AI - in `automatons.ui`, native pages that had only the
original's khaki; the province view with the windows in it and its rows in `province.ui`; the battle window, its sides and its rows in `battle.ui`;
at `default` and `compact`. Seventeen scenes and their two generators of 1,273 lines gone. What the language had not, and now has, each in its
section above: a picture layer's `pad`; a `meter`'s `axis` and `tip`; a `place` where an icon of the window's own says where. Where the text above
proved silent or wrong:

- **An element whose place is kept while its screen hides it was still drawn** (`keeps_room`): every level of every building stood lit. It takes its
  room and draws nothing.
- **What stands in a container put away by a `when` with `shown = no`** was left where its file puts it, drawn by itself over the rest: the
  frontage of a battle in the air. It is hidden, as one a variant does not place is.
- **An element drawn by itself is a control over all its window draws**: a flag drawn by the window lay under the province's picture. The picture is a
  layer of the style's, `source = own`, and the flags after it.
- **An icon turned by its type's `rotation`** - the battle's bars, its shields - stood turned where its face or its plain flag is drawn: upright now.
- **A picture given by its screen outlived the next one's sprite** where the two are of one sprite: a province with no picture of its own showed the
  last one's. An old fault of the engine's, of any window.
- **One window made twice** - each side of a battle in the air is an `air_combat_side` - has one declaration; the screen says which it is by a fact
  (`side`), and what kind of battle by another (`battle`). `reverse = yes` turns a row about and leaves it at the start: with it goes `justify = end`.
- **A template's parameter may not be called as a key of the node that uses it** (`width`, `style`): the key is taken for the placed node's own.
- **A panel hung from the screen's foot at a fixed height** ran under the tabs on a low canvas, its close key with it - the scenes too. Its top is
  `max(@size.under_tabs, screen.bottom - @size.bt_h)`, and what it holds gives way.
- **The first province chosen held a frame 72 ms**, half a hundred rows made in it: `prepare = at_load` stands for the province view too
  (`CProvinceView.DrawUnseen`), and it is 13.
- **Measured** on an export, BlackICE, Italy, 1936, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst:

  | | paused | clock at the top speed |
  | --- | --- | --- |
  | the first province; another | 2.4 / 13; 2.2 / 21 | 1.7 / 40; 2.0 / 35 |
  | the battle opened; again | 1.8 / 11; 1.3 / 8 | 2.0 / 39; 2.6 / 28 |
  | the battle at rest | 1.9 / 7; the language 0.00 and 0.0 KB | 2.1 / 26 |
  | the Sliders AI opened; at rest | 2.0 / 31, a collection; 1.9 / 26, its language 0.06 and 7 KB | 2.8 / 27; 2.9 / 24 |
  | the switch to compact, and back | 3,167 surfaces in 12 and 11 of restyling, 18 of them seen; the unseen over the next second | 61 and 56 the worst frame |
- **Tried in the game**: the automatons' priority, mode, tick and typed amount, Apply and Enable; a building ordered and its level shown; the allies' and the covert
  missions' lists; a battle on land and a bombing, closed and opened again; both densities switched live, a canvas of 1,368 by 771. Not tried: a battle at sea (no save has
  one), the underground's strip, Retreat, a covert mission sent, an ally ticked, the way in and out by eye.

### Found while building the unit panel and the order of battle

Stage 2 (2026-12-22): `single_unitpanel` with its eighteen rows and its two lists, `multi_unitpanel`, the reorganise window (`units.ui`); `oobbrowser`,
its second view, its rows and what is dragged (`oob.ui`); the brigade's, the ship's and the unit's card and the ships sunk (`cards.ui`); at `default`
and `compact`. Thirty-three scenes and their two generators of 2,014 lines gone. What the language had not, and now has, each in its section above: a
list's `pin`; a window's `move` and `known_as`; the anchors `beside` and `fact`; a window inside another by its own `place`; the order of what is put at
a place. Where the text above proved silent or wrong:

- **`pin` could not be a count of rows** (10.3 had it so): the units above the one selected are none to six. It names the window the scrolled part begins with.
- **One window of the files in two shapes** - `unitpanel` is the head of the panel and a row of several units - is one declaration whose nodes move by the
  fact `row`. **A patch with a `when` of a fact does not do it**: a patch is settled as the tree is built, and one that is not keeps every tree of the mod's from
  being shared. In a `free`, a child's keys by `100%` (`"100% - 58"`): `parent.width` is not known where they are read.
- **Expressions have precedence, tokens have none**: `"100% - @a + 18"` is not `"100% - (@a + 18)"`.
- **A part swallows no press, a styled container does**: a plate drawn as a `rule` let a click through to the map, which let the unit go. A plate is a container.
- **A frame of a sprite a screen turned to** was drawn as the first by a layer with `source = own`: every unit's size mark was a brigade's.
- **A row given its width as it was seated told nobody the height that made**: rows kept the height of their first, narrower layout.
- **A list of units under a unit made every row as the unit was chosen**, 296 ms for the 566 of a theatre of 1960, 107 MB; the order of battle's 114.
  Rows are made as they come near view (`AddLater`), a list laid out once when it is filled (`CGuiListBox.Fill`).
- **The screens worked every figure out each frame**, as the original does: 151 KB of it with a division chosen, 200 with the order of battle open. They
  are asked again where a command has run - an hour is one -, and what follows the hand, a tick a click set, each frame still. And with one unit selected the
  map looked at every unit of the country each frame for the plans' markers, 512 KB in 1960: the same now.
- **More than four thousand tinted signs** at once ran out of the renderer's room for a shader's own figures (3,800 windows kept in 1960): `project.godot` gives it four times that.
- **A row of a list that keeps its rows, taken out of the tree and put back**, lost the pictures its screen gave it: the renderer's item is made anew and was told
  of them only at a layout. The reorganise window's counters, after a brigade changed sides.
- **Measured** on an export, BlackICE, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst; every paused frame over 25 has a collection in it:

  | | Italy, 1936, paused | the clock at the top speed | the USA, 1960, paused |
  | --- | --- | --- | --- |
  | a division chosen; a corps | 1.7 / 34; 1.7 / 16 | 2.1 / 37; 2.2 / 41 | 1.3 / 16; 1.4 / 35 |
  | a theatre: 13 units under it in 1936, 566 in 1960 | 1.8 / 18 | 2.2 / 33 | 1.4 / 19 (was 296) |
  | its list scrolled | 2.1 / 42 | 2.2 / 34 | 1.6 / 4 |
  | at rest | 1.3 / 4; 16 KB a frame, as with nothing chosen (was 151) | 2.4 / 22 | 1.3 / 32; 16 KB (was 528) |
  | several units chosen | 1.2 / 21 | 2.2 / 44 | 1.4 / 27 |
  | the order of battle opened; at rest | 1.4 / 27; 1.4 / 2.6, 16 KB (was 159) | 2.4 / 18; 1.7 / 23 | 1.5 / 49 (was 114); 1.5 / 32 |
  | scrolled; its second view | 1.6 / 3.8; 1.6 / 10 | 2.0 / 29; 2.1 / 22 | 1.7 / 27; 1.6 / 28 (was 99) |
  | a card | 1.4 / 29 | 1.9 / 36 | 1.5 / 66 |
  | the switch to compact, and back | the worst frame 39 and 36 | 36 and 34 | 43 and 34 |
- **Tried in the game**: a division, a corps, a theatre, a fleet, an air unit, several units and 56; a headquarters handed to the AI and its stance changed;
  the list of upgrades; two divisions in the reorganise window; the leader window beside the panel, moved with it; priority switched; the ribbon's card, a brigade's, a
  ship's; the order of battle opened, folded, scrolled, a unit chosen by its picture and by its counter, a row dragged and held, the second view; both densities
  switched live, a canvas of 1,368 by 771; a unit in a battle, a brigade given over in the reorganise window, a division dropped on another corps. Not tried: a unit
  carried, a type ordered from the list of upgrades, a leader dragged, the ships sunk, a pride made, the way in and out by eye.

### Found while building the orders, the statistics and strategic warfare

Stage 2 (2026-12-22): `land_unit_order`, `naval_unit_order`, `air_unit_order`, their rows and the date (`orders.ui`) at `default` and `compact`; five scenes and their
generator of 970 lines gone. What the language had not, and now has, each in its section above: a window's `remember`; an element's `tooltip`; the format `word`;
`each_row`; a `leave` by a `when` of the window's; the fact `stands_at`, published to every window put at a `place` (11.4): the one date of the land orders is larger than
the two side by side of the air's. Where the text above proved silent or wrong:

- **A figure below nought in a `slide`, `drop` or `rise` was read as no figure**, so the window went by its whole width or height: the unit panel, the order of battle and
  the cards came from 460 units away and not from the 60 written, and the province view and the battle went up as they closed, not down. Signed now.
- **A picture's `file` may hold a binding**, and with it one row's window serves thirty missions: `"gfx/openhoi/signs/order/[fact.order].png"`.
- **What each row is, its screen says by facts** (`order`, the game's name of the mission; `about`, the game's words of it), where the scene had found the mission again
  by comparing its words with thirty localised ones.
- **An element may not stand in two containers by a `when`** (11.5): the sliders' words, over their figure or beside it, are two children of a `free` that move.

The statistics - `ledger` with its table, an index of its pages and its pies' windows - and the strategic warfare - `swm_window`, its three kinds, an enemy's row -
(`statistics.ui`), at `default` and `compact`; four scenes and their generator of 1,404 lines gone, and with them what the engine offered a scene of the ledger's pages.
New: the kind `table`; an icon's `as = lines`; a ring's `palette`. And:

- **A table is a widget of the engine's, not a list of declared rows**: twenty columns that stand by what the page holds, 627 rows, another set of columns a page. Its look is
  all the mod's - the styles it names -, its measuring (`CUiTableColumns`) a function without an engine, under test.
- **A template's parameter may not be called `name`** either: the key names the placed node.
- **A `grid` whose cells are to fill it says `rows = { fill fill }`**; with columns alone its rows are as high as what they hold, which of cells that `fill` is nothing.
- **An element stands in one place**, and a title two cards share is a `label` bound to it: `"[element:header_our.plain]"`.
- **The windows went behind the loading screen by `DrawUnseen` still** (`CLedgerView.OverAll`): a table and a pie page, and each kind of the warfare, drawn once.
- **Measured** on an export, BlackICE, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst; the frames over 25 have a collection in them; the 103 is the 13,549 brigades of the USA, 58 of it the page made by its screen:

  | | Italy, 1936, paused | the clock at the top speed | the USA, 1960, paused |
  | --- | --- | --- | --- |
  | an air unit's orders opened; at rest | 2.3 / 20; 2.4 / 3.7 | | |
  | a mission, the map colouring its area; a slider dragged; the window dragged | 2.5 / 26; 2.6 / 25; 2.6 / 3.8 | | |
  | the statistics opened; again | 1.8 / 22; 1.4 / 30 | 2.2 / 22; 1.8 / 46 | 1.5 / 22; 1.6 / 52 |
  | a page of brigades; scrolled; sorted | 2.0 / 7; 1.4 / 2.7; 1.2 / 3.8 | 2.0 / 7; 2.1 / 4.3; 2.1 / 4.6 | 1.6 / 103; 1.4 / 4.7; 1.3 / 29 |
  | the pies | 1.4 / 8 | 1.5 / 56 | 1.5 / 45 |
  | the strategic warfare opened; a kind of it | 1.3 / 29; 1.3 / 4 | 1.8 / 25; 1.9 / 22 | 1.5 / 5; 1.3 / 29 |
  | at rest, either sheet up, the language | 0.01 and 0.1 KB | | |
  | the switch to compact, and back, the statistics up | the worst frame 40 and 35 | 37 and 44 | 37 and 57 |
- **Tried in the game**: the three orders windows, a mission, a shape, a slider, the steppers, the hours and a date set, dragged and the next one up where it was left, an order
  given and one put away, moved with the unit's panel as the order of battle opens; tables sorted both ways and scrolled, a leader's row choosing his fleet, a pie's slice
  under the pointer, the veil pressed; the warfare's three kinds and a period; both densities switched live, a canvas of 1,368 by 771; an enemy ticked off and all ticked on again; day turning to night with the date.
  Not tried: a synchronised arrival (no unit at hand could be given a plain move), a cell's tooltip, a war that is over in the enemies' list, the ways in and out by eye.

### Found while building the options and the multiplayer menu

Stage 2 (2026-12-22): `menu_settings` and `menu_settings_ingame` with their four tabs and the four windows of rows OpenHOI3 puts in them (`options.ui`);
`multiplayer_menu`, `multiplayer_connect_menu`, `naming_window` and their rows (`multiplayer.ui`), at `default` and `compact`; twelve scenes and their generator of 531
lines gone. What the language had not, and now has, each in its section above: `states_of` a named container; a window's `layer = top`; a template's parameter where a
key stands. Where the text above proved silent or wrong:

- **A row of two values, on and off, is a box to tick by a fact**: the options publish each enhanced row's choice under its name (`CEnhancedOptionsText.Fact`), where the
  scene compared the value's words with the mod's word for On. The box is a face; what is pressed is the row's own next key, over the whole of it.
- **Rows of two windows among each other** - the display and the scale stand between the original's rows - are two columns in one `stack`, each leaving the other's a row's
  room by the one token.
- **A bar's style was drawn twice**: as thick as it says by the bar, and over the whole of its element by the window under it, a dark band behind every slider. The bar's alone.
- **A line a unit wide was not drawn here and there** on a canvas a little smaller than the screen's 1080: thinner than a pixel, it could lie between two pixels' middles.
  A line across or down is a pixel wide at the least.
- **A share is written bare**, `length = 35%`: in quotes it is an expression, and of a line's length that comes to nothing.
- **A window shown and hidden by its screen's `Visible`** goes at once, whatever `leave` it declares: the screen says `HideGoing` and `ShowAgain`. The hush of the music
  ends as the window begins to go.
- **A scripted run's pointer is told to the containers** (`CUiSurface.DrivenPointer`): a pushed event moves no pointer of the system's.

### Found while building BlackICE's own pages

Stage 2 (2026-12-22): the BICE screen with its four parts, the tutorial, and the six windows docked in the country screens (`bice_pages.ui`), at `default` and
`compact`; eight scenes and their generator of 1,436 lines gone. The first windows with nothing of the engine's in them but a close key: what the language had not for them,
and now has, each in its section above: `each` with `item`; the actions `set` and `act`; the part `slider`; a key's `point`; a window's `facts`; a scroll's `restart`; `none`
for a fact; a `states_of` that names a key; bindings in a condition's `data`. Where the text above proved silent or wrong:

- **What a page shows is worked out in its Lua, how it looks in its window**: the order of the focuses, a tile's tooltip, which figure is good and which is bad, the three
  columns the buildings run down. The scenes did it in their own script; `Collect` answers it now, a row for a row, and the window only asks `when = { data = "item.good" }`.
- **What waits for an Apply is the page's**: the conversion's figures, stepped and not yet given to the mod, are kept in the Lua, and `OpenHOI3.Refresh()` at the end of `Act` shows a
  step at once. A page's `Show` (17.1) was not needed and is not built.
- **A choice of the interface's alone - a tab, a topic - is a fact**, and the page is not asked: its content is there already, and is laid out as it is chosen.
- **A key that can no longer be pressed stayed lit** until the pointer left it: let go as the window is laid out.
- **A value that was only a binding was refused where a key takes any**, and a template's parameter with it brought the reader down.
- **A cell of a `grid` is as high as its row by `align = stretch`** on the grid, with no height of its own; `height = fill` there is nought.
- **A page's window that says its own `place` is no `fullScreen` window** in its `.gui` file: that word stands before the place.

### Found while building the battle plans, the Strategic Effects and the go-to box

Stage 2 (2026-12-22): `battleplans_window` with its tools, their options, the words' prompt, the three rows of actions, a plan's row and the pen; `modifier_window` with
its two tabs, its search, an effect's row and an event's end; `goto_box` and its row (`desk.ui`), at `default` and `compact`; sixteen scenes and their generator of 1,076
lines gone. What the language had not, and now has, each in its section above: a `flow` that goes down; a list's `uneven`; an own picture's own frame; a greyed icon's
`disabled`; a declaration for a window two deep in another and for a row made for one window. Where the text above proved silent or wrong:

- **The one in hand is said of the key, not shown by where a marker stands**: the screen marks the tool, the pen and the option `Chosen`, and the style's `chosen` draws it. The
  original's `marker` is still put over it where no mod declares the window. The scenes compared positions each frame.
- **The option keys stand at a `place`**, `openhoi_option_keys`, which the mod declares as a `positionType` in a file of its own; their plate is as large as the options shown.
- **An effect's values need no list**: `modifier_effect` wraps, and its row is as high as they are. BlackICE no longer declares the two windows of the list (`strategiceffects.md`, section 8),
  and nothing scrolls inside what scrolls.
- **How near an effect's end is** is a fact, `expires` - `week`, `month`, `later` -, where the screen had set a red of its own on the date: a theme's red is read on its own ground.
- **A window inside another, given back the width it had asked, could never come narrower**: the tools stood where the options, hidden since, had made room. It is given a width only where
  that is another than it asked.
- **A flag given before its window was laid out stayed the sprite's small shield**: `as = flag` shows it plain as it is turned on.
- **A picture told to fill its frame would not be smaller than its file**: the tutorial's, whose file is as large as its frame at `default`, lay over its words at `compact`. Of a
  leaf that `fill`s, its picture's size is what it wishes and no least.
- **A page's window whose veil covers the screen stands over the offers' icons**, which hang from the top bar and could be pressed through it (`CNativePages.Veiled`); so do the
  statistics and the strategic warfare. An event's window that comes up over a page still stands over it.
- **In a `free`, `right` is measured from the right edge inwards**: what hangs out at the left of a card says `right = "100% + 14"`. In a `place` it is the edge itself.
- **A row made as it comes near keeps the view where it is**: one above it that comes out taller than was reckoned moves the offset by as much. Every row of the Strategic Effects made at once, the
  window opened in a frame of 98 ms, changed its tab in one of 94 and narrowed to a letter typed in one of 104; made as they come near, 12, 11 and 21.
- **Measured** on an export, BlackICE, Italy, 1936, 2026-12-22, against 19.2's budgets, milliseconds a frame, median / worst; the frames over 25 have a collection in them, or with the clock
  running an hour's gathering: with no window up, a frame's worst is 15 there, and up to 50 as the days turn:

  | | paused | the clock at the top speed |
  | --- | --- | --- |
  | the game menu's options opened; again; a tab; a slider dragged; at rest | 1.4 / 24; 1.2 / 9; 1.3 / 3; 1.4 / 24; 1.1 / 24 | they hold the game |
  | the BICE screen opened; again; its trade; its help; at rest | 1.7 / 22; 1.3 / 31; 1.7 / 4; 1.8 / 7; 1.8 / 3 | 2.2 / 50; 2.4 / 23; 2.2 / 27; 2.1 / 30; 2.0 / 24 |
  | the tutorial opened; again; a topic; at rest | 1.3 / 7; 1.2 / 27; 1.1 / 4; 1.1 / 3 | 2.3 / 22; 1.7 / 21; 1.7 / 23; 1.7 / 17 |
  | the battle plans opened; again; a plan made; a tool's options; the pen drawing; at rest | 1.6 / 22; 1.3 / 6; 1.7 / 4; 2.4 / 6; 2.0 / 41; 1.2 / 3 | 2.1 / 50; 2.5 / 15; 2.1 / 35; 2.8 / 26; 2.3 / 30; 2.3 / 32 |
  | the Strategic Effects opened; again; scrolled; the other tab; back; searched; at rest | 1.3 / 12; 1.3 / 34; 1.4 / 4; 1.2 / 31; 1.3 / 11; 1.3 / 21; 1.2 / 10 | 1.7 / 26; 1.6 / 16; 1.7 / 19; 1.7 / 30; 1.9 / 22; 1.9 / 26; 1.9 / 23 |
  | the go-to box opened; typed into; at rest | 1.2 / 26; 1.2 / 22; 1.1 / 3 | 1.5 / 20; 1.5 / 24; 1.5 / 17 |
  | the switch to compact, and back: the BICE screen up; the battle plans up | the worst frame 34 and 44; 38 and 36 | 58 and 37; 39 and 43 |

  At rest a frame allocates 8 KB with the BICE screen, the tutorial or the options up, as with none; 16 with the battle plans, whose strokes their screen gathers each frame, the Strategic Effects or the go-to box.
- **Tried in the game**: a plan made, named, saved, hidden and shared, a historical one taken over, the delete's question, every tool, an option, the words' prompt, the pen, the card dragged by its head;
  the effects' two tabs, their search, a condition's tooltip, their list dragged to its end and through a switch of density; a province typed and gone to; the player's name and an address typed, the log of a
  connection nobody answers; the USA's trades in 1960; the tutorial at `compact`; a canvas of 1,368 by 771 with an event over them. Not tried: a found game's row; the front end's windows are not measured,
  `--perf` being the session's; the ways in and out by eye.

### Found while building the headquarters a unit is put under and the victory conditions

Stage 2 (2026-12-22): `attachment_selection_panel` and its row, `vc_window` and its row (`aims.ui`), at `default` and `compact`; they were the last windows of the game itself on the `.gui` files'
look, and never had a scene. The language needed nothing new:

- **What a text says in one piece is two facts of the row's**, `province` and `distance` of the commander's `location`: an element left out (`omit`) is not made, and a binding to it shows nothing.
- **A window as high as its rows**, up to the screen's foot, is a list with `uneven = yes` and a `most_height` in a window of no height with a `keep`; a country in no faction has the
  victory conditions' tallies and one line under them, and the window is no higher than that.
- **A window freed by its screen as another is rebuilt** goes through `CGuiWindow.Leave`: hidden already it is freed at once, on its way out after that.
- **The victory conditions were made again every frame for a country in no faction**: the screen compared the faction with the one it had last made rows for, and had made none.
- **Measured** on an export, BlackICE, Germany, 1936, 2026-12-22, milliseconds a frame, median / worst; with no window up a frame's worst is 2 there, and 32 with the clock running:

  | | paused | the clock at the top speed |
  | --- | --- | --- |
  | the victory conditions opened; again; at rest | 2.0 / 19; 1.3 / 31; 1.3 / 4 | 2.3 / 70; 2.2 / 42; 2.3 / 24 |
  | the headquarters opened; again; scrolled; at rest | 1.4 / 10; 1.4 / 12; 1.6 / 28; 1.4 / 2 | 1.8 / 23; 1.9 / 27; 1.8 / 20; 1.8 / 19 |
  | the switch to compact, and back: the victory conditions up; the headquarters up | the worst frame 51 and 45; 52 and 33 | 36 and 45; 34 and 34 |

  At rest a frame allocates 16 KB with either up, as with none. **Over the budget of 25 for a frame**: the first opening of the victory conditions with the clock running, one frame of 70 in one run, whose
  collections fell in the same phase; not taken apart further.
- **Tried in the game**: a division detached and put under another corps, which its panel then showed over it; the list scrolled, with the order of battle opened beside it, at `compact` and on a canvas of 1,368 by
  771; the victory conditions as Germany, as Italy in no faction and as the USA in 1960 with eleven met, at both densities and on that canvas, a condition's tooltip, an event over them, the
  Strategic Effects opened in their place. Not tried: a fleet or an air unit attached; the list opened over the leaders' window; the victory conditions' own close key; the ways in and out by eye.

### Found while building the battles' markers, the end screen and the loading screen

Stage 2, its last three (2026-12-22): `openhoi_battle_marker` (`markers.ui`), `back_end` with its two rows (`endscreen.ui`), `openhoi_loading` (`loading.ui`); four scenes and two generators of 750
lines gone. What the language had not, and now has, each in its section above: the kind `marker` drawn; a `turn` bound; a meter's `tip_past`, `hot`, `cool`, `glow` and `next`; the change `type`, a slide's `by` and
`fading`, `first`; a node's `sweep` of its own meter or number; a window of the engine's own. Where the text above proved silent or wrong:

- **What stands on the map is a node, not a control.** The text had a marker stand on whole pixels of the map, as the scene did: a control's place is snapped to whole units of its parent's. Under a node of its own, scaled
  against the camera, it stands exactly where the camera has the map, and a unit in it is one of the interface's.
- **It is made once and comes once**: brought back into the view it is there, though a window shown again plays its `enter`.
- **A node's animation moved what the surface paints and left the elements in it where they were**, and a fade reached no colour under it but its own: the columns of the end screen hold lists, flags and buttons. Now
  all that stands in a node goes with it (`CUiSurface.CarryElements`, `RepaintUnder`); a `view` and a `group` have their own way, as before.
- **An icon its files turn in its place** - the end screen's shield, a quarter round - was fitted by its size unturned, and stood beside its box: it is fitted by the room it takes as it is turned.
- **A part's words bound to a fact never played their `change`**: only an element told its surface that its words were others.
- **A meter's blocks remember when they were lit** (`CUiBlockHeat`): how hot one is cannot be worked out from the old value and the new, as a change comes before the last has cooled.
- **The loading screen's files are read twice**, once by themselves beside the load and once with the game's, some 100 ms of a worker's time: the game's own reading is checked against the `.gui` files, which are not read yet.
- **A straight start has no share of its load to show** (`--country=`, `--load=`): the order its lines come in is none the loading screen knows (`CLoadingSteps.Orders`), and its blocks stay dark; so they did.
- **Only a land battle the player has a part in has a marker**, as the original's: none for a battle at sea, in the air or a bombing.
- **Words that wait are painted as a letter comes**, not each frame (`CUiValueChange.Standing`): the loading line's points tick for as long as a step takes.
- **Measured** on an export, BlackICE, 1936, 2026-12-22, milliseconds a frame, median / worst, a land battle's marker on the screen:

  | | paused | the clock at the top speed |
  | --- | --- | --- |
  | Italy, close by: at rest; the map moved; zoomed | 1.8 / 25; 2.0 / 3; 2.1 / 11 | 2.2 / 59; 2.3 / 24; 2.5 / 25 |
  | Poland at war with Germany, from further off: the same | 2.0 / 26; 2.3 / 10; 2.4 / 3 | 2.3 / 41; 2.5 / 40; 2.7 / 45 |
  | the switch to compact, and back | the worst frame 69 and 56; 80 and 57 | 60 and 67; 56 and 71 |

  Paused, the interface language allocates nothing and lays nothing out as the map moves or is zoomed with a marker up; the worst frames at rest hold a collection of the run's own start, or with the clock running the turn of a day.
  The 1960 save has no land battle, so many markers at once are not measured.
- **The time a load takes**: on an export, a new game as Germany, from the start to the memory given back at its end, with the scene and with the window in turns, three times each: 17.3, 17.5 and 17.4 s; 17.7, 18.1 and 18.2. Some half
  a second more, in the reading of the world on sixteen threads, whatever the window goes on to do - with nothing in it moving it is the same. It is the runtime's compiling as it runs, by one thread and in turn: with
  `DOTNET_TieredPGO=0`, which leaves the measuring of hot methods out, that stage takes 5.7 s with the scene and 5.8 with the window, where it takes 6.8 to 7.3 as shipped, and twenty days of play
  after it 11.8 and 11.7 s where they take 12.3 and 12.1. Not changed here: it is the whole engine's.
- **Tried in the game**: a battle's marker for the attacked and the attacker, going well and badly, its battle opened by a click, the map moved and zoomed under it, the clock at top speed, at both densities and on a narrow canvas;
  the end screen as Germany defeated and as Britain victorious, its columns rising, its way out pressed; the loading screen from the program's start to the main menu, from the lobby's Play into a game and back from the end screen; the six
  country screens, BICE's and the victory conditions after it all. Not tried: a stalemate; a Wiki key on the end screen, of which BlackICE declares none.

### Found while building the lobby

Stage 3, its first half (2026-12-22): `lobby` with its rows, `singleplayer`, `option_window`, `openhoi_lobby_rules`, `openhoi_lobby_replay`, `openhoi_lobby_save_folder` and the lobby's `victory_conditions_window`, all in
BlackICE's `lobby.ui`; seven scenes, two shaders and four scripts gone, and with them the last generator: one scene is left, the main menu's. What the language had not, and now has, each in its section above: a `lean` group that holds
elements and moves, `dim`, `sway`, the animation `lean`, `stay`, an item's `text` and `self`, `verbatim`. Where the text above proved silent or wrong:

- **"The hit areas need no reading back" (the lean sketch) held for the surface's own keys alone.** The lobby's slabs hold lists, flags, a chat to type into and four windows of their own surfaces: the plane is a
  viewport now and the pointer is read back to it, once, for all of them.
- **The lobby tells by facts**: `start`, the chosen start's name; `save_loading` and `save_name` while a save is read; `leaving` once Play is pressed. Its shields go to the place `shield_position` where the declaration has one, the chosen
  one marked; the windows made beside the lobby are put in it where it places them (`CLobby.TakesIn`).
- **Its coming and going are its own**: `frontend.txt`'s `lobby` block keeps the menu's fade, the camera and the focus, and its groups are gone; `leave` in `game_start` still says how long the lobby has.
- **A switch of look took every node for one come anew**, and the lobby vanished and slid in again: what a node played goes on (`CUiSurface.GoOnPlaying`).
- **The chat's lines are broken by the room the declaration gives it** where that is less than the files' (`CLobby.Say`): the rows themselves are the files'.
- **`--perf=`, `perf:` and `look:` work in the front end too** (`Debug/CFrameWatch`).
- **Measured** on an export, BlackICE, 2026-12-22, 1788 x 1076, milliseconds a frame, median / worst: the lobby opened the first time 1.5 / 22, again 1.5 / 28 (a collection of 24 in it); at rest 1.3 / 1.7, nothing allocated,
  nothing laid out; a country chosen 1.4 / 42 the first time (15 MB of the map's colours and a collection) and 1.4 / 20 after; the options 1.2 / 19; the chat scrolled 1.2 / 1.7; the victory conditions opened 1.5 / 13, scrolled
  1.6 / 21; compact and back 26 and 7. The 1960 save read in the lobby: 1.1 a frame throughout, collections of up to 37, the worst frame 124 as its world is put on the map. A new game's load to the memory given back: 18.2 and 17.8 s
  with the scenes, 18.5 and 18.2 with this.
- **Tried in the game**: countries by the flags and on the map, the start, the saves and the folder's key seen, a save and the 1960 save chosen, the options and the rules pressed, a help's tooltip, the victory conditions opened, Play into its
  lightning, Back and in again, a game hosted with its rule on other files and its chat, both densities, a canvas of 1371 units, the density switched with the lobby up. **Not tried**: a second player - the kick and
  ban keys, a client's greyed lobby -, the replay keys pressed, the thunder heard.

### Found while building the game menu

`menu`, `menu_panel`, `menu_save` and `menu_message_settings` with their rows `save_game_entry` and `message_entry` (2026-12-22), in BlackICE's `gamemenu.ui`: never scenes, but `.gui` windows with baked pictures and
`window_motion`s, now a family with the options and the multiplayer menu - three pages on the options' slab over one veil. Where the text above proved silent or wrong:

- **A shortcut fired in a window on its way out**: Escape pressed again within the menu's `leave` went to its Close and nothing came of it. A button in a window that is going answers no key (`CGuiButton.IsGoing`).
- **An edit's line stood by its file's box** in every declared field - low, with the caret above it: the original takes the border twice for the line and once for the caret. In a declared window it is centred (10.3).
- **A checkbox had no `text`**, where a button had: the message settings' tabs draw a bar as wide as their word, whose words are another element of the file.
- **The menu stays up as one of its pages goes back to the buttons** (`ingamemenu.md`, section 2), and says by the fact `paused` whether the game stands still under it: in a game of several players nothing does.
- **A page checked by itself has no height**, its menu giving it one: `UiCheck` finds a list that fills it with nothing to take. A `least_height` on the list says what it needs.
- **The message settings' rows are made as they come near view** (`CGuiListBox.AddLater`), their boxes as the settings stood when the list was filled, so that Reset still leaves them as they were.
- **Measured** on an export, BlackICE, 2026-12-22, 1788 x 1076, milliseconds a frame, median / worst: the menu opened 1.6 / 18, again 1.3 / 40 (a collection in it), at rest 1.1 / 1.5 with 8 KB a frame, less than the game with no menu
  over it; the save dialog 1.6 / 5; the message settings 1.9 / 14 and a kind of message chosen 1.4 / 14, where making every row at once took 113 and 67; scrolled 2.0 / 4; the density switched in 44 and 42, with a collection in each. The menu opened
  with the clock at its top speed: 2.1 / 24.
- **Tried in the game**: a game saved, saved over with its question, a save's row pressed, a name typed; Resign's and Quit's questions; the options; each switch of a message, a kind chosen, the list scrolled, Reset and Close; Escape from
  each page and out, twice in a hurry; both densities, a canvas of 1371 units. **Not tried**: a game of several players, Resign and Quit agreed to, a folder of many saves, the music heard hushed.

### Found while building the main menu

Stage 3's second half and the last scene (2026-12-22): `mainmenu_panel`, `openhoi_menu_continue` and `openhoi_menu_credits`, in BlackICE's `mainmenu.ui`, 1,575 lines of scene gone. The user chose among three ways: the bar said in
the language, the searchlights and the snow as `.shade` files of the mod's, the guns the engine's effects. The photograph, its smoke, its fires, the name and the lightning stay `frontend.txt`'s. What the language had not, and now
has, each in its section above: `raise`, `with_scene`, three effects, `season`, `lit_for`, `walk` and `focus`, a sound's `leave`. Where the text above proved silent or wrong:

- **"An effect may stay in the renderer's own language" (15.1) was not needed for the searchlights**: laid on the photograph's own rectangle, a shader has its place in the picture and in the name's as `uv`, and hides a beam
  behind the dark roofs by the photograph and not by a screen read. The guns are the other way about: a few short lights, which a shader would work out for every pixel of the sky.
- **A picture read blurred needs its halvings**, which a PNG has not: the material makes them (`CUiMaterialBank.Halved`).
- **A `free` counted a child hung out past both its edges as wide as it is**, and made the window wider than the screen by the far overhang: what hangs out there asks no room (`CUiLayout.PastEnd`).
- **The hover sound played again as a lit key was pressed**: it plays as a node comes to be lit.
- **The arrow keys had never worked in the menu**, its scene's neither: `Main._Input` stops them.
- **A button of a text sprite with no font is untouchable**, as in the original (`CGuiButton.IsBlank`), in a declared window too: a `.gui` file written for the engine alone gives its buttons one.
- **The menu tells by facts**: `entered` on its first strike, `dimmed` while something is open over it, `leaving` as Continue is pressed, `away` from Single Player until Back (`frontendlook.md`, section 7), `continuable`, and `credits` while the credits roll over it, for a look whose picture is too bright for them. A panel whose declaration has a word for `dimmed` stays under what is opened.
- **`lightning_strike`**, the flash over everything with its thunder, is one template for the lobby's Play and the menu's Continue.
- **Measured** on an export, BlackICE, 2026-12-22, 1788 x 1076, milliseconds a frame, median / worst: at rest 2.5 / 3.2, nothing allocated, where the scene took 2.8 / 3.4; the graphics card's part 1.6 where it was 1.2; a section stood up
  2.5 / 9, the next one 2.6 / 7, by the arrows 2.6 / 29 (a collection in it); the credits 2.5 / 19; the options over it 2.7 / 11, away again 2.6 / 22; compact and back 11 and 10; the lobby opened 1.2 / 25, back 1.5 / 2.4.
- **Tried in the game**: each section pointed at, the arrows and Enter, the credits rolled and put away, the options and the multiplayer menu over it and back, the lobby and back, Continue into its game, a game resigned and the menu
  made again, no save to continue, both densities, a canvas of 1371 units, on which no words run over each other any more. **Not tried**: the sounds heard, the menu in another season, a wide screen.

### Found while building the windows that were left

The windows BlackICE still had on the `.gui` files' look (2026-12-23), all but the credits, which the user leaves as they are: the six windows a diplomatic action opens with their rows, the notice, the
victory conditions met, one kind of message's settings, unit deployment, the map modes' list and legend, the restructure window, a playback's bar and its lists, the chat in play, the console; and what windows
already declared made of the files' own rows - a goal, a claim's flag, a strategic resource, a battle's modifier, what a brigade teaches, a line of the log and of the lobby's chat. No capability of the language
was wanting but one. Where the text above proved silent or wrong:

- **A window its screen puts by something of the screen's** - the map mode's button, the pointer - is told of it by facts before it is put up (`button_right`, `button_top`, `rows`; `pointer_x`, `pointer_y`), which its
  `place` reads as any figure: `left = "fact.pointer_x"`. A position the screen sets on a declared window does nothing (11.1). What stands beside another *window* needs none: `window:openhoi_replay_bar.bottom`.
- **A list drawn `face` still showed the ground its file gives it** (`backGround`), the console's white frame: it does not now (10.3).
- **A `box` laid its entries by the width their file gave them**, a declared entry having its own only once laid out: tabs and signs stood over each other until something else laid the box again. It lays
  them again as its first entry takes its size.
- **A line a screen breaks to its file's width** (the chat's) is given a declared row whole, which wraps it as wide as its list is.
- **An expression in a material's `params` was read as plain words** and drew magenta, though 15.2 allows it: a quoted text there that names a token and parses is one now. Found by setting pictures of
  every family of windows beside those taken before the colours were moved.
- **The log is written again whole with every message**: its lines are made as they come near view (`CGuiListBox.AddLater`), as they must be to be declared.
- **Facts**: `placing` of the deploy menu (`none`, `unit`, `join`, `building`), `level` of a unit's row in the expedition's list, `arms` of a line of the restructure window, a combined arms group's number. **Marked
  chosen** by their screens for a look to show: the war goal being set up, the kind of unit listed, a unit unfolded, what the map waits to be shown a place for.
- **Left to the engine's own drawing**: a leader's trait and a trade's good, a picture alone in an empty window - hundreds of the first at once in the leaders' list, with nothing for a style to draw; the two
  empty-chart notes of the statistics, never shown in a declared one; the credits.

**The colours written out in the windows' files are the theme's** (2026-12-23): 617 in 34 files, 256 different, 209 tokens now, each named by what it is for; the shaders' own colours given them by their
materials' `params`. Light and shadow are steps of one colour each (`gleam`, `night`), the accent's warmth steps of `warm`, so that a theme changes a family by one line. Twenty-nine colours went into one no
further off than three of 255, or five of its opacity. `UiCheck`'s *not themeable* finds no colour any more.

- **Measured** on an export, BlackICE, 2026-12-23, 1788 x 1076, milliseconds a frame, paused, median / worst: a plain question opened 2.3 / 16, a trade 1.9 / 26, again 1.8 / 26, its bar dragged 1.9 / 22, a licence 1.8 / 26, units
  lent 1.9 / 24, the kind of them changed 1.9 / 42 (a collection in it), a technology shared 1.9 / 15, a war 2.0 / 7; at rest the windows allocate nothing; the density switched over the war dialog in 37. With the clock at its top
  speed, where the hours themselves take most of the worst frames: the map modes' list 2.0 / 64, the console 2.2 / 27, the restructure window 2.4 / 46.
- **Tried in the game**: each dialog at both densities, a unit unfolded and ticked, a licence chosen and its runs set, a trade dragged, a war declared by a goal that asks for a region; a unit joined to another from
  deployment and a building chosen; the map modes' list and legend, the console, the chat hosting alone, a message kind's settings, the victory conditions met, units dealt into a template, the replay bar, its countries
  and its dragging; deployment, legend and console on a canvas of 1371 units. **Not tried**: the dialogs with their contents on so narrow a canvas; Accept on a trade, a licence, units lent or a technology; the restructure's order
  given; the notice as the game brings it up; the list of a playback's saves (the recording at hand had none); a second player in the chat; a goal that asks for a country (none of BlackICE's does).

### Found while making small windows work

A window of 1024 by 768 (2026-12-23, the user's word that it has to work): `canvas`, a density's `parent` and `offered`, and BlackICE's density `small` (sections 6, 8.3 and 18). `least_scale` was tried at 0.7,
0.75 and 0.85 on the interface in play, Production, Diplomacy and Intelligence: at 0.85, a canvas of 1205 units, Diplomacy runs off the screen with its way out; 0.7 fits as 0.75 does and is smaller to read.

- **The least text size is what broke the layouts, more than the room did.** `least_text` is in the screen's pixels (9.4), so at 0.75 its 11 pixels are 14.7 units, and every text of 9 to 13 grew to that: figures
  over each other, columns past their plates. `small` says 9, twelve units at 0.75, which reads well in the files' typefaces.
- **What stands under the tabs measures from a token** (`under_tabs`, `page_top`, `page_drop`), so one density moves every panel under the row the alerts have there.
- **A frame or a colour a style's layer, or a block in a node, takes from an element** (`frame = "[element:alerticon.frame]"`) was not followed: only a node's own keys were. An element set after the first
  painting kept its first picture until something had the window laid out again - every alert an hourglass from the game's first day. Followed however deep it stands now (`CUiSurface.WatchBound`).
- **Measured against the files before** with the same engine: the interface in play, the six country screens, the division designer, a technology and BlackICE's page at 1920 by 1080 and 2560 by 1080, both densities -
  the same to the pixel but for the waving flag. Resized with a page open from 1920 by 1080 to 1024 by 768 and back: each as when opened at that size.
- **Tried in the game** at 1024 by 768, and the pages at 1280 by 720 and 1366 by 768: the pages, the builders, the automatons, the statistics, the strategic warfare, the unit panel, the order of battle, the
  leaders, an air unit and its orders, a guarantee, a battle, a province, the desk's windows, the menus, the lobby. **Left as it is**: the air orders stand under the outliner where that is open. **Not tried**: the
  orders of land units and fleets, the restructure and reorganise windows, the diplomatic dialogs with lists in them.

### Found while taking the user's review to every screen

The rules the user's review of the pictures gave for every screen (2026-12-24), put into BlackICE's shared styles and proved on Diplomacy. What the language had not, and now has:

- **A list's `gap` and `border`** (10.3): a row is a card with room round it, no longer a strip with a hairline under it. The original's lists touch, and theirs do still.
- **A box's `scroll = glide`** with its `gap` and `rail`: a faction of forty members was forty flags laid over each other.
- **A text element's own `text`**, and the format **`tidy`** (13.3).
- **A patch on a window inside another, by the name it is declared by** (`country_diplomacy/country_info`), was passed over where that window is laid out by the one it stands in: compact's
  six figures were never the patch's.
- **What the screens now tell** (13.4): a request's `answer`, how likely it is from nought to five; a licence's `money`; a war's `asks` (`war`, `goal`) and the `goal` set up; the chosen
  country's `unity`; a goal's name and country in its own row, `goal` and `country`; `goals_by` and `goals_at`. A trade's sliders mark where they move nothing (`CGuiScrollbar.Mark`).
- **The bar of compact's own** (`hud.ui`): its rail, its tabs and the offers' place are blocks a patch replaces, the clock beside the nation's name, the alerts in a row of their own under the tabs. What
  stands in the bar from elsewhere follows by `node:` alone: the alerts, the offers, the Wiki's key. Nothing in the engine changed for it.
- **A list scrolled by its rows' heights can stand at its end** (`CGuiListBox.ShowLast`), its rows not all made yet: the message log, a row a message where its row is declared, broken by its own text. Such a
  list is as high as its rows and its gaps come to (`CGuiListBox.HasOwnHeight`): the outliner gives it no height.
- **A unit's row in the outliner tells how deep it stands** (`fact.level`), so that it ends with its list however far in it begins; its name is whole there and fitted by the row, not cut at 21 characters.
- **`screen_open = any`** (13.2): the outliner's handle is not shown beside a screen, whichever is open.
- **A status line is one row of a declared list**, broken by its own text at the list's width - the screen broke it at the width of the original's box -, and none is said twice.
- **A rail goes with its list as its screen hides it**, and **an element's `tooltip` is the one of the variant on screen**: the first was left standing beside a hidden list, the second stayed
  the default density's in compact.
- **A ring closes** (10.3): slices of whole percents that rounding left a little short of a hundred, or past it, are drawn over the whole turn
  and pointed at so (`CGuiIcon.WholeTurn`); the original's pie keeps its gap.
- **A template of several nodes is a `stack`**: rows of a part used in a `row` need a `row` of their own in the template. **A parameter must not have the
  name of a child's key** (`align`, `gap`): the `use` takes it as its own.
- **What Production and the builders wanted**: a list's `across`, for technologies in columns; the formats `after`, `trim`, `first`, `places` and `change`; a native
  page's opener as a part of its host's window (`productionscreen.md`, section 10). A counter's picture (64 by 64) has its art in the upper middle of it: drawn at its own
  size it wants a margin of 8.5 over it to stand in the middle of a row. A template whose height is `fill` in a window with no height of its own is nought high and
  the window is centred by that.
- **A script finds a row by what it says**: `press:diplomatic_country_entry/country_button@France` is the one whose window has those words, whatever place a list that keeps its rows has given it.
- **A script's `press:`, `click:` and `over:` find a `key` of a window's own** by the `name` its declaration gives it (`CClickAims`), after whatever elements have the name: `openhoi_bice_window/part_trade`,
  the second such in a list `good#2`. Such keys had to be pressed at a place before, another in each density.
- **What the statistics wanted of a `table`** (10.2): rows with a gap, columns with a most, and columns moved `across` under the first where sixty cannot be read side by side. The words share the room as they need it, one
  that would come under its least having that and the others the rest: scaled together they ran past a table they fitted.
- **A window put at a place that one density fills and another leaves to itself** is let off the width it was given as the look changes (`CUiSurface.AskAgain`): the pages' rows of a column are keys as wide as
  their words in compact.
- **A table's rows are drawn for four milliseconds a frame** and the rest in the next, with only the columns moved across that are near sight, and a chart's legend is made as it comes near. Measured on an export, the USA of 1960
  - 13,500 brigades, 55 allies, 3,900 ships sunk -, paused, milliseconds a frame, median / 99th hundredth / worst, the worst the one frame a page is worked out in: no screen 1.4 / 1.9 / 26; the statistics
  opened 1.8 / 6 / 43; at rest 1.5 / 1.9 / 2.1, 8 to 16 KB as without them; the allied armies 1.6 / 2.3 / 95, the buildings 1.7 / 2.3 / 64, the brigades 1.6 / 2.6 / 80, scrolled 1.6 / 2.0 / 5.8, sorted 1.9 / 4.5 / 20,
  moved across 1.7 / 3.0 / 4.3; the charts 2.8 / 4 to 6 / 48 to 95; the ships sunk 1.8 / 3.3 / 29 to 70, from 144 before; the warfare opened again 1.5 / 1.9 / 19, a kind 1.4 / 2.0 / 41 to 68. The BICE screen opened 1.6 / 12 / 30, a
  part 1.5 / 5 / 34 to 63, the tutorial 1.6 / 28 / 52, both at rest as without them.
- **Technology done again by his mock-up** (`technologyscreen.md`, sections 7 and 8), and nothing new in the language for it: pages, branches, a tree of each folder drawn in panels with
  its arrows from data, a panel over the screen, a search. Found on the way: in a `free` a child's place is written in shares (`"33.333% + 8"`), `parent.width` being nought there; a
  window a screen puts in hears its own facts by a surface of its own, so by an `enter`; **the pointer at rest under a panel that comes up is told of it** by the screen
  (`Viewport.UpdateMouseCursorState`), or the tooltip of the card pressed stayed over it; the first tree drawn made its letters' distance fields in that frame, 160 ms, until one was drawn behind the
  loading screen (`CCountryView.DrawnUnseen`). Measured on an export, Germany, 1936, paused, milliseconds a frame, median / 99th hundredth / worst, the worst of nearly each a collection:
  no screen 1.8 / 2.3 / 3.6; the first opening 1.5 / 2.8 / 30; at rest 1.4 / 1.6 / 24, 16 to 24 KB as without it; another branch 1.7 / 3.4 / 31; a category opened 2.5 / 22 / 57, another 1.6 / 2.1 / 53;
  its tree scrolled 1.8 / 13 / 39; a technology chosen 1.8 / 2.3 / 24; the search typed into 1.5 / 3.2 / 53; the switch of density 3,298 surfaces in 24.
- **The windows on the map** (theatres, orders, battle, province, deployment, map modes): nothing new in the language. Found on the way: **a `replace` of a block that is a row
  puts its nodes one under another** - what is replaced is the block's content, not its kind: put the row inside the block; a window with no height, only a `bottom`, hangs from it
  and is as high as its rows; a text over a row's key that answers a tooltip of its own (`SetTooltips(..., "name")`) hides the key's `off_tooltip`, so a declared row's
  key answers alone (`COrdersWindow`); a sign taken off a small picture by a shader (`glyph.shade`) takes the mean of several points of it for each pixel of the screen,
  or a line thinner than a pixel is dots.
- **What the front end wanted** (`frontend.md`, `frontendlook.md`, `gameoptions.md`, *Ours*): an `edit`'s **`typed_in`** (10.3); **a material's figure bound**, `photo_high = "[fact.scene_high]"`, as a layer's
  frame and colour are; a window its screen puts in one of two others goes where a declaration has a place for it (`CGuiWindow.PutsIn`: the sway's and the lean's rows). Its screens tell: the lobby `between_machines`
  (`yes`, `no`) and `saves` (`some`, `none`, `none_found`); the victory conditions' drawer `chosen` (`some`, `full`, `over`); the card that asks `asks` (`name`, `address`); the row of the games found, for the one
  that says there is none, `found` (`no`); the message settings `listed`, the name of the tab whose kind is listed; a save's row in the game menu `saved_country` and `saved_date`; the main menu's panel `scene_high`.
  A window drawn inside a group is over what the group draws after it: the main menu's two side sections stayed lit in its dimmed bar, and darken by the panel's fact themselves.
  Measured on an export, BlackICE, 2026-12-24, a window of 2556 by 1056, milliseconds a frame, median / worst: the main menu at rest 3.2 / 4, nothing allocated; the multiplayer menu opened over it 3.3 / 34, a
  collection in it, again 3.3 / 4; the lobby opened 1.3 / 17, at rest 1.3 / 2, nothing allocated; its saves 1.5 / 7; the victory conditions scrolled 1.3 / 2; compact and back 1.3 / 9 and 8.
- **What the unit panel, the order of battle, the cards and the leaders wanted** (their own documents, *Ours*): the action `close = yes` is built (13.5); **a declared list makes no more than five of
  the rows it still owes in a frame** (`CGuiListBox.AddLater`), but all at once where it is filled again in place, or its rows would blink; **an `edit` laid out wider than its file has it
  takes as much as it shows** (`CEditText.InnerWidth`): a unit whose name was as long as the original's box could not be renamed. A text's least is its widest word with `fit = ellipsis` too: what must
  give way before a figure beside it does stands in a container with `clip = yes`. A panel that must end above the log where another has pushed it over that has it by a fact the screen tells,
  `most_height = "... - min(fact.pushed, 1) * @size.un_by_log"`.
  Measured on an export, paused, milliseconds a frame, median / worst, the worst of nearly each a collection of 20 to 38: Italy, 1936, a division 1.8 / 18, a corps 1.8 / 17, a theatre 1.9 / 47, at rest 1.3 / 4
  and 24 KB, the order of battle opened 1.6 / 34, scrolled 1.8 / 28, the leaders opened 2.2 / 45, scrolled 1.7 / 41; the USA, 1960, a fleet of 274 ships 1.5 / 27 (was 190: its rows were all made as it was chosen), its
  list scrolled 1.9 / 24, a theatre of 566 units 1.5 / 29, the order of battle opened 1.7 / 29. A script's `press:` by a name looks through every node, 20 ms and 10 MB of its own: what is measured is pressed by its place. **A window's list as high as its rows stayed as high as another look's**
  after a switch: the height it wanted was compared with the one last told, not with the one it was laid out by (`CUiSurface.PlaceList`).
- **The events, the dialogs, the desk's windows, the victory conditions, a playback's bar, the chat and the console** (their own documents, *Ours*): the child's key `yields`
  and a grid's count of columns out of a fact (10.1). What the screens now tell (13.4): an event's `options`, how many, `option_letters`, how long the longest is, and `at_left`, 1 where the player has
  events there; **a yes-or-no dialog's `asks`** - `DISBAND`, `DISBAND_ALL`, `CONSTRUCTION`, `CONSTRUCTIONS`, `TRADE`, `LEND_LEASE`, `DELETE_PLAN`, `OVERWRITE`, `NOT_SAVED`, `LEADERS`, `PRIDE`, `LAW`,
  `RESIGN`, `QUIT`, `PUPPET`, `LIBERATE`; an offer's none - **and what it is asked of**, `subject`, `subject_about`, `subject_sign` (a sprite) and `subject_size` (a frame of `GFX_counter_size`), each `none`
  where there is nothing to tell (`CDialogSubject`), so that a mod's keys say what they do; the plans' `plans`, `naming` and `tool`, a plan's `file`; the go-to box's `found`
  and `more`, a province's `province`, `region`, `country` and `owner`; the replay lists' rows (`docs/replay.md`). A plan's colours are pictures of their own (`CGuiButton.Swatch`), its sprite having four frames.
  Measured on an export, Italy, 1936, paused, milliseconds a frame, median / 99th hundredth / worst, the worst of nearly each a collection: an event 1.9 / 3.6 / 21, two more on it 1.6 / 2.8 / 27, at rest
  1.1 / 1.3 / 3 and 8 KB; a plan's tools 2.0 / 2.7 / 7, the pen drawing 1.4 / 3.0 / 30, at rest 1.2 / 1.4 / 2; the effects opened 1.8 / 2.8 / 48, scrolled 1.5 / 4.0 / 28; the finder typed into 1.4 / 2.2 / 29. With
  the clock at its top speed the events' frames were no longer than those without one, 40 to 70 at the worst against 90.

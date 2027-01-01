# The interface language: what each piece showed as it was built

The spec is [`uilanguage.md`](uilanguage.md), and what holds is there. This is the record beside it: what was found as each
piece of it and each of BlackICE's windows was built - where the spec's text proved silent or wrong, how it was built then and
what was measured -, in the order built. "Section 13" and the like are the spec's; "not built" and "not tried" are of the time the
piece was built, and what is still so is in the spec's *Not built* and *Not established*.

## Found while building stage 0

`lib/OpenHOI3.Content/Ui`. Where the text above proved unreadable or silent; each is how it is built, to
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

## Found while building the shading language

Stage 0's reader, checker and writer (`Content/Ui/Shading`) and `brushed`. Every written text below was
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

## Found while building Interface/Ui

`lib/OpenHOI3.Interface/Ui`, the folders `Tokens`, `Conditions`, `Bindings`, `Tree`, `Styles`, `Shapes`,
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

## Found while building src/Ui

`src/Ui`: `CUiClient`, `CUiBuilder`, `CUiSurface`, `CUiCanvasPainter`, `CUiAnimator`, `CUiInspector`,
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
  section 22 is the stage's proof. In a game, as 20.2 has it, it is not built.
- **Godot 4.7.1 compiles a shader when its uniforms are first asked for, not as `Shader.Code` is set** (headless;
  15.4 step 3 has it at the setting): the logger listens until `GetShaderUniformList()` has answered. Godot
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

## Found while building UiCheck

`tools/OpenHOI3.UiCheck` and `lib/OpenHOI3.Content/Gui/COpenTypeReader` (`docs/uicheck.md`). Where the text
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
  has another by itself, nor one not `offered` on a canvas over its own. A density
  declared only inside a theme is no context of the density axis (`CUiAxisContexts.Of`) and is not tried.
- **`size = { @size.key @size.key }` is refused** by the reader ("a size token, where `size` wants a number"), where
  `width` and `height` take tokens - met writing the fake mod. Left as it is; a box's `size` of tokens would be a change
  to the schema.
- **Kerning is read** (20.2 said without it): set beside HarfBuzz on the shipped typefaces, advances alone were up to 0.84
  of an em off on a line, and with the pair kerning of `GPOS` the widths are HarfBuzz's to the unit where no ligature
  forms (`docs/uicheck.md`, section 4).
- **Not built**: *unused*, *differs*, `reference` and `sample_rows` (a list's rows are a later version's).

## Found while building the dialog

Stage 1's first proof: BlackICE's `DefaultDialog` and `DefaultConfirm` in its `interface/openhoi/ui/`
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

- **Measured** on an export, BlackICE 1936 as Italy, paused (`--perf` phases: the game menu, Resign pressed, at
  rest, Cancel): the files read in 15 ms; opening, the worst frame 23.6 ms (22.6 on the run before; the aim is 25), the 99th hundredth 5.6; at rest nothing
  allocated over the menu's own 16.0 KB a frame. Not measured: with the clock running.

## Found while building the leader window

Stage 1's second proof: BlackICE's `leader_selection_panel`, its rows, its trait filter and its search in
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
  as a material's shader, the masks' and the typefaces cost the first window opened 25 ms; twenty-four at a time, and none declared `prepare = never`.
- **Freed by steps** (`CFreeBySteps`): 150 rows freed at once held the frame 36 ms. The list hands them over first
  (`CGuiListBox.HandOver`): a switch of density lays a hidden window out too, and met rows that were gone.
- **Measured** on an export, BlackICE 1936 as Italy, paused, some 150 leaders: opening, the first time and again, no frame
  over 25 ms by its own work - the collector's pauses, 33 to 55 ms on a heap of 1 GB, come with any window or none; at rest
  the median allocated a frame is what it is with the unit's panel alone (24 KB); the wheel's worst frame 6.5 ms, closing's
  7.6. `--perf` writes any frame over 25 ms. Not measured: with the clock running; the scenes' own figures beside these.

## Found while building Diplomacy

Stage 1's third proof: `country_diplomacy` and the thirteen windows in it, in BlackICE's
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

**The `lean` sketch** (section 22), beside it: three keys on a leant plate in the page's header, no art, tried in a game and not kept.
A `group` with `effect = lean` is drawn flat into a buffer of its own (`src/Ui/CUiLeanBuffer.cs`), as large as the group and some
room round it, and shown through `UiLean.gdshader`; its keys lit under the pointer and were pressed where they are drawn. **The hit
areas need no reading back**: a perspective keeps straight lines straight, so each outline's corners go through the same mapping
(`CUiLean`) and everything that asks where a node is pressed has the answer. So the main menu's bar can be said. **What is
missing for it**: an element drawn `own` in a leaning group - its picture is a node of its own, not in the buffer, so only what
the surface draws leans - and the lean itself moving, for the bar's entrance. `tilt`, `sway` and `fade` wait at 1.2.0.

## Found while building the events' and the messages' cards

Stage 2's first family: `EventWindow`, `Event_Province_Window`, `DefaultPopup` and `CombatStartPopup` in BlackICE's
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
- **Measured** on an export, BlackICE, Italy, against 19.2's budgets, milliseconds a frame (`--click=` with
  `event:`), paused, median / worst: one event coming up 3.2 / 20.9; two more, a deck of three, 2.8 / 32 of which 29.5 the
  collector's; shuffled 2.4 / 5.2; an option pressed 2.8 / 37 of which 31 the collector's; at rest what the menu allocates with
  no window. With the clock at the top speed: 3.8 / 28, 3.9 / 23, 3.9 / 25 and 3.9 / 24, where the same run with no card up has
  3.6 / 20 and frames up to 31 of its own. `UiCheck` finds nothing on the four but notes.
- **Not built**: `scroll` across; `animate` of an element drawn by its own picture (its layers move, the picture stands); an
  element drawn `own` inside a `scroll` is moved with it and not cut at its edge.

## Found while building the in-game interface

Stage 2's second family: the top bar and the Wiki's key beside it, the alerts, the diplomatic offers, the bar at the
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
- **Measured** on an export, BlackICE, Italy, 1916 x 1076 (`--click=` with `perf:`), against 19.2's budgets. **At rest,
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

## Found while building Politics

Stage 2's third family, its first screen: `country_politics`, the eleven windows in it and its rows, in BlackICE's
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
- **Measured** on an export, BlackICE, Italy, 1916 x 1076, against 19.2's budgets, milliseconds a frame, median / worst, and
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

## Found while building Intelligence

Stage 2's country screens, the second: `country_espionage`, the windows in it and its rows, in BlackICE's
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
- **Measured** on an export, BlackICE, Germany, 1936, against 19.2's budgets, milliseconds a frame, median / worst, and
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

## Found while building Theatres

Stage 2's country screens, the third: `country_theatres`, the theatre chosen in it, its forces and its rows, in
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
- **Measured** on an export, BlackICE, Italy, 1936, against 19.2's budgets, milliseconds a frame, median / worst, and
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

## Found while building Technology

Stage 2's country screens, the fourth: `country_technology`, its home of the folders and the bar over an open one, the tree's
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
- **Measured** on an export, BlackICE, Germany, 1936, against 19.2's budgets, milliseconds a frame, median / worst; the worst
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

## Found while building Production

Stage 2's country screens, the last: `country_production` with its rows, the division designer with its `brigade_picker`, the flotilla's, the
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
- **Measured** on an export, BlackICE, Italy, 1936, against 19.2's budgets, milliseconds a frame, median / worst; most of the worst are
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
## Found while building the panels at the screen's side

Stage 2: BlackICE's three automatons - Sliders AI, LS Sliders AI, Trade AI - in `automatons.ui`, native pages that had only the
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
- **Measured** on an export, BlackICE, Italy, 1936, against 19.2's budgets, milliseconds a frame, median / worst:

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

## Found while building the unit panel and the order of battle

Stage 2: `single_unitpanel` with its eighteen rows and its two lists, `multi_unitpanel`, the reorganise window (`units.ui`); `oobbrowser`,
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
- **Measured** on an export, BlackICE, against 19.2's budgets, milliseconds a frame, median / worst; every paused frame over 25 has a collection in it:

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

## Found while building the orders, the statistics and strategic warfare

Stage 2: `land_unit_order`, `naval_unit_order`, `air_unit_order`, their rows and the date (`orders.ui`) at `default` and `compact`; five scenes and their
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
- **Measured** on an export, BlackICE, against 19.2's budgets, milliseconds a frame, median / worst; the frames over 25 have a collection in them; the 103 is the 13,549 brigades of the USA, 58 of it the page made by its screen:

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

## Found while building the options and the multiplayer menu

Stage 2: `menu_settings` and `menu_settings_ingame` with their four tabs and the four windows of rows OpenHOI3 puts in them (`options.ui`);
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

## Found while building BlackICE's own pages

Stage 2: the BICE screen with its four parts, the tutorial, and the six windows docked in the country screens (`bice_pages.ui`), at `default` and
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

## Found while building the battle plans, the Strategic Effects and the go-to box

Stage 2: `battleplans_window` with its tools, their options, the words' prompt, the three rows of actions, a plan's row and the pen; `modifier_window` with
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
- **Measured** on an export, BlackICE, Italy, 1936, against 19.2's budgets, milliseconds a frame, median / worst; the frames over 25 have a collection in them, or with the clock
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

## Found while building the headquarters a unit is put under and the victory conditions

Stage 2: `attachment_selection_panel` and its row, `vc_window` and its row (`aims.ui`), at `default` and `compact`; they were the last windows of the game itself on the `.gui` files'
look, and never had a scene. The language needed nothing new:

- **What a text says in one piece is two facts of the row's**, `province` and `distance` of the commander's `location`: an element left out (`omit`) is not made, and a binding to it shows nothing.
- **A window as high as its rows**, up to the screen's foot, is a list with `uneven = yes` and a `most_height` in a window of no height with a `keep`; a country in no faction has the
  victory conditions' tallies and one line under them, and the window is no higher than that.
- **A window freed by its screen as another is rebuilt** goes through `CGuiWindow.Leave`: hidden already it is freed at once, on its way out after that.
- **The victory conditions were made again every frame for a country in no faction**: the screen compared the faction with the one it had last made rows for, and had made none.
- **Measured** on an export, BlackICE, Germany, 1936, milliseconds a frame, median / worst; with no window up a frame's worst is 2 there, and 32 with the clock running:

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

## Found while building the battles' markers, the end screen and the loading screen

Stage 2, its last three: `openhoi_battle_marker` (`markers.ui`), `back_end` with its two rows (`endscreen.ui`), `openhoi_loading` (`loading.ui`); four scenes and two generators of 750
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
- **Measured** on an export, BlackICE, 1936, milliseconds a frame, median / worst, a land battle's marker on the screen:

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

## Found while building the lobby

Stage 3, its first half: `lobby` with its rows, `singleplayer`, `option_window`, `openhoi_lobby_rules`, `openhoi_lobby_replay`, `openhoi_lobby_save_folder` and the lobby's `victory_conditions_window`, all in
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
- **Measured** on an export, BlackICE, 1788 x 1076, milliseconds a frame, median / worst: the lobby opened the first time 1.5 / 22, again 1.5 / 28 (a collection of 24 in it); at rest 1.3 / 1.7, nothing allocated,
  nothing laid out; a country chosen 1.4 / 42 the first time (15 MB of the map's colours and a collection) and 1.4 / 20 after; the options 1.2 / 19; the chat scrolled 1.2 / 1.7; the victory conditions opened 1.5 / 13, scrolled
  1.6 / 21; compact and back 26 and 7. The 1960 save read in the lobby: 1.1 a frame throughout, collections of up to 37, the worst frame 124 as its world is put on the map. A new game's load to the memory given back: 18.2 and 17.8 s
  with the scenes, 18.5 and 18.2 with this.
- **Tried in the game**: countries by the flags and on the map, the start, the saves and the folder's key seen, a save and the 1960 save chosen, the options and the rules pressed, a help's tooltip, the victory conditions opened, Play into its
  lightning, Back and in again, a game hosted with its rule on other files and its chat, both densities, a canvas of 1371 units, the density switched with the lobby up. **Not tried**: a second player - the kick and
  ban keys, a client's greyed lobby -, the replay keys pressed, the thunder heard.

## Found while building the game menu

`menu`, `menu_panel`, `menu_save` and `menu_message_settings` with their rows `save_game_entry` and `message_entry`, in BlackICE's `gamemenu.ui`: never scenes, but `.gui` windows with baked pictures and
`window_motion`s, now a family with the options and the multiplayer menu - three pages on the options' slab over one veil. Where the text above proved silent or wrong:

- **A shortcut fired in a window on its way out**: Escape pressed again within the menu's `leave` went to its Close and nothing came of it. A button in a window that is going answers no key (`CGuiButton.IsGoing`).
- **An edit's line stood by its file's box** in every declared field - low, with the caret above it: the original takes the border twice for the line and once for the caret. In a declared window it is centred (10.3).
- **A checkbox had no `text`**, where a button had: the message settings' tabs draw a bar as wide as their word, whose words are another element of the file.
- **The menu stays up as one of its pages goes back to the buttons** (`ingamemenu.md`, section 2), and says by the fact `paused` whether the game stands still under it: in a game of several players nothing does.
- **A page checked by itself has no height**, its menu giving it one: `UiCheck` finds a list that fills it with nothing to take. A `least_height` on the list says what it needs.
- **The message settings' rows are made as they come near view** (`CGuiListBox.AddLater`), their boxes as the settings stood when the list was filled, so that Reset still leaves them as they were.
- **Measured** on an export, BlackICE, 1788 x 1076, milliseconds a frame, median / worst: the menu opened 1.6 / 18, again 1.3 / 40 (a collection in it), at rest 1.1 / 1.5 with 8 KB a frame, less than the game with no menu
  over it; the save dialog 1.6 / 5; the message settings 1.9 / 14 and a kind of message chosen 1.4 / 14, where making every row at once took 113 and 67; scrolled 2.0 / 4; the density switched in 44 and 42, with a collection in each. The menu opened
  with the clock at its top speed: 2.1 / 24.
- **Tried in the game**: a game saved, saved over with its question, a save's row pressed, a name typed; Resign's and Quit's questions; the options; each switch of a message, a kind chosen, the list scrolled, Reset and Close; Escape from
  each page and out, twice in a hurry; both densities, a canvas of 1371 units. **Not tried**: a game of several players, Resign and Quit agreed to, a folder of many saves, the music heard hushed.

## Found while building the main menu

Stage 3's second half and the last scene: `mainmenu_panel`, `openhoi_menu_continue` and `openhoi_menu_credits`, in BlackICE's `mainmenu.ui`, 1,575 lines of scene gone. The user chose among three ways: the bar said in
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
- **Measured** on an export, BlackICE, 1788 x 1076, milliseconds a frame, median / worst: at rest 2.5 / 3.2, nothing allocated, where the scene took 2.8 / 3.4; the graphics card's part 1.6 where it was 1.2; a section stood up
  2.5 / 9, the next one 2.6 / 7, by the arrows 2.6 / 29 (a collection in it); the credits 2.5 / 19; the options over it 2.7 / 11, away again 2.6 / 22; compact and back 11 and 10; the lobby opened 1.2 / 25, back 1.5 / 2.4.
- **Tried in the game**: each section pointed at, the arrows and Enter, the credits rolled and put away, the options and the multiplayer menu over it and back, the lobby and back, Continue into its game, a game resigned and the menu
  made again, no save to continue, both densities, a canvas of 1371 units, on which no words run over each other any more. **Not tried**: the sounds heard, the menu in another season, a wide screen.

## Found while building the windows that were left

The windows BlackICE still had on the `.gui` files' look, all but the credits, which the user leaves as they are: the six windows a diplomatic action opens with their rows, the notice, the
victory conditions met, one kind of message's settings, unit deployment, the map modes' list and legend, the restructure window, a playback's bar and its lists, the chat in play, the console; and what windows
already declared made of the files' own rows - a goal, a claim's flag, a strategic resource, a battle's modifier, what a brigade teaches, a line of the log and of the lobby's chat. No capability of the language
was wanting but one. Where the text above proved silent or wrong:

- **A window its screen puts by something of the screen's** - the map mode's button, the pointer - is told of it by facts before it is put up (`button_right`, `button_top`, `rows`, and `of`, `shades` or `modes`; `pointer_x`, `pointer_y`), which its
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

**The colours written out in the windows' files are the theme's**: 617 in 34 files, 256 different, 209 tokens now, each named by what it is for; the shaders' own colours given them by their
materials' `params`. Light and shadow are steps of one colour each (`gleam`, `night`), the accent's warmth steps of `warm`, so that a theme changes a family by one line. Twenty-nine colours went into one no
further off than three of 255, or five of its opacity. `UiCheck`'s *not themeable* finds no colour any more.

- **Measured** on an export, BlackICE, 1788 x 1076, milliseconds a frame, paused, median / worst: a plain question opened 2.3 / 16, a trade 1.9 / 26, again 1.8 / 26, its bar dragged 1.9 / 22, a licence 1.8 / 26, units
  lent 1.9 / 24, the kind of them changed 1.9 / 42 (a collection in it), a technology shared 1.9 / 15, a war 2.0 / 7; at rest the windows allocate nothing; the density switched over the war dialog in 37. With the clock at its top
  speed, where the hours themselves take most of the worst frames: the map modes' list 2.0 / 64, the console 2.2 / 27, the restructure window 2.4 / 46.
- **Tried in the game**: each dialog at both densities, a unit unfolded and ticked, a licence chosen and its runs set, a trade dragged, a war declared by a goal that asks for a region; a unit joined to another from
  deployment and a building chosen; the map modes' list and legend, the console, the chat hosting alone, a message kind's settings, the victory conditions met, units dealt into a template, the replay bar, its countries
  and its dragging; deployment, legend and console on a canvas of 1371 units. **Not tried**: the dialogs with their contents on so narrow a canvas; Accept on a trade, a licence, units lent or a technology; the restructure's order
  given; the notice as the game brings it up; the list of a playback's saves (the recording at hand had none); a second player in the chat; a goal that asks for a country (none of BlackICE's does).

## Found while making small windows work

A window of 1024 by 768 (the user's word that it has to work): `canvas`, a density's `parent` and `offered`, and BlackICE's density `small` (sections 6, 8.3 and 18). `least_scale` was tried at 0.7,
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

## Found while taking the user's review to every screen

The rules the user's review of the pictures gave for every screen, put into BlackICE's shared styles and proved on Diplomacy. What the language had not, and now has:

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
  Measured on an export, BlackICE, a window of 2556 by 1056, milliseconds a frame, median / worst: the main menu at rest 3.2 / 4, nothing allocated; the multiplayer menu opened over it 3.3 / 34, a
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
  events there - and a message's popup the same, by the options' *Message popups*; **a yes-or-no dialog's `asks`** - `DISBAND`, `DISBAND_ALL`, `CONSTRUCTION`, `CONSTRUCTIONS`, `TRADE`, `LEND_LEASE`, `DELETE_PLAN`, `OVERWRITE`, `NOT_SAVED`, `LEADERS`, `PRIDE`, `LAW`,
  `RESIGN`, `QUIT`, `PUPPET`, `LIBERATE`, `CLOSE_EVENTS`, `CLOSE_MESSAGES`; an offer's none - **and what it is asked of**, `subject`, `subject_about`, `subject_sign` (a sprite) and `subject_size` (a frame of `GFX_counter_size`), each `none`
  where there is nothing to tell (`CDialogSubject`), so that a mod's keys say what they do; the plans' `plans`, `naming` and `tool`, a plan's `file`; the go-to box's `found`
  and `more`, a province's `province`, `region`, `country` and `owner`; the replay lists' rows (`docs/replay.md`). A plan's colours are pictures of their own (`CGuiButton.Swatch`), its sprite having four frames.
  Measured on an export, Italy, 1936, paused, milliseconds a frame, median / 99th hundredth / worst, the worst of nearly each a collection: an event 1.9 / 3.6 / 21, two more on it 1.6 / 2.8 / 27, at rest
  1.1 / 1.3 / 3 and 8 KB; a plan's tools 2.0 / 2.7 / 7, the pen drawing 1.4 / 3.0 / 30, at rest 1.2 / 1.4 / 2; the effects opened 1.8 / 2.8 / 48, scrolled 1.5 / 4.0 / 28; the finder typed into 1.4 / 2.2 / 29. With
  the clock at its top speed the events' frames were no longer than those without one, 40 to 70 at the worst against 90.

# Repository layout

Every folder and what it is for. A folder is a namespace, and a new type goes in the folder of its subject.

```
scenes/Main.tscn        the program's one scene (run/main_scene)
fonts/                  the open typefaces all text is drawn in, with their licences
ui/shaders/             ours: the engine's own materials, written in the interface's shading language (.shade;
                        docs/mechanics/uilanguage.md, sections 15.2 and 15.4)
src/                    the Godot client
src/Map/                the map view, and the unit counters on it
src/Gfx/                decoding the original's textures and fonts
src/Debug/              ours: the debug menu of developer switches, on Shift and 4, and --click's player
    AiDebug/            the AI debugger's window and its writing on the map (docs/aidebug.md)
src/Multiplayer/        this machine's part in a game between machines: a host's or a client's connections,
                        kept across the sessions of it
src/Loading/            the loading screen, and the steps of the front end's and a game's making it runs
src/Memory/             ours: the collector's spare room given back while nobody plays (docs/performance.md, section 61)
src/MapInspector/       ours: the map inspector, a mod's map looked at and edited without a game (docs/mapinspector.md,
                        docs/mapeditor.md)
src/Screenshots/        F11 and F12, the screen's picture and the whole map's
src/Audio/              the music and the sound effects, one player of each for the whole run
src/FrontEnd/           the main menu and the lobby, with the world they offer, and the game Play
                        hands to a session
src/Gui/                the interface runtime: windows from the original's .gui files
src/Ui/                 ours: the interface language on Godot (docs/mechanics/uilanguage.md, section 5) - a declared
                        window's elements built from their .gui declarations, its surface drawing the display list
                        with canvas items and taking the pointer, the one animator, the typefaces, the measure of
                        words and the pictures answered from Godot, the engine's shadow and mask, --uicheck,
                        --uiwatch and the inspector
    Materials/          a .shade file compiled for Godot: the refusal noticed by the sentinel and worded by a
                        logger, one material a picture, a node's own values packed into per-instance uniforms
src/Screens/            one class for each screen: the top bar, production, technology,
                        the builder windows, the deploy menu, the alerts
lib/OpenHOI3.Sim/       our own data model and the simulation: the game state, the tick,
                        the clock, the two kinds of number, the generator of chance and
                        the original runtime's sort are at its root
    Commands/           every change to the game state
    Provinces/          a province, its terrain, a building, and the day's repair of what
                        was bombed
    Countries/          a country, its tag, its laws, its ministers, its alliances and
                        guarantees
    Wars/               a war and its sides, casus belli types and those held, war goals,
                        a declaration and who joins it, the call to arms, the truce,
                        peace, the surrender and the capitulation, annexation, puppets
                        and the government in exile, factions - joining, inviting, leaving,
                        their rules - their progress and the victory conditions
    Diplomacy/          what two countries hold of each other: relation, threat and
                        neutrality, a new game's, the month's drift and each change
    Agreements/         an offer and the AI's answer to it, the pacts - NAP, embargo,
                        influence, alignment - what each does and how each ends
    Plans/              a battle plan as data, which nothing simulated reads
    StrategicWarfare/   the played country's records of each war, their rings and what writes them
    Statistics/         ours: an enhanced game's record of every country's figures a day, its series and a
                        year packed (docs/mechanics/statisticsrecord.md)
    Playthrough/        ours: an enhanced game's record of what happened in it - units, battles, leaders,
                        wars, countries - as tables with indexes, for a mod's pages (docs/mechanics/playthrough.md)
    Notes/              ours: the player's own notes on the Wiki's pages and articles, kept in the save but no
                        part of the game (docs/mechanics/wiki.md, section 8)
    Politics/           the parties and their drift, the cabinet, elections, national unity
                        and strategic warfare, the pool of ministers and the filling of
                        posts, a law changed, and the AI's politics
    Espionage/          a country's spies in each country, their placing by priority, the
                        nine missions, catching spies, the coup and covert operations
    Occupation/         the occupation policies, the one each country holds towards each,
                        and what sets it
    Revolts/            suppression, revolt risk, the rebels and the undergrounds
    Intelligence/       what a country knows: of another country, by its spies; of every
                        province, made again daily, raised hourly, and what radar sees
    Aid/                debt and its repayment, shared technology, lend-lease - who may, its
                        convoys, its IC given and received - and a licence's terms
    Trade/              a trade route, its terms and price, its convoy, its day's exchange
                        and how it ends, the AI's trading each hour, and the player's
                        automated trades
    Ai/                 what the simulation asks of the install's Lua, allied objectives,
                        the foreign minister's decisions and prepared wars, and the AI's
                        strategy - its personality and weighted lists, and readiness for war
    Theatres/           the AI's fronts and theatres - an area's fronts and a country's, the
                        front-worthy enemies, making, merging, refreshing and looking after
                        theatres, and their headquarters
    Agents/             the AI's unit agents - the sort into theatres, the ladder of commands,
                        fleets and air groups regrouped, headquarters placed, a theatre's
                        plan, the movers between theatres - and moving and attacking: the
                        garrisons, the line and the reserve, the attack and its odds, the
                        sea targets and the fleets' hour, the sealift and invasions, and the
                        air - air bases chosen and missions given
        Journal/        the AI debugger's decision journal: what one country's land AI decided and why,
                        written while the debugger asks for it (docs/aidebug.md, section 5)
    Rules/              ours: the rules a game carries beyond the original's - whether it is an
                        enhanced game and which fixes it goes without (docs/enhanced.md)
    Observer/           ours: a game nobody plays and somebody watches (docs/mechanics/observer.md)
    Replay/             ours: the AI's steps recorded and played back in their place, the
                        commands' written form and the state's hash (docs/replay.md)
    Multiplayer/        ours: a host's and a client's side of a game between several machines,
                        and the lines of text they send each other (docs/multiplayer.md)
    Modifiers/          what a modifier is, and the rebuilding of a province's and a country's
    Economy/            goods, resources, IC, the stockpile, the six shares, manpower, leadership
    Research/           technologies, their categories, the queue and the decay
    Units/              units and brigades, their types, what a day does to one, and its
                        organisation hour by hour
    Leaders/            leaders and their traits, who is in service, which unit each
                        may command, and the choice of one for a unit
    Movement/           where a unit may go, the way there, its speed and its hourly march
    Combat/             a battle and its two sides, the front, the round, the damage,
                        falling back, the attack delay, and a province changing hands;
                        and the battle at sea, in the classes named CNaval - the
                        sighting, each ship's distance and target, its shots, sinking,
                        breaking away and falling back - with the raid on a convoy;
                        the battle in the air, in the classes named CAir; what a
                        country knows of a province; and the bombing - who is in one,
                        the bombers' fire, what the bombs do to the province, the fire
                        that comes back, and what radar gives a side
    Missions/           a fleet's missions: reserve, patrol, intercept, sortie, the raid
                        on convoys and their escort, the frame they share, the look for
                        an enemy fleet, and how good a country is at each; and an air
                        unit's, in the classes named CAir: air superiority, the
                        intercept, their frame, their targets and a mission's area;
                        and the eight bombing missions, in the classes named CBombing:
                        what tells them apart, their hour, and which province they fly at;
                        and the transport and the invasion
    Transport/          land units carried by a fleet - its room, boarding, getting off,
                        too much aboard and a transport's damage - the landing from the
                        sea with its two scales, and the warning a landing raises
    Weather/            the weather over a province, what it does to a march and to a
                        battle, and whether it is night there
    Supply/             the supply network - areas, groups, depots and distances, and what
                        a province passes and takes - the day's pass along it, what a unit
                        draws and brings, where supplies are made, and a new game's filling
    Convoys/            a convoy, the way it sails and the heap that is found with, what it
                        wants and lands, the making of supply and resource convoys, and
                        the sharing out of transports and escorts
    Construction/       the build queue: a line, its brigades, the rules, and placing what
                        comes out
    Script/             events and decisions as read: an event, an option, a decision, a
                        mean time to happen, a trigger and an effect, and a value; and
                        what a condition answers - the scope, its forms, the sets, the
                        leaves, and what is reported unbuilt; and what an effect does -
                        the blocks, the draws, flags, variables, the modifiers an event
                        gives, and the effects on countries and provinces
    Events/             when events are asked and fire: each country's candidates, the
                        day's roll, the chance of a day, a firing, the AI's option, an open
                        event; and which decisions are offered
    Settings/           the game's difficulty and mode and what it does, and what the player
                        hands to the AI - the record, who does a country's work, its ministers
lib/OpenHOI3.Content/   reading an install: finding and layering it, localisation, the loader
    BattlePlans/        a battle plan's file both ways, bp_settings.txt and the arrow and icon types
    Charsets/           ours: the character set a mod's interface files declare, and how a Chinese game's text,
                        held as bytes, is read to be drawn (docs/mechanics/interface.md, section 6)
    Checksum/           the original's file checksum over the install, which the version label's letters come from
    Clausewitz/         the script format
    Map/                the province bitmap, shapes, the edges between provinces with their
                        kinds and distances, terrain, a province's points, and the
                        declarations of the unit counters, their pointer and the arrows
      Cache/            the map cache made from the map files, in the original's formats
    MapCheck/           ours: what a mod's map files say of each province and where, and what looks wrong in them
                        (docs/mapinspector.md)
    MapEdit/            ours: a mod's map changed and saved - the brush, the points, what a colour stands for, Mend,
                        the provinces' shapes (docs/mapeditor.md, docs/mapshapes.md), its rivers (docs/maprivers.md)
    Definitions/        what common/, technologies/ and units/ declare
    History/            what history/ gives on the start date, orders of battle among it
    Gui/                the interface files' declarations, font descriptors, and a typeface file's metrics read with
                        no engine (COpenTypeReader, for the interface language's check)
    Ui/                 ours: the interface language's files, interface/openhoi/ui/**/*.ui - read over every
                        layer, merged by name, checked (docs/mechanics/uilanguage.md, sections 5, 6 and 20.1)
      Schema/           a key, a schema, a value type and a version: what every block is validated by
      Registry/         the registry's tables: value types, token groups, layer kinds, states, conditions,
                        sources, formats, actions, animations, eases, changes, materials, markers, axes
      Kinds/            the kinds of node, one class each, and the keys they share
      Effects/          the engine's effects of the atmosphere and of a group, one class each
      Values/           a value as read: colours, tokens, expressions' trees, bindings
    Headless/           ours: common/openhoi_headless.txt, how a mod's game nobody plays is set up: the country
                        played as, its decisions at the start, its answers; and an observer game started from it
    Script/             events and decisions: their words, the keyword tables, the names
                        a key may be, the readers of triggers, effects, events and
                        decisions and the on_actions, ours of the quiet and the
                        prepared fronts, of released countries' armies and of our
                        own on_actions (common/openhoi_quiet_fronts.txt,
                        openhoi_prepared_fronts.txt, openhoi_released_armies.txt
                        and openhoi_on_actions.txt), and the problems found
    Launch/             the launcher's side of an install: its mods listed and ticked, the engine a choice is
                        played on, engine.txt, the command line to an engine, where an install is looked for
                        and what the launcher remembers (docs/launcher.md)
    Rules/              ours: common/openhoi_enhanced.txt, by which a mod turns the enhanced mode on
    Logs/               where the game's own log goes, in the player's folder's logs, and the runs kept
    Memory/             ours: what a load used and let go of given back to the system, after a load and on the
                        way back to the menu, and when it may be in play (docs/performance.md, sections 12 and 61)
    Messages/           the message types of interface/messagetypes.txt
    Mods/               a .mod file, the mods a command line selects and their order, the layering's rules
    Replays/            the recordings kept beside a game's saves: their folder, a new game's start and the chain that leads to a save
    Saves/              the original's .hoi3 saves: the loader, a save's values, its ids, units, orders, leaders and lines, wars, pacts and convoys, battles, what a load left unread, the writer and its layout
    Settings/           the player's settings.txt, from the original's folder under Documents, and an
                        enhanced game's own openhoi_settings.txt beside it
    Statistics/         ours: the statistics record written out as files
    Windows/            ours: the windows a mod defines, as a screen asks for them - a page, who answers for
                        the pages, and the widgets a page draws with (docs/mechanics/modwindows.md); the mod's
                        Lua answers, in OpenHOI3.Lua, and Dear ImGui draws, in the client and addons/imgui-godot
    Frontend/           the bookmarks of common/bookmarks.txt, the lobby's Historical Start; ours: a mod's
                        interface/openhoi/frontend.txt, the front end's look (docs/mechanics/frontendlook.md)
    Music/              the songs of music/*.txt
    Sound/              the sound effects of interface/sound.sfx
    Cursors/            the original's thirteen mouse cursors by number, and the .cur and .ani files read
    Shaders/            the original's effect files: the preprocessor, the parser, the syntax tree and the writer
                        that translates each pass of a technique into a Godot shader
    Ui/                 ours: the interface language's files (docs/mechanics/uilanguage.md)
      Shading/          the interface's shading language, .shade files: the lexer, the parser and its tree, the
                        checker with its built-ins and their capabilities, the packing of a node's own values, and
                        the writer of a Godot canvas shader with its line map (uilanguage.md, section 15.4)
    Textures/           a picture's file told by its content; DDS and TGA headers, and the decoders for what
                        Godot's do not read - 8- and 16-bit and palette DDS, odd-sized DXT, colour-mapped TGA
lib/OpenHOI3.Interface/ what the screens show, with no engine: sliders and placement at its root
    BattlePlans/        the plans kept, the tools and the mouse, an arrow's mesh, what the window says
    Text/               colour escapes, number formats, templates, breaking and placing lines
    Input/              a button's shortcut: the key or the typed character an interface file's text names
    Screens/            the text of each screen's figures
    Alerts/             the sixteen alerts: which are up and what each says
    Chat/               the chat in play: its channels, lines, unread marks and what a typed line comes to
    Multiplayer/        when the line that says what a game between machines waits for is shown
    Ledger/             the Statistics screen's pages, tables and pies
    Wiki/               the Wiki: the encyclopedia of the playthrough, its pages, words and
                        addresses (docs/mechanics/wiki.md)
      Maps/             a map's scene: its view, moments and layers of plain data - fills,
                        borders, changes of land, paths, arrows, markers, labels - that a
                        renderer draws, and the scenes of the unit's, commander's, province's,
                        country's and war's pages (docs/mechanics/wiki.md, section 5a)
      Paper/            each country's weekly newspaper: its issues, the week's stories, what
                        its side prints and how each story is worded (wiki.md, 4.2)
      Charts/           a chart laid out as shapes for both renderers - lines, bars, calendars,
                        streams, roses, flows - and its SVG; sparklines (docs/mechanics/wiki.md,
                        section 5b)
      Stories/          the story sifter: patterns over the record, their stories, the
                        unusual battles and where they show (docs/mechanics/wiki.md, 4b)
      Video/            a video of the war, a frame a day: each day's holders, sides and
                        front, the armies' men interpolated, the captions from the record's
                        events, the views; the WebM it is written as (VP8 key frames in
                        Matroska), the formats and what writes each (docs/mechanics/video.md)
      Notes/            the player's pages: their markup read into a page, the templates and
                        figures they pull from the record, revisions, the editor's draft and
                        undo (docs/mechanics/wiki.md, section 8.1)
    Tooltips/           a tooltip, what the box shows of it, where it goes and when its
                        second half comes; the map's, the top bar's, the production and
                        technology screens', the sliders', the builder windows', the
                        unit panel's, a leader's, the deploy menu's, the orders
                        windows' and a battle's
      Tables/           an enhanced game's table in a tooltip: its rows, how it travels in
                        the tooltip's text and where its cells stand (builtin.md, section 8)
    Modifiers/          how each kind of modifier is written, and a modifier's sources
                        written out
    Map/                the unit counters: which units have one, how they stack, what one
                        says, where its parts go, the painting of one, and the shape of
                        the arrow along a selected unit's way
                        - and ours, the battles shown on the ground (docs/mechanics/mapbattles.md)
    MapInspect/         ours: the map inspector's views, their colours and legends (docs/mapinspector.md)
    Events/             an event's and a decision's text with its $VARIABLES$, and which
                        window an event is shown in and where its options stand
    Script/             what a block of conditions and a block of effects say of
                        themselves: each leaf's line, the blocks, the asterisks
    Messages/           a message, its words, and the log it is kept in
    Music/              which song plays next, and how loud, and a mod's title music in its parts
    Sound/              how loud a sound effect plays, and which a button, a unit and a battle play
    Loading/            the loading screen's pictures and where its parts stand, and a mod's slideshow by the clock
    Frontend/           ours: a mod's main menu - the lightning over its scene and its entrance (frontendlook.md)
    Screenshots/        the two pictures a game saves: the map's colours, the names, the frames between and the file
    AiDebug/            what the AI debugger copies out of an AI country's agents, and its words (docs/aidebug.md)
    Windows/            a window of the drawing library's by its title bar's buttons: as the player left it, its
                        bar alone or over the whole screen, and the place it goes back to
                        (docs/mechanics/modwindows.md, section 7)
    Ui/                 ours: the interface language turned into what is shown, with no engine - a rectangle and
                        an edge's sum at its root (docs/mechanics/uilanguage.md, section 5)
      Tokens/           the look: one context of each axis, tokens followed through themes and densities, colours
                        mixed premultiplied, expressions evaluated
      Conditions/       a when's conditions asked, and what answers them
      Bindings/         a text's bindings written out with their formats and ramps
      Tree/             a declared window's tree: templates instantiated, patches applied, the union of elements
      Styles/           a node's computed face: parents, a theme's own styles, states, whens, the node's keys
      Shapes/           a shape's outline, and what is asked of an outline
      Layout/           boxes, the measure and the pictures asked, the six passes, edges on pixels, a window's place
      Motion/           eases, transitions, animations and a value's change, as functions of the wall's clock
      Hits/             the hit table: the drawn shape, in the file's order
      Draw/             the display list's commands, the order drawn, and the painter that writes and patches them
      Check/            the check's rules, as functions of a window laid out (section 20.2)
lib/OpenHOI3.Lua/       the install's Lua, run on the simulation: the state the original
                        makes, its searcher and autoexec, and what the game asks it
    Native/             the interpreter's C API, the trampoline, a state, a call, a class
    Api/                the classes the original hands its scripts, on the simulation
    Global/             the global OpenHOI3, which the original has not: the class that makes it, and a
                        part for each group of what stands under it (docs/mechanics/mods.md, section 6)
native/build.sh         the build of the two interpreters off Windows, openhoi3_lua.so and openhoi3_lua514.so (docs/linux.md)
native/luajit/          LuaJIT's source, its licence and the build of openhoi3_lua.dll, the interpreter
                        the install's Lua runs on, which the Lua project runs
native/lua/             Lua 5.1.4's source, its licence, our trampoline and the build of
                        openhoi3_lua514.dll, the original's interpreter, behind a switch
tools/OpenHOI3.SaveCheck/   checks the libraries against a savegame the original wrote
tools/OpenHOI3.UiCheck/ ours: the interface language's check with no window - every declared window opened under every
                        theme, density, screen and language, laid out and checked; words measured from the typefaces'
                        own files and pictures from their headers (docs/uicheck.md)
tools/build_*.ps1       the builds: build_engine the standalone engine, build_launcher the launcher, build_both
                        the launcher with the engine in its engine folder (docs/launcher.md, section 7)
tools/build_*.sh        the same three for Linux (docs/linux.md, section 5)
launcher/OpenHOI3.Launcher/ the launcher, in Avalonia: the window that lists the mods and starts an engine
docs/mechanics/         one spec per system: what the original computes, and how sure that is
docs/compatibility.md   where a valid file of the original's is treated differently on purpose
docs/enhanced-features.md   everything an enhanced game has that is built, kept in step with the sources by a test
docs/mapinspector.md    the map inspector: a province's sheet, the views, the checks
docs/mapeditor.md       the map editor: painting, moving points, saving, the colours, Mend
docs/mapshapes.md       the map editor: borders, the coast, provinces split and merged
docs/maprivers.md       the map editor: rivers, river crossings, straits and canals
docs/launcher.md        the launcher: choosing the mods and the engine each one runs on
docs/uicheck.md         the interface language's check: its options, what it reads, measures and reports, and what it gave
tests/OpenHOI3.Tests/   Sim/, Content/, Interface/ and Lua/: the tests of each library; Docs/: a document set
                        beside the sources it describes (docs/enhanced-features.md); Tools/: the interface
                        language's check run over a fake mod the tests write (docs/uicheck.md)
```

Nothing under `lib/` references Godot, and `OpenHOI3.Sim` references nothing at all. The
tests run against those four as a plain .NET project, with no engine behind them - the Lua
project's native interpreter copied beside them.

A folder is a namespace: `lib/OpenHOI3.Sim/Units/CUnit.cs` is `OpenHOI3.Sim.Units.CUnit`.

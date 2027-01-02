# What is built, and how each piece was built and checked

Moved here from `CLAUDE.md`, word for word. Two parts: **the list** of what the engine holds, in
the order it was built, each item naming the spec that describes it; and **the diary**, written system by
system as each landed - what it was read from, how it was checked, whether it has been looked at in play.

**Read both as dated.** The diary says of several things that they are not built - no AI, no weather, no
intelligence, only land units fighting - which were built later and stand further down the list. What is true
of a system today is in its spec under `docs/mechanics/`; what is left to do is `docs/worklist.md`, *Next up*
and *Loose ends*. A line saying something of the original's "looks odd and is built so - do not tidy" is
the general rule of `CLAUDE.md` applied to that system; the spec named beside it has the list.

The instructions file as it stood before, whole - these two parts, the catalogue that is now
`docs/savecheck.md`, and a list of everything the tests cover, which was dropped - is in the repository's
history: `git show 257ed568:CLAUDE.md`.

## The list

- a Clausewitz reader, an install layerer, texture decoding, the map with the start-date ownership and terrain of its provinces, a map view, fixed-point numbers, the command queue, an hourly tick whose daily pass works out who has which strategic resource, rebuilds each province's and each country's modifier, adds to its manpower, works out its leadership, its IC and its home production, adds that to its stockpile and runs its six shares of IC and its four of leadership, research among them, the unit types and every country's order of battle with what each brigade holds on the first hour, what a unit draws each day - supplies and fuel, troop rotation, reinforcement and upgrades - the officer ratio and the hourly return of a brigade's organisation under it, the build queue from an order to a unit waiting to be placed, which unit types a country may build and what a new unit is called, a tool that checks all of it against savegames, an interface runtime that builds windows from the original's `.gui` files and draws their text in outline fonts, three screens on it - the top bar, production and technology - the four windows the production screen orders a unit from, the units on the map as counters with the alert and the menu a finished one is placed from, the ways between provinces as the original measures them and the order, the route and the hourly march of a land unit, the panel of a selected unit and the lines of its hierarchy on the map, the orders that send a fleet or an air unit with the window they are given from, the distances by sea, the buildings on the map with the port and the airfield, and a land battle from the unit that starts it to the province that changes hands with what the ground, the night and the rest make of each unit in it, the tactic each side picks, and its marker and its window, and supply - which depot every province draws on and how far from it, the day's carrying of supplies and fuel out to the provinces, a unit drawing on the province it stands in, the convoys that carry it across the sea and bring cut-off land's resources home, and a map mode that shows it, and a battle between fleets at sea with its window, and a fleet's missions with the raid on convoys, and the two days a new game runs before its first hour, and an air unit's two fighting missions with the battle in the air, and its eight bombing missions with the bombing and the day's repair of what was bombed, and the window of an air battle and of a bombing, and the whole of the air orders window with a mission's area, and the air map mode with a list of finished battles, and leaders - who is in service, who commands which unit, how far a command reaches, what a leader does in a battle, what a battle gives him and the window he is chosen in
- how a tooltip is shown, with a province's, the top bar's, the production and technology screens', the builder windows', the unit panel's, the deploy menu's, the orders windows', a battle's and the leader window's, and a technology's requirements and effects, and the reading of every event and decision with their triggers and effects by the original's grammar, what their conditions answer and what their effects do, and their firing and taking with the event window and the decision list, and what each condition and effect says of itself, and the on_actions of a battle and of a pride sunk, and the messages an answered event and a taken decision raise, popped up and logged, and what two countries hold of each other - relation, threat and neutrality, and the alignment triangle threat is weighed on, a new game's relations given by the install's own Lua on the original's interpreter built from its source, and the diplomacy screen with its lists, the triangle's markers, the faction boxes, the chosen country's panel and every tooltip on them, and the AI's answer to an offer in the install's Lua, its whole `autoexec.lua` loaded and the classes the answers reach handed over as the original hands them, and the agreements' first half - an offer and its answer, alliance, NAP, guarantee, transit rights, embargo, influence and alignment with how each ends, the screen's actions and the request dialog, and their messages, and the six effects and three conditions on pacts, and trade - a route, its price, its convoy and its day, the AI's trading in the install's Lua, the trade window, the list of trades with its cancel, Automate Trade, and the bar of offers made to the player with the dialog an offer opens, and aid - debt, shared technology, lend-lease and licences, with their dialogs and the lend-lease window
- war's first piece: casus belli types and war goals, a declaration and who joins it, limited war, the call to arms and its dialog, the truce and mobilisation, the war effects and conditions, the war rows and the declare-war dialog
- its second piece's first half: peace with its row and dialog, leaving a war, the day's return of occupied land, a change of hands with consequences, the surrender progress and `CAIIntel`, the acting capital with every capital read set to the original's, annexation, the puppet, the government in exile and the capitulation, and a battle's capture changing hands with consequences, and factions - joining and inviting, leaving by script, their rules, a faction's modifier, its progress and the victory conditions
- politics: the parties and their monthly drift, the cabinet, elections, the pool of ministers and the filling of posts, national unity's day and strategic warfare, a law or a minister changed, the politics screen with its pie, its cabinet and its laws and every tooltip on them, and the AI's politics in the install's Lua for the countries nobody plays, and espionage's first piece - every country's spies in every other, placed each day by priority, their nine missions, catching them, the coup and covert operations
- what a country knows, of another by its spies and of every province, made again daily and raised hourly
- the intelligence screen with its lists, its estimates, its research, production and cabinet, and every tooltip on it, and the AI's spying in the install's Lua for the countries nobody plays
- triggered modifiers, tested each day for every country and told to the player, with the Strategic Effects window that lists them
- occupation's first piece: the policies, the one each country holds towards each with what sets it, a province's whole modifier, nationalism, and the politics screen's occupied countries with the choice of a policy, and a province's modifier made again on the original's schedule
- revolt risk: suppression, the day's step, the figure read, its four conditions and effect, and its map mode
- the rebels: the roll, a rising and its army, who a rebel army takes land for, a faction's day and month and independence with the release
- the undergrounds: what a finished one starts at, its day, partisans, the spread and Organized Revolt
- buildings in the build queue: the confirm-build dialog, the price, a finished level the repair fills and a building placed from the deploy menu
- the province view, which follows the selection, with its figures, its weather strip, its building rows, its underground, its covert operations and the allied objectives
- convoys in the build queue: transports and escorts ordered from the confirm-build dialog, priced once and never again, ten ships an item to the free pool
- weather: fronts from the low pressure zones, high pressure, every province's hour, the seasons and a new game's 96 hours, with the weather map mode, its pictures and its tooltip, and the player's settings read from the original's settings.txt
- transport by sea: a land unit put aboard a fleet by the panel's load button or by marching into its sea, a fleet's room by its ships' transport_capability, passengers sailing with it, sharing its transports' damage and lost a brigade at a time when it can no longer carry them, getting off in port, and the landing - 24 at the landing's speed, aboard all the while, with an attack and a defence scale by its progress set beside screenshots of the original figure for figure - with the transport and invasion missions, the INVADEDUS warning, a fleet's list of what it carries and a landing unit's battle tooltip
- the carrier and carrying by air: a carrier as an air group's base with the rebase to carrier and carrier protection, which a fleet in a battle sends in, a land unit aboard aeroplanes by the panel's plane button, the paradrop with what a dropped unit fights at, and the air supply, each tried with `OpenHOI3.SaveCheck airborne`
- selection: a drag box that takes the player's land units, else its fleets, else its air units, Shift that adds a unit or takes it out, Ctrl and the single panel's ribbon that bring a command, a right click for every selected unit, the multi-unit panel with a row for each, and the digits' selection groups (`docs/mechanics/selection.md`)
- stage 2's headless run, 1936 to 1948 with nobody playing (`docs/mechanics/headless.md`), with the four things it found built
- stage 5's first piece, the tech and production ministers: the install's Lua researching, setting the sliders, ordering units, buildings and convoys for every country nobody plays, and the engine placing their finished units (`docs/mechanics/ministers.md`)
- its second and third, decisions and the whole foreign minister: the install's `ForeignMinister_Tick` for every country nobody plays - its decisions, calls to arms, transit rights, wars proposed, pacts, influence and alignment, through the thirteen diplomatic action classes the scripts make - the day's best proposal, and the wars a script prepares, declared or their decision taken when ready as far as readiness is built (`docs/mechanics/foreignminister.md`)
- its fourth, the AI's strategy: each country's personality and what it makes of every other - threats, antagonism, rivals, friends, puppets wanted, countries protected, provinces to take and hold - by the engine's terms and a walk of its faction's victory conditions, made as a game is entered, every ten days and at a change of war, every list the start save's for all 78 countries (`docs/mechanics/aistrategy.md`)
- the military AI's first piece, fronts and theatres: every area's fronts and a country's by the enemy faced, its theatres made, merged, kept by overlap and looked after each hour, and each one's headquarters adopted or made, all 108 the start save's, with readiness for a prepared war answered over the fronts (`docs/mechanics/theatres.md`)
- its second, the unit agents: each country's order of battle sorted into its theatres at its first pass, an agent bound to each theatre's headquarters building the ladder of commands under it a level a day, fleets and air groups split and merged, headquarters walked to their places, divisions balanced between theatres, and each theatre's plan - stances, powers, objectives, area of operations, aircraft - every plan's stances, area and objectives the 4 January save's for all 106 theatres (`docs/mechanics/agents.md`)
- its third, moving and attacking: each agent's divisions committed or held back, garrisons, a line of at most five a position and a reserve, the attack by the AI's own odds with the support attack and the strategic redeployment as orders, the axis, the sea targets, the fleets' hour, the sealift's embark and debark, invasions, the movers of fleets and transports, the AI's leaders and its stranded units, and the air - its groups rested, rebased and sent on close support, intercepts and strikes, the save's three AI air orders made again at their stance and province, an hour early - 774 of 908 divisions moving or staying as the 4 January save's and its fleets 221 to 222 (`docs/mechanics/moving.md`)
- a replay, the AI's commands recorded and played back in its place with the state hashed day by day (`docs/replay.md`)
- the outliner down the right of the screen, its nine sections and their switches, the tree of units and the battles beside them (`docs/mechanics/outliner.md`)
- the land unit's orders window on Ctrl and a right click, with the support attack and the strategic redeployment as the original's and a unit's two order hours (`docs/mechanics/landorders.md`)
- the reorganise window, two units handing brigades between them by the original's tests of what may move (`docs/mechanics/reorganise.md`)
- the merge button, units made one into the one its score picks, the more skilled leader kept, the AI's join orders merging the same way (`docs/mechanics/selection.md`, section 5.4)
- the single panel's new-unit button, an empty unit beside the selected one with the reorganise window between them, or with Ctrl a unit for every brigade but one (`docs/mechanics/unitpanel.md`, section 7.1)
- the in-game menu on Escape and the top bar's button, its pause, Quit, and the message settings with the player's `messagetypes_custom.txt` read and written as the original's, Resign greyed (`docs/mechanics/ingamemenu.md`)
- the game options window, its four tabs, Apply writing the player's `settings.txt` in the original's 21 keys and format and Back, the gamma live as a brightness layer, and the window's mode - full screen, windowed, borderless - on the row that was the original's multisampling, kept in `openhoi_settings.txt` (`docs/mechanics/gameoptions.md`, `settings.md`; `docs/compatibility.md`, entry 33)
- the loader of the original's `.hoi3` saves, its first increment: `--load=`, the clock, the generator restored, the played country, every province's and country's figures and the factions, what is not loaded yet cleared and reported (`docs/mechanics/savegame.md`)
- its second, the units: every tree with its brigades, orders, plans, carriers' air groups and passengers, the leaders in service, the queue's lines, what waits to be placed and the templates (`savegame.md`, section 5)
- its third, the wars, the pacts, the trade routes, the convoys and mobilisation (section 6), and the battles and bombings being fought, the finished battles and the sunk ships (section 7)
- the writer's first increment, the original's layout with the top level's head, every province, each country's figures and the factions (section 8)
- its second, each country's military part with every number given back as the save's pair (section 9)
- its third, the pacts in the order they were made, the wars, the convoys, the battles, the finished battles and the sunk ships (section 10)
- saving in play, the menu's save dialog and the autosave at the settings' frequency (section 11) - with typing into the save dialog's edit box as the original's takes it (`interface.md`, section 8)
- the fourth increment's first piece, each country's politics and research queue both ways (section 12), and its second, each country's spies (section 13), and its third, the top level's counters, flags, victory conditions, fired events, fronts and faction progress (section 14), and its fourth, exile, the goods pools, battles fought, strategic warfare, alignment and lend-lease (section 15), and its fifth, the AI's strategy and theatres, kept on a load as the original keeps them (section 16)
- the front end, the original's main menu and its lobby pared down to the one start: the country chosen on the map, a save loaded the moment its row is chosen, Play and Back, and Resign back to the main menu (`docs/mechanics/frontend.md`)
- the lobby's options: the difficulty with its static and combat modifiers, the game mode greyed, and the areas a player hands to the AI, each giving his country that minister, saved and loaded (`frontend.md`, section 4; `savegame.md`, section 17)
- in play, the country screens' automation arrows with what each screen takes from the player as the original's and greyed where the original's only stops the mouse (`docs/compatibility.md`, entry 19), the slider automation setting the player's sliders each day and the automatic-deployment box (`frontend.md`, section 4.4)
- the original's effect files translated to Godot shaders, every pass of the install's and BlackICE's compiling, for the 3D renderer and the 2D canvas, the buttons, icons and scrollbars drawn through `buttonstate.fx` (`docs/mechanics/shaders.md`)
- the map's land, beaches and sea drawn as the original draws them, from the install's quad cache through its `terrain_2_0.fx` and `water.fx` as translated, under the original's camera made to agree with the 2D view (`docs/mechanics/mapdraw.md`), the land borders through the cache's border meshes, and the far view's country names laid out and bent along each country's land as the original lays them (`docs/mechanics/mapnames.md`), the sea zones' borders and the selected province's highlight, the original's map cache found where it finds it and refused when its stamp is not the map files', and the rivers and the surf as the original makes them, an edited river bitmap traced from its own sources, the trees as the original plants them and the province names as it writes them, the game's generator seeded as the original's, and the minimap with its sixteen buttons and every map mode the original has, each with its part of the province's tooltip (`docs/mechanics/minimap.md`, `mapmodes.md`), and war exhaustion - a new game's by the calendar months, the month's banking and its payback to neutrality at peace (`docs/mechanics/warexhaustion.md`) , and the fog of war on the map - a stack, a counter and a building by what the player knows (`docs/mechanics/mapunits.md`, sections 3 and 9), the zoom buttons by the minimap, and the editor's continent painting on a debug switch, and the tooltip over a counter, every unit at its place by type with strength bars (`tooltips.md`, section 7.1), and the fog of war's switch on the debug menu, and the map cache read from the player's Documents folder alone and built there from the map files where it is not the map's, every file the original's byte for byte (`docs/mechanics/mapcache.md`; `docs/compatibility.md`, entry 22), and the end of a game: the dialog, the end date and a player left with no land, the end-of-game screen, the victory conditions' window and alert and the lobby's choice of them (`docs/mechanics/endgame.md`), and the theatres screen with what a plan is short of and its Build (`docs/mechanics/theatresscreen.md`), and the Statistics screen's 26 pages of tables and pies (`docs/mechanics/statistics.md`), and the Strategic Warfare Manager with the records of each war, their tallies, the window and its charts through the install's `linechart.fx` (`docs/mechanics/strategicwarfare.md`), and the convoy windows - the production list, a convoy made from two lists of ports, its ships and goods and the three automatic flags
- the go-to box (`docs/mechanics/convoywindows.md`), and the order of battle browser with its dragging (`docs/mechanics/oobbrowser.md`), and a brigade's card, a ship's sunk list and the pride of the fleet (`docs/mechanics/brigadecard.md`), and attaching, detaching and making a headquarters from the unit panels (`docs/mechanics/attaching.md`), and battle plans - the window, the historical and saved files, the saved game's and the tools that draw them through the install's effect files (`docs/mechanics/battleplans.md`), and the diplomacy panel's war goals and influences, the battle-start and election popups, Disband, the production screen's theatre needs and the air builder's description, and what every message's Goto does (`docs/mechanics/messages.md`, section 4.1), and the picture, label and description of what a builder window has picked, and changing a brigade's type - the order that disposes of it, its line, the panels' lists and the row of one under way (`docs/mechanics/upgrades.md`), and the tooltip over a port and an airfield (`docs/mechanics/tooltips.md`, section 7.2), and the console with the commands its table rates easy and medium, each a replayable command, `tag` making every screen again around the same game (`docs/mechanics/console.md`), and a headquarters handed to the AI with its stances, powers and needs on the panel (`unitpanel.md`, section 9) and its dashed front line, objectives and arrows on the map, a right click setting them (`mapunits.md`, sections 11 and 12), and making a puppet and liberating a country (`politics.md`, section 11.1), and an expeditionary force lent and taken back (`docs/mechanics/expeditions.md`), and the sixteen alerts (`docs/mechanics/alerts.md`), a message type's settings on a right click (`messages.md`, section 4.2) and a ship technology's levels by name, and a NAP's balance of brigades along the border (`docs/mechanics/agreements.md`, section 6), and the picture behind the main windows (`countryviews.md`, section 6), and the nuclear bomb with `province_event` (`docs/mechanics/nukes.md`), and the base game's remaining script - `load_oob`, `release_vassal`, `create_alliance`, `surrender_inherit`, the port conditions and the undeclared war - with tribute and the AI's Lua on declaring war, puppets and liberation
- the music, the loading screen with the map modes prepared under it, and the standalone export that plays the install it is placed in (`docs/mechanics/music.md`, `loadingscreen.md`; `tools/build_engine.ps1`), and a large font drawn from its own glyphs as distance fields (`interface.md`, section 6), and multiplayer - a host and its clients on this engine's own networking, the AI always the host's, the shared lobby, several players of one country and joining a game that runs (`docs/multiplayer.md`, sections 5 to 14; `OpenHOI3.SaveCheck twomachines` and `joinmachines` run two machines' games side by side)
- a unit where its country may no longer go, a trespasser (`war.md`, section 16), a shattered unit re-formed, a removed unit's officers and what it commanded (`units.md`, section 9), the air unit's reserve order (`fleetsandair.md`, section 5.1), a resilient rebel faction's weighing of the odds, a rebel unit worn to nothing, the licence dialog's list by the two countries' combat value of a type with its row's figures (`aid.md`, section 6), a new game's ministers drawn as a load's and the AI's one pass before the first hour (`ministers.md`, section 1), the green ring and the green name of a unit an AI commands (`mapunits.md`, section 8), every picture code gives an icon drawn through its picture sprite (`interface.md`, section 5), the front end's credits (`frontend.md`, section 10), a message written on the map (`messages.md`, section 6), and the unit AI's countries run side by side (`agents.md`, section 12)
- the enhanced mode's skeleton: `common/openhoi_enhanced.txt`, the rules a game carries in its hash, checksum and save, an enhanced save's folder, and one fix (`docs/enhanced.md`, *What is built*; `docs/blackice.md` the plan for BlackICE's release on it), and how many units a command holds (`attaching.md`, section 8), and six fixes and two defines after BiceLib's (`docs/enhanced.md`, *What is built*), and the display lines after BiceLib's in the mod's words, and the engine's own timing for a mod's page (`modwindows.md`, section 6.5), and a fix switched in a running enhanced game by the host's order, from a mod's page (section 6.6), and a province's buildings named in its resource and revolt risk tooltips, with the resource figure's total (`building_contributions`, `provinceview.md`, section 7), and an air reserve that moves its unit to another airfield halving its organisation on arrival as a change of base does (`air_reserve_rebase`, `fleetsandair.md`, section 5.1), and the program's log for a mod's page (section 6.7; `logs.md`, section 5), and six fixes of the AI's - a garrison's rating, the odds' defence product, the terrain figure's neighbour, the local sunset, a plane's passenger given a way and the alignment distance (`docs/enhanced.md`), and the interface on screen for a mod's page - what is under the mouse, and an element's font changed (section 6.9)
- the AI's invasion read again on the listing, its troops brought to a port they can reach, its fleet's orders and loading as the original's and its carrier aircraft sent over the beach (`moving.md`, section 16)
- an enhanced game's tick that takes a decision out of the "decisions available" alert (`events.md`, section 12)
- an enhanced game's decision list folded into groups, a contribution on the project's issue 13: a decision's `openhoi_category`, a header a mod declares over each group that folds it, counts it and ticks it in or out of the alert, and the mod's file that orders the groups (`events.md`, section 12)
- the interface's scale, a slider a mod declares for the game options' Video tab in place of the original's counters box, which is greyed with a tooltip otherwise, kept in `openhoi_settings.txt`, the map keeping its ground (`gameoptions.md`, section 3; `docs/compatibility.md`, entry 37; a scripted run takes none but `--uiscale=`'s), with the elements a mod lists under `openhoi_unscaled` keeping their size (`interface.md`, section 9)
- `$MONARCHTITLE$` in an event's text, its country's government's ruler's title as a message's (`events.md`, section 11)
- the outliner's star after a land unit with an aggression of its own (`outliner.md`, section 5)
- the outliner's green name for a land unit under an AI agent, the player's own headquarters handed to the AI too (`outliner.md`, section 5)
- the allied objectives on a province in its map tooltip, in every mode but the air and the naval (`tooltips.md`, section 7)
- a button's own tooltip box, the `textBoxType` its `tooltip` names, with `tooltipText` from half a second over it and `delayedTooltipText` from two, both texts passed down its `parent` chain (`tooltips.md`, section 9)
- the map scrolled by `scroll_speed`, as the original's camera scrolls: a step of the height and the frame, six of it for a held arrow on a frame a key went down and twelve for the pointer at an edge, eased to with the zoom (`map.md`, section 8)
- the top bar's IC tooltip's lend-lease lines, from the receiver's copy of its receipts as its day last made IC of them, held and saved (`topbar.md`, section 14; `aid.md`, section 3)
- national unity's three strategic-warfare impact lines in its tooltip, and the bar's colour taking the impacts in (`topbar.md`, sections 6 and 14)
- a button's shortcut read as the original reads it: a single character the typed one, its case counting - the province view's N and n two keys - and nineteen names matched with case (`interface.md`, section 7)
- the production screen's Theatre Forces, `theatres_assign_button`, the order of battle browser's command (`productionscreen.md`, section 5)
- a raided lend-lease convoy's row saying the days its own efficiency needs to come back, `LL_CONVOY_EFF_LOW_DESC` (`convoywindows.md`, section 2)
- a build queue line's cancel asking first, and with Ctrl taking every line of its kind with no more progress, asked once for two or more (`productionscreen.md`, section 6)
- the lend-lease slider's `limit` marker, shown at the most the country may give, placed as the original's (`sliders.md`, section 2)
- a change of the IC or the leadership followed as the original's open screen follows it - a locked slider keeping its amount, the free ones taking the difference in equal parts and the new shares sent - and, ours, with the screen closed too (`sliders.md`, section 3; `docs/compatibility.md`, entry 57)
- a minister personality's decay written after its values, on the politics screen's rows and the intelligence screen's minister tooltip (`politics.md`, section 11)
- the game's own map modes - placing from the deploy menu, the air orders window, the theatre editor - entered by themselves and left for the mode they were entered in, a unit's places painted as a building's (`minimap.md`, section 4)
- a moving unit's pointer hidden on joining a battle and on arriving, and red for a support attack in a battle of the player's (`mapunits.md`, section 2)
- the naval and air modes' battle icons around the province's label point; the map's heights left out by decision (`mapmodes.md`, section 11; `airmap.md`, section 4; `docs/compatibility.md`, entry 38)
- a bombing's message's `DEFUNIT` with what the mission bombs after the defenders' summary (`messages.md`, section 9)
- a message's text on the map coloured by its escapes, and standing where it was put as it rises towards a straight-down camera (`messages.md`, section 6; `docs/compatibility.md`, entry 38)
- a colour's battle plan arrows drawn in the original's order within each pass, by their type's `start` (`battleplans.md`, section 11)
- the convoy arrows of the supply and naval modes: one along each of the player's convoys and each lend-lease convoy he gives, the unit arrows' pictures by kind, harbour to harbour with the first leg left undrawn, made again on the original's marks of a change; found missing in play and read that day (`convoyarrows.md`)
- a plan's arrow laid through its points as they are, the unit arrow's leads no longer added: the band from the path's second centre to its last, and none for a path of two provinces (`mapunits.md`, section 12)
- the allied objectives kept as the original's records, its slip in taking one back with them - mended in an enhanced game by the fix `allied_objective_withdraw` - their markers on the map through the install's `masked3dflag.fx`, and their key in the save (`provinceview.md`, section 6; `savegame.md`, section 25)
- the diplomacy screen's status lines of a truce, a debt allowed and lend-lease both ways (`diplomacyscreen.md`, *Ours*)
- the war ceiling tooltip's territorial claims line, by the ceiling's own test (`diplomacyscreen.md`, section 6.2)
- the Statistics screen's page 8 rows of tribute from puppets and to the overlord (`statistics.md`, section 2)
- the Statistics screen's pies as the original draws them, read where they had been guessed: each from the screen's middle less its offset, a hundred wedges from three o'clock against the clock, every slice a whole percent cut off, the legend's lines `name - figure word` beside blocks of colour, the sixteen colours by type, the air's and the navy's figures under each other's names as the original has them - and under their own with an enhanced game's fix `shown_figures`; Germany's first screen figure for figure the original's. And the map held still under the screen (`statistics.md`, sections 1 and 4)
- a Chinese translation drawn, on the project's issue 8 (`interface.md`, section 6, *Text of another character set*; `localisation.md`, section 4; `compatibility.md`, entry 47): a mod whose font entries say `charset = "GB2312"` has its text read as Chinese **where it is drawn and nowhere else** - a font reads the bytes it is handed as GBK's pairs, the game's single-byte colour escapes kept among them and a Western name left as it is, and whatever takes a text apart before a font has it reads it first - in Noto Sans SC behind every font, a Chinese font's descriptor sizing it by its characters' width and putting each character where the font does, lines broken between any two characters, names laid along the map. The game itself holds bytes as the original does: tables, names, saves, the Lua and the network are untouched, after two earlier ways that carried characters into them. Tried with a test mod and with a whole translation's 130 tables and nine fonts over BlackICE 12.0.3, the mod it translates - menu, lobby, a game, its screens, an event, a save loaded - 60,565 of its 61,032 translated texts standing, the rest by the first-row rule; its 71,153 texts each set beside a decode worked out apart, their control characters counted; 17 of 17 and 31 of 31 days the same across two loads. With it: the cabinet's Replace button worded from its key (`politics.md`, section 11), and the SaveCheck tool's `mod=A|B`. A review the same day put right six things: the map's bold Chinese made one font for the run and not one a letter at every redraw; the character set told from the interface files the fonts already parse, not a second parse of them all; a sign below the ideographs - `·`, a dash, a curly quote - found in a map name's font by the number the font gives it (`mapnames.md`, section 2); GBK's own section sign drawn as the sign and never taken for a colour escape; a tooltip's line of Chinese held to its room with the spare letter; and two private-use bounds and the wide ranges written as escapes. The map's names over the translation drawn the same as before, to six levels of a colour where two runs of the old build differ by 38
- typing into every edit box, as the original's, and its read-only mark on a row's unit name (`interface.md`, section 8)
- the chat's inbox button blinking for a whisper that came while the chat was closed, and a whisper in every channel (`chat.md`, section 2)
- the original's thirteen mouse cursors, read from its `.cur` and `.ani` files, busy while loading, normal in the front end and the map's choice each frame of a game, with `game_cursors` to turn them off (`cursors.md`)
- a sound's `pan`, DirectSound's gain on each side applied to its samples (`sound.md`, section 2)
- the enhanced fix `tags_spelled_like_words`: `PHI` and `PAN` as scopes in an enhanced game (`script.md`, section 7)
- a button's over, down and up sounds and a window's up and down sounds, as the original plays them (`sound.md`, section 5)
- battle plans' words in the ink of their font's glyph page, black as in the original, and the icon to be placed shown under the mouse (`battleplans.md`, sections 9 and 12). On an export at 1760 by 990, one run, the mouse sweeping: the plans' own work 0.03 ms a frame at the median with the preview and 0.02 without, the whole frame no slower
- a battle plan's text signs in the colour chosen, the choice `coloured_plan_texts`, kept in the plan's file, the save and what goes to other machines (`battleplans.md`, section 12)
- battle plans shared between machines: changed plans sent every two seconds, deletions sent, allies' shared plans shown (`battleplans.md`, section 14)
- the game options' multiplayer port on the Game tab and mouse cursors on the Video tab, declared by a mod's interface files and shown in any game (`gameoptions.md`, section 3)
- the game options' display row, the settings' `adapter`: the displays stepped round and the game moved to the one chosen at Apply (`gameoptions.md`, section 3)
- an enhanced game's message popups at the screen's left or in its middle, a fifth row on the Game tab that a mod may leave out, kept as `popup_window` (`gameoptions.md`, section 5; `messages.md`, section 4)
- Linux: the two interpreters built by `native/build.sh`, names found without case and '\' read as a separator as Windows reads them - the layers, the checksums and a mod's Lua - the install in Steam's library and the player's folder in its Proton prefix, a standalone build and the launcher by `tools/build_*.sh`, a launcher passing over an engine built for another system, and the pipeline's Linux job, which builds and tests on Linux and whose three archives are published in each release beside the Windows ones (`linux.md`)
- the AI's "may invade" whole, read again on the listing: Britain kept out of Oslo's area while Germany holds it, a braked area opened by the use of the assault ship, and the 50 IC asked only where the AI runs the country's units (`moving.md`, section 16)
- the original's thirty-three named unit types in one place: a type knows which of them it is and no rule spells a unit's key out, with nothing a game does changed (`units.md`, section 10)
- an enhanced game's unit files saying what a type is to the AI: what named type it counts as, its garrison and invasion ratings, which type stands for a named one, and which of a plan's wants it fills and how preferred (`units.md`, sections 10.1 and 10.2); and the scripts' `CAI:GetTheatreSubUnitNeedCounts()` (`ministers.md`, section 4)
- the AI debugger's first stage: a developer's window on `--aidebug`, Shift and 5 and the console's `debug ai`, showing what an AI country's agents keep - each theatre's figures and lists, each land unit's agent and role - and writing it on the map: positions, roles, objectives and axis, hold provinces, the command province, the area and front as marks near and colours far, the chosen unit's ring and lines; a game plays the same with it open (`aidebug.md`)
- the AI debugger's decision journal: while the window is open on a country, its land AI writes why - the commitment and the reserve, the split and each garrison, the line's decisions with their keys and the pulls of short positions, each attack target's weight by its parts, each unit beside it and the test that took or refused it, the decision against the bars, and every move with the part of the AI that asked; shown in the Theatre tab by the hour, in the Unit tab by the unit, and on the map as the attack's lines and odds; the hashes the same with it on and off (`aidebug.md`, section 5)
- the rest of the land block in the AI debugger's journal: the dispatcher, the garrisons filled with what each target lacked, the reserve placed or why not, the fallback - each losing battle and why it was held or left, with each defender's way - the march check's rulings and the paradrops' steps; in the Theatre and Unit tabs, and the fallback as orange lines on the map; the hashes the same with it on and off for Germany in 1939 and the Soviet Union in 1941 (`aidebug.md`, section 5)
- the sealift and the invasions in the AI debugger's journal: each sealift target and why, each area's need and want, each pick with every candidate's score, the embark and debark with the votes, the boarding, the transports sent and each sailing decision with its escorts; each invasion step that decided anything and why one ended, and the invasion planner's own lines; the country's shown with every agent's hours; the hashes the same with it on and off for Britain in 1939 and Japan in 1941 (`aidebug.md`, section 5)
- the enhanced fix `sealift_line_need`: the AI's line ships what it cannot walk - a division the line would send or pull to a short position in an area of the theatre cut off by land is given the area's sealift target, the one the sealift itself gives, and left to the sealift - and an area's sealift need is at least what its positions want; Germany's East Prussia filled by sea while the corridor stands; one way, out of the theatre's largest area, only to a position short of its want, only as many as an area cut off from its holder's capital can be fed by its harbours, and the sealift's release of surplus passing over the divisions the line counted on their way - all mended the same day on the user's Ireland saves, where the line's divisions had stood at Kiel beside the transports with a handful of targets the plan's one debark could not serve (`moving.md`, sections 7.3 and 15; `enhanced.md`)
- ships repaired in any port, not only at their base, as the original's land test reads: on the user's BlackICE save fleets lying in other ports - all 58 of Japan's short ships, Italy's, England's, the Netherlands' - had never been repaired (`upkeep.md`, section 4)
- a headquarters handed to the AI fills its garrisons with its own units, as the original does: the player's divisions are counted where they stand and never sent - found on a friend's BlackICE save, a delegated headquarters round a revolt drawing in divisions of two theatres the player held; a day's enhanced fix, `delegated_own_units`, is withdrawn, the reading it rested on having been wrong, checked on the running original (`moving.md`, section 7.4; `enhanced.md`; `reversing/findings/FINDINGS-liveread.md`, section 156)
- a unit falling back with no way left stops falling back, every hour, as the original's hourly unit update does - found in an observer game of BlackICE, where units whose way a halt emptied the same drain a move marked them falling back stood for good, 31 Soviet ones deep in German-held land by January 1942 (`landcombat.md`, section 7; `reversing/findings/FINDINGS-liveread.md`, section 157)
- the buildings' small pictures and the capital markers off the map in the air and the naval map modes, as the original has them: BlackICE had shown every air base twice, its small picture round the mode's smaller large one; the naval mode's large port takes the click and the tooltip the small one took (`airmap.md`, section 5; `mapmodes.md`, section 11)
- a modifier's kind is its key, written down as a departure: the original files a modifier block's value by its kind's place and reads it by the kind's number, so there `local_unit_speed` in a static or an event modifier does nothing and `strategic_resource_efficiency` slows the march; here the province's `local_unit_speed` is in the march's term whatever gave it, as it had been, and the province's `strategic_resource_efficiency` is now added to its resource's efficiency, which had been left out as a value no key was known to set (`compatibility.md`, entry 39; `modifiers.md`, sections 2 and 6; `movement.md`, section 5)
- an invasion an event loads comes ashore: a land unit inside a fleet's block of a `load_oob` file is aboard that fleet, as a save's is, and its `path` and `movement_progress` are kept - so BlackICE's 25 invasion files, Weserübung's first, land their divisions at the first hour, and its 13 that write them in a sea aboard nothing, Seelöwe's among them, land as well. Before that the passengers were the fleet's children, never aboard, with no way: found on the user's observer game, where Weserübung's divisions stood on the sea between Norway and Denmark from April 1940 to the end, the fleets gone without them (`units.md`, "A file of units as a game runs"; `transport.md`, sections 5 and 14)
- a headquarters may go aboard a fleet, written down as a departure on the user's word: in the user's play the original never carries a corps or higher - sent into a sea it ends up standing in the sea province, not aboard - and which step leaves it so is not read; here one boards as a division does, as it already did (`compatibility.md`, entry 46)
- the enhanced fix `stranded_at_sea`: a land unit standing at sea aboard nothing, going nowhere and in no battle, is taken out of the game in the day's pass, where the original leaves it on the water for good - BlackICE's Dutch East Indies landing, firing on a war with Britain against a neutral Netherlands, leaves thirteen Japanese divisions so; the event is the mod's and left as it is (`transport.md`, section 5; `enhanced.md`)
- the enhanced fix `balance_any_distance`: a theatre short of divisions is given them from any distance - the distance to its fronts uncapped and the farthest candidate scoring a half - where the original gives only what stands within 1000; a division that cannot walk there only where the country's transports can lift it. Found on the user's Ireland game, where France's Indochina was never given anyone against a rising (`agents.md`, section 10.2; `enhanced.md`)
- the enhanced fix `rebels_answered_daily`: once a day every province a country the AI runs owns and the rebels hold is answered again as though just lost - an empty one wanting a brigade, a unit bound for enemy land left on its way - where the original answers a rising only at the moment it takes a province; on the user's Ireland game played back to 1 October 1936, France retakes Thai Binh and Xuan Loi within five weeks, which the rebels had held for thirteen months (`moving.md`, section 7.7; `enhanced.md`)
- the enhanced fix `sealift_liftable`: the AI's sealift ships a unit on land only where all the country's transports together can lift it, where the original lists BlackICE's unshippable garrison divisions for the sea for good and so keeps their theatre's transports from every other; on the user's Ireland game the Mediterranean's fleet then goes to Indochina and lands the 24ème Division d'Infanterie at Hanoi three weeks after it sails (`moving.md`, section 15; `enhanced.md`)
- the enhanced fix `no_rebel_independence`: a rebel faction's month never grants independence, where the original frees its country fifteen times in a hundred each month once the land has been held long enough and starts a revolutionary war - BlackICE's Indochina freed from France in July 1937 in the user's game; a mod's `release_vassal = REB` still frees one (`rebels.md`, section 12; `enhanced.md`)
- a loaded game has the last day the rebels took each province back, made again from the province's history in the save: before that a load left it unset, and after any load no rising won its country's independence until it took a province again - found while checking `no_rebel_independence` on a save of the user's game (`rebels.md`, *Ours*)
- the savegame tool's `replaysave` takes `until=` dates and `saveto=`: the player's game as played back written as a save at each date, to load with a trace (`savecheck.md`)
- the enhanced fix `sea_terrain_combat`: the sea of a battle counts for each ship - the terrain's own `attack` and the ship's for it on the ship's attack, their `defence` on its defence, whichever side it is on - where the original asks the terrain in a land battle alone and BlackICE's ship files' figures did nothing (`navalcombat.md`, section 3; `enhanced.md`)
- the enhanced fix `sea_defence_counts`: a ship meets as many of an hour's shots as its `sea_defence`, by what the hour makes of its defence, is whole, each avoided at `OPENHOI_SEA_CHANCE_TO_AVOID_HIT` - the land's better chance with none - where the original reads neither the figure nor the hour's defence; `CDefendedShots` is what it shares with `air_defence_counts` (`navalcombat.md`, section 5; `enhanced.md`)
- the savegame tool's `seabattle` takes `sea=`, `enhanced` and `without=` and says what the hour made of each ship, and `raid` takes the two rules switches (`savecheck.md`)
- a mod's choices, the user's word: a rule of the enhanced mode that is a mod's choice and a yes or no is a name under `with` in `common/openhoi_enhanced.txt`, off unless named and held on the game's rules beside the fixes - in the save, the hash and the play checksum - where four were defines given as 0 or 1: `ai_lends_no_units`, `lone_brigade_takes_no_place`, `no_exhaustion_to_neutrality`, `sub_surprise_per_ship`. `with` is the frontmost file's that says it, as `without` is; a wrong name is reported, and so is one of the four old defines still given, which nothing reads. A figure stays a define. The savegame tool takes `with=`. A choice is switched in a running game by an order of the host's, `CSetChoiceCommand`, which a page gives with `OpenHOI3.SetChoice` and reads as `choices` of `OpenHOI3.Rules()` - BlackICE's page Rule Choices (`enhanced.md`, *The shape* and *What is built*; `modwindows.md`, section 6.6; `CChoices`, `CRulesReader`)
- an enhanced game's define `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP` - later the choice `sub_surprise_per_ship` - the user's ask: given and not nought, each attacking submarine rolls `NAVAL_COMBAT_SUB_SURPRISE_CHANCE` for itself in the first round, and only those that win have the bonus for its rounds; without it, or in a faithful game, the original's one roll a fleet for the whole side. Tested both ways and for a battle entered before its first round (`NavalCombatTests`); BlackICE gives it as 1 (`navalcombat.md`, section 3; `enhanced.md`, *Sea*)
- the unit AI's passes, run side by side, no longer count the controlled provinces each for itself: the count is made before them, where two passes counting at once ended the game in an exception - found with `seabattle` on BlackICE, two runs in three (`CUnitAiPass.RunHourly`)
- the enhanced fix `hostile_threat`: a cold theatre's second chance, and whether a province's forts are near, weigh the country's own threat of a neighbour that antagonises it and is no friend, where the original reads the neighbour's fear of the country - Britain's Home Command no longer lines the Irish border; 18 theatres take a front so in a BlackICE game to 1940 where 44 did (`CHostileThreat`; `agents.md`, sections 7.6 and 8.2; `enhanced.md`)
- the enhanced fix `garrisons_by_sea`: a block of land short of garrisons takes a spare division - or an over-full block's surplus garrison - from another block by sea, the agent keeping those it shipped counted for their block until ashore and safe from the sealift's releases; the friend's save, six weeks on, ships 41 and leaves Northern Ireland 5 against its 5 where it kept 35 (`CGarrisonsBySea`; `moving.md`, section 7.2; `enhanced.md`); and the savegame tool's `load` takes the rules switches, `enhanced` and `without=` (`savecheck.md`)
- the last two Lua methods Their Finest Hour's and BlackICE's scripts call that were not built, both from BlackICE's `country/GER.lua`: `CCountry:GetCoreProvinces()`, in the order of the original's list - as the cores were added, each province keeping its cores' places (`CProvince.CorePlaces`), a load's in province order as the original's - and `CConstruction:IsBuilding()` with its twin `IsConvoy()` (`lua.md`, section 4.8; `ministers.md`, section 7; `reversing/findings/FINDINGS-luaapi.md`, section 12). Found by setting every method the two mods' scripts call beside the original's registrations and what is bound here, receiver by receiver; every other name was another class's that is built, a Lua table's field, wxLua's or BiceLib's
- the enhanced fix `recall_spares_shipped`: the daily recall of land units left in a friend's land passes over one the AI is moving by sea - holding a sealift target where the country has transports, or in an invasion's land force - where the original's recall and its sealift or invasion send one unit two ways turn about; the user's fourteen American marine divisions, at Stoke from September 1941, are at Sunderland in seventeen days and aboard two days later (`CStrandedRecall`; `moving.md`, section 13; `enhanced.md`)
- the recall's rule for a trespasser holding a sealift target, for every game: sent only where the place found is a friend's, its target taken away, and otherwise left where it stands (`moving.md`, section 13)
- the AI trace names the file and function that gave a unit its order, where it named the caller's frame, which an inlined step hid; the savegame tool's `load` takes `marches=NAME,NAME` (`savecheck.md`)
- the enhanced fix `garrisons_by_sea` corrected, a tester's BlackICE game having shown a division with nine crossings of the Pacific: the split shipped a garrison to a block short by its targets, and the sealift, counting each area's need, sent it back the hour it landed - fifteen American divisions ashore 41 times in 500 days from April 1936, the 1st Marine Division eight times; and the agent's set of the shipped lost a division whenever the invasion planner held it for a day, so its target was released and given again. A shipped garrison is now told by its mark and its target alone, the mark kept for it aboard, ashore and in a friend's port; the sealift fills no area with a marked garrison; one at sea counts for its target's block and is given no other target (`CGarrisonsBySea`; `moving.md`, sections 7.2 and 15; `enhanced.md`). The savegame tool's `load` takes `voyages=TAG` and `only=TEXT|TEXT` (`savecheck.md`). **Narrowed the same day on the user's word**: the garrisons a theatre has beyond its targets, which the split counts for its largest block, are brought there by sea only at home - the theatre holding the capital, the block the capital's - so Britain still brings Northern Ireland's thirty home and the United States' Pacific theatre no longer ships Hawaii's spare divisions to Alaska (`CGarrisonsBySea.BringsTheRestBySea`). **And none is shipped in for a garrison the invasion planner holds for a day**, nor for one it has just let go or one waiting for a transport on its own ground: each counts for its block where the fix asks whether to ship one in, so a block one short for a day no longer marks a division by sea to drop it the next (`CGarrisonsBySea.Away`)
- troops aboard a fleet take no attrition at sea, for every game: a province nobody owns was no friend's here, so a passenger took the sea's figure - in BlackICE's North Pacific, attrition 500, a sixth of its men a day, found in the garrison runs above and settled by the user's word that the original does no such thing. The original asks its null country, a friend of every country with no overlord and of no puppet, whose troops aboard take the sea's whole figure - built so, and a line in `enhanced.md`, *Sea*. The base game's saves of 7 and 8 January 1936 measure it on France's Division de Tonkin, 3,974 of 4,072 brigades' strength the save's where 3,971 (`CAttrition.IsFriendsGround`; `upkeep.md`, section 3a; `reversing/findings/FINDINGS-manpower.md`, Attrition, *At sea*)
- the enhanced fixes `land_cold_from_threshold` and `land_heat_by_degrees`, from a friend's BlackICE tests: the cold in a land battle is a twentieth of how far below `LANDLOWTEMPERATURETHRESHOLD` the temperature is, by the define, where the original adds the threshold to the temperature - a step at a threshold below nought, and a bonus to the attack around one above nought - and the heat is a twentieth of how far above `LANDHIGHTEMPERATURETHRESHOLD`, by its define, where the original takes the define whole (`CWeatherEffects.LandCombat`; `landcombat.md`, section 4; `enhanced.md`)
- the `war` effect declares a limited war unless it says `limited = no`, for every game, as the original's does: ours took a missing `limited` as no, so every scripted war brought in the declarer's whole faction - Italy at war with Poland at once, Japan with the Allies and the Soviets - where the original's faction stays out and is not called (`CWarEffects`; `war.md`, section 9; `reversing/findings/FINDINGS-effectrun.md`, section 2.4.1)
- the enhanced fix `oob_block_numbers`: the units a `load_oob` file holds waiting to be placed take numbers of their own block by block - built for every game and made an enhanced game's fix on the user's word, before it landed, a normal game numbering as before (`CSaveIds.NextBlock`; `enhanced.md`): a file that writes one `unit_deployment` over and over with the same pairs - BlackICE's seven `AI_CAG_buildup` files twenty times each, four of Spain's six or eight - gave every copy the first's unit, wing and deployment numbers, so a command naming one found the first, and the playthrough record told the copies hour after hour as one unit led, assigned and moved: in BlackICE's game to 1960, 14 numbers of up to 20 "2nd CAG"s, 22.6 million of the record's rows. From BlackICE's 1939 save three months on, 40 air groups under 4 numbers before and under 40 after; a save from before is loaded as it is, its record with it (`units.md`, "A file of units as a game runs"; `playthrough.md`, section 5; `docs/compatibility.md`, entry 50)
- the enhanced fix `bombers_settle`, for French planes the user saw changing bases every day while rebels held land in France, as the original's do: the daily distribution of air units takes a unit holding a tactical bomber to a war candidate's theatre and the plans' wants give it back the next day, each change of theatre a change of base - a rising counting as a war's land. Under the fix the war-candidate move is passed over where the next pass's gain would give the unit straight back. BlackICE's AI moves air units between theatres 577 times in its first forty days where it moved them 2101, Italy's bomber groups no longer between Africa and home every day; a rising in Guadeloupe no longer sends France's bombers to Dakar and back (`CAirDistribution.GivenBack`; `agents.md`, section 10.3; `enhanced.md`). The savegame tool's `rebels` trial takes `at=`, `norising`, `airtrace=` and the rules switches, and tells every air unit's changes of base and of agent (`savecheck.md`). The transport groups' own turn-about, between the capital's pull and the gain, is left as the original's (`enhanced.md`, *AI*)
- the enhanced fix `building_effect_floor`, on the user's word: a script's `<building> = N` leaves no level below nought, where the original adds N with no floor and holds and saves the level below nought, built and working - BlackICE's atomic bomb events take twenty off every building of a province, which left Tokyo's infrastructure at ten below nought and Japan's capital in no supply area. The effect alone: what a save already holds below nought stays until an effect touches it (`CNamedEffects.Build`; `effects.md`, section 5; `enhanced.md`)
- eighteen of the enhanced mode's fixes made choices, on the user's word: rules where nothing of the original's is wrong - a figure the original reads nowhere given a meaning of ours, a balance the mods were built without, an AI doing more than the original's, a control or a look of ours - are off unless a mod names them under `with`, where a fix is on unless gone without; `recall_spares_shipped` and `tooltip_scroll` kept as fixes. Each keeps its name; a save holds `openhoi_rules_form = 2`, and one from before, without it, is read with each moved rule it did not go without chosen, so it plays on as it did (`CChoices.FormerFixes`, `CRules.Parse`, `CSaveTop.RulesFormOf`). BlackICE's `with` names the fourteen it played and its Rule Choices page's texts moved with them; its checkout plays every midnight to 10 February 1936 as before, and a save of 25 November plays on as before on both builds (`enhanced.md`, *What is built*)
- the lobby's map scrolls with the pointer at the screen's edge, on the user's report that it did not: the edge was held with the lobby's fixed wheel, which is the lobby's alone; the enhanced option and a scripted run's are its as a game's are (`CMapView`, `CFrontEnd.EdgeScrolling`; `map.md`, section 8; `frontend.md`, section 3)
- the game seeded again from a mod's page, for testing by hand - a battle played again from one save goes the same way every time: `OpenHOI3.Seed()` and `OpenHOI3.Reseed([seed])`, the order `CReseedCommand` with the seed chosen where it is given - drawn at random, or one typed in to see the same rolls twice - carried to every machine and into a recording, the host's alone; both generators start again from it. BlackICE's page Random Seed under Debug (`CLuaReseed`; `modwindows.md`, section 6.6.1; `replay.md`, section 2; `multiplayer.md`, section 5)
- the enhanced fix `queue_prices_current`, on the user's word that the queue's prices went unchanged for long stretches: every line of a build queue is priced again at the end of every day's share, where the original prices them again only on a day something of the queue is finished, on a change of law and as a line or a series' unit is queued. Some 20 ms a day for every queue of BlackICE's January 1943, under 1% of a day (`CBuildQueue.RunDaily`; `buildqueue.md`, section 2; `enhanced.md`). And the production queue's tooltip shows how a line was priced only while Alt is held, a mod's `OPENHOI_PRODUCTION_COST_HOLD_ALT` saying so in its place - a division of seven brigades had made a table of some sixty rows (`productionscreen.md`, section 8). The developer switch `--click=` takes `alt+` and `alt-`, holding Alt over a hover (`CSession.RunDeveloperArguments`)

- an enhanced game's playthrough record: what happened to every unit, brigade, battle, convoy raid, leader, war and country, as tables with indexes in the game and its save, a unit's removal and a loss told with why, and the questions a mod's page asks through `OpenHOI3.Playthrough` (`playthrough.md`)
- The Wiki: an in-game encyclopedia of the playthrough - a main page and a page for every war, campaign, battle, commander, unit, ship, province, encirclement and country, prose first with a chapter of statistics, battles counted, named and decided as an encyclopedia does, sortable lists, portraits and counter symbols, addresses to share and search; on F9, Shift+F9 for what is selected, and a W in the top right corner (`wiki.md`)
- The Wiki open to mods: a mod window's pages are pages of the Wiki drawn by their own Lua, a mod writes articles (`script/openhoi/wiki/`) and adds sections to the Wiki's pages, and a page opens the Wiki (`OpenHOI3.Wiki.Open`) - `wiki.md`, section 6
- The Wiki's pages made readable: every page read by a reviewer and reworked - a floating infobox, a
  history and a war's course as timelines in year folds with events opening in place, research by folder, tables that
  show 10 to 25 rows first, flags alone in narrow columns, short dates in cells, losses a side at a time, nothing shown
  that says nothing; the main page's boxes as timelines and lists, a page of a search's results (`wiki.md`, sections 4-5)
- The Wiki, a second round: tabs, back to where one was, a contents box, previews of links on hover, find
  in page and sharp typefaces at three sizes; categories, list articles, year pages, disambiguation and redirects from
  former names; what units and commanders inflicted, a country's enemies, how a war turned; a country's order of battle
  as a tree, and its units gone; an event's answer; how wars end, territorial changes and the home front recorded and
  told (`playthrough.md`); Alt and a click on the map or a screen opens the page of what was clicked
  (`compatibility.md`, entry 44) - `wiki.md`, sections 1, 3-5
- A page of the Wiki saved to share: the window's Save menu writes the page as one web page in an
  encyclopedia's look - everything folded or capped shown, pictures embedded, charts drawn - or a picture of the window,
  into `openhoi_wiki/` below the player's folder (`CWikiHtml`, `CWikiExport`) - `wiki.md`, section 5
- The Wiki and the record after the merge's review: the Wiki's and the mod window's keys left to the console
  and the chat, an arrow's release never held; saved pages named by their address and dated by the day made; the
  savegame tool's `userdir=` and `settings` on Linux; whole chart steps; the record's open hour kept in the save, so
  what was done between hours survives a load (`playthrough.md`, section 5); a damaged year left out, never a load
  stopped; a pocket's trapped side by one rule; distances the short way round the map; a war's and a campaign's
  figures counted while each country was in it; land-battle losses without air attack; days counted one way; risings
  no encirclements; a country with no land, or never formed, told as what it is - `wiki.md`, `playthrough.md`
- A unit's record beyond land battles: the damage dealt and taken in air battles, bombings and naval battles,
  each hour's losses shared out by the shots that caused them (`CDamageTrace`), in `battle_unit`; what bombs take off a
  province (`bombing`); an air unit's and a fleet's orders (`unit_mission`); land units boarding, getting off and landing
  on an enemy's ground (`unit_carried`); a unit's organisation and experience a month (`unit_month`) - each kept over a
  save while open; and the Wiki's unit page telling them, sections of their own - `playthrough.md`, `wiki.md`, section 4
- A save loaded faster: the generator moved on by the save's count with its twists alone, one for each 624
  draws, the twist itself with no branch and eight words at a time - every draw the same (`RandomSkipTests`) - and the
  folders' rules read once by the technology reader, not again for each technology; a late BlackICE save from 38 s to
  under 10 s, a new BlackICE game's world made in 2.3 s where it took 9.6 s; and the save's `count` of draws written
  whole, not cut to 32 bits, so a late game's load takes its generator on as far - `performance.md`, section 9;
  `compatibility.md`, entry 15
- The record's own damage dealt: each enemy ship a unit's fire hits, once a battle (`ship_hit`), and what a
  unit dealt in a land battle shared out from what each hour's settling took off its targets (`CDamageTrace.ShotAtUnit`,
  `SettledUnit`), so that a division in two battles at once is told what it dealt in each - both kept over a save while
  the battle is fought (`open_ships_hit`, `land_dealt=yes`), a land battle a save from before had open writing the game's
  count as before, and listed again over a second save and load (`legacy_land`); the Wiki's unit page
  telling only exact figures - a fight's damage as one total, air strength shot down and men only where all its fire
  could hit was aircraft or troops, the different ships it hit beside those it sank, no column of the enemy's whole
  losses - and how every unit's service ended in words of its own; the savegame tool's record check setting each
  engagement's damage dealt beside what was taken in it - `playthrough.md`, sections 2, 3, 5 and 8 (*Ships hit*, *A land
  battle's damage, the record's own*); `wiki.md`, section 4, *Unit*
- The Wiki without F9: the key and Shift+F9 taken away, proposed here as nobody needs them beside the top
  bar's W and an Alt and a click doing their work, and the W's tooltip telling of the Alt and a click (`compatibility.md`, entry 42 struck
  through) - `wiki.md`, section 1
- The Wiki's maps as scenes: what a map says built as plain data - a view, its moments and
  layers of fills, borders, paths, arrows, markers and labels (`CWikiMapScene`, `Interface/Wiki/Maps`) - drawn by a
  renderer that skips a kind of layer it does not know, an encirclement's strip painted to the very bytes it was before;
  four modes, roles, political, mixed and factions (`EWikiMapMode`, `CWikiMapColouring`), the mixed first and the
  factions' first for a campaign and a war; drawn through the game's own map surface, an off-screen view of it with a
  camera and a world of its own, its land, beaches, rivers, borders, sea and surf as the map draws them while the game's
  map never changes (`CWikiMapMirror`, `CMapMirror`), and flat by a shader over the province ids where a map has no quad
  cache (`CWikiMapCanvas`); and maps built for more pages - a unit's road and a slider through its service, a
  commander's battles and his commands' roads, a province's location, a country's land today and at its largest, a
  war's fronts at its start, at each side's largest and now - `wiki.md`, section 5a; `mapdraw.md`, section 7
- The Wiki's maps' overlays: counters, arrows, paths and labels drawn into a map's own off-screen view with
  its land, the counters the game's far counter through `counter.fx`; a land battle's close-up as the picture of its
  infobox - its first engagement's units where each stood, an attack arrow from each province the attack came from, each
  stack's men at the month's turn, the sides' men in the caption; a campaign's land at its start, its most men and its end
  with each side's men in and beside its battles' provinces written large; a slider's frame, buttons and play; a
  marker's click opening its page; a saved page's overlays as an SVG - `wiki.md`, section 5a; **the same day, as the
  video looks**: a campaign's and a war's maps drawn first in the factions' mode, now among the window's buttons - each
  side its leading country's faction's colour, laid over the far map's paper as the video's wash, the front a dark line -
  a campaign framed on its own ground, its men written as the video's armies are, near the front, on their own land and
  never over each other; and an encirclement's each stage with its trapped divisions as counters where they stood (only
  where as many as the record counted), the enemy's beside it, and its men large over it, the record's own figures where
  it has them - `wiki.md`, section 5a
- A headless game played as a country: the savegame tool's `player=TAG`, or the mod's
  `common/openhoi_headless.txt`, makes the AI play that country in a person's place - the script's `ai = no` and the
  rules that ask who plays take it as a person's, its decisions, events, ministers and armies the AI's, its events
  open once at a time - so BlackICE's `Black_ICE` and its difficulty are taken in a game nobody plays
  (`CGameState.StandIns`, `CHeadlessFile`) - `headless.md`, section 6
- A headless game's set-up as a list: the mod's `common/openhoi_headless.txt` lists the decisions the
  stand-in takes before the first hour, in order, each asked as it comes and one that may not be taken told, never
  forced, and the options its events are answered with; `setup=FILE` reads such a file from anywhere in its place, and
  `decision=` and `answer=` give over it, in `headless` and `reload` (`CHeadlessSetup`, `CListedDecisions`) -
  `headless.md`, section 6
- The Wiki's events: a page for every event the record saw fire that is not hidden, `wiki://event/<id>`
  (`CWikiEventPage`), laid out as an encyclopedia's article on a historical event - its picture, firings, countries,
  place and who answered in the infobox, what in the files fires it, its text and its options, what the option chosen
  did told as its script writes it and never reckoned against the game today (`CScriptWords.AsWritten`), and a table of
  its firings; the countries' and provinces' histories linking to it, and a year's and a country's events as
  categories - `wiki.md`, section 4, *Event*; `scripttext.md`, section 4, *Told as written*
- The Wiki's lineage and places: a unit's battle honours, and its lineage in a US Army lineage's terse
  form, each verb from one table of the record (`CWikiLineage`); a division's assignments, and its strength, losses and
  brigades by month; a war diary, a month a fold; a fleet's and a ship's log with numbered patrols; a battle's opposing
  forces as two trees at its first hour; a province's changes of hands, rulers, units seen and worst day
  (`CWikiProvinceHistory`); a page for the siege of a place held in a pocket a month or more (`wiki://siege/<pocket>`,
  gone since: its pocket's page tells it, below);
  and lists of the most fought-over places, the capitals that never fell and the longest sieges - nothing added to the
  record - `wiki.md`, section 4.1
- The Wiki's memorial: every division, air wing and ship the playthrough lost, read from `unit_removed` and
  `ship_sunk` - an event's removal and a rising's dispersing no loss - each tied to a battle, an encirclement, a war or
  the fleet carrying it only where the record ties it in the hour; a country's roll of honour (`wiki://memorial/GER`), a
  war's memorial wall (`wiki://wall/5`), the lists of shipwrecks by month (`wiki://shipwrecks/1941-05`) and the naval
  and air lists beside them; the day page's and a province's losses counted by the same rule - `wiki.md`, section 4,
  *The memorial*
- The Wiki's record book and its Trivia chapter: a chapter after the statistics that any page adds to
  (`CWikiTrivia`), so that what reads as sport stays out of a page's lead and infobox; careers year by year, the year's
  leaders (`wiki://records/1941`), the book's index and each country's records; runs, milestones, rivals and
  head-to-heads, with the list of two's battles (`wiki://versus/`); a land victory graded Pyrrhic, decisive or close by
  printed rules; a battle's box score; a country's black and finest days; a random article on the window's own
  generator - all derived from the record, which gains nothing (`CWikiRecordBook`) - `wiki.md`, section 4, *The Trivia
  chapter* and *The record book*
- Why a land battle went as it did: the record keeps, for each side of a land battle, the attack its units
  brought and what each thing the hour multiplied in changed of it and of their defence, in the game's order, down to
  what they fired (`battle_fire`, `battle_factor`); the shots fired, met, beyond the defence and landed beside the
  dice's average; the tactics picked (`battle_tactic`); and the sides at each day's start (`battle_day`) - read from
  inside the hour, drawing no roll and setting nothing (`CBattleTrace`, `CPlaythroughBattleAnalysis`,
  `CLandFire.LandingChance`), summed per battle, side and factor, kept in the save while the battle is fought
  (`open_battle_analysis`), and none for a battle a save from before had open (`partial_analysis`); a land battle's
  page telling it as factors, shots and the dice, tactics and strength by day (`CWikiBattleAnalysis`). The base game to
  1938 hashes the same at 730 of 730 midnights with the record and without it - `playthrough.md`, sections 2, 3, 5 and
  8; `wiki.md`, section 4, *Battle*
- The Wiki's politics and a page's foot: succession boxes on politicians' and commanders' pages; a page for
  each post (`wiki://office/GER-armament_minister`) with its holders and an Armament Minister's figures, and one for each
  cabinet; a country's laws over time and its figures beside the world's; folded navigation boxes at the foot of a
  war's, a campaign's, a battle's and an encirclement's pages; the mobilisation race, the neutrals, the production of
  the war, and a page for each mod laid over the install (`wiki://mod/<name>`); the record keeping whom a post and which
  law each change replaced (`from`), and each brigade, ship and air group a production line delivered (`produced`) -
  `wiki.md`, section 4, *Politics, the page's foot, and the topics*; `playthrough.md`, section 3
- The Wiki's newspaper: each country's weekly paper, `wiki://paper/GER/1940-05-18`, made from the record
  as it is opened - a masthead after its capital, the week's stories ranked by a printed rule, headlines in the words of
  a period wire report chosen by a hash of each story's own facts, "From the fronts" and "In brief"; slanted by
  selection and order alone, a country at war leaving out what its side lost and one at peace printing both sides; its
  run from its country's forming (`Interface/Wiki/Paper`) - `wiki.md`, section 4.2
- The Wiki's stories: a sifter of ten patterns over the record - divisions rebuilt from near destruction,
  returns, unbeaten runs, divisions in every campaign of a war, capital ships sunk by smaller ships, ships hit and never
  sunk, capitals that changed hands, the longest siege, a commander who beat one opponent every time, encirclements
  holding - each with its rule printed wherever a story of it is told; a story's page, a section on each page it is
  about, the lists and the unusual battles; the main page's "Did you know" and a box of developing stories; a mod's own
  patterns in Lua (`extends = "stories"`); made from the record as it is read, nothing saved (`Interface/Wiki/Stories`)
  - `wiki.md`, sections 4b and 6.10
- The Wiki's charts: one system laid out once as shapes, painted by the window and written as SVG for a
  saved page - lines, a war's bars and running total, a calendar, a streamgraph, Nightingale's rose and a flow - every
  figure written or shown on hover exact (`Interface/Wiki/Charts`); a war's shape and its calendar of engagements; a
  page for every day of the playthrough (`wiki://day/1941-06-22`); battles shaded on a campaign's and a unit's charts; a
  country's losses as a rose, its industry and army as sparklines in its lead, where its divisions went as a flow; the
  world's industry as a river of nations - `wiki.md`, section 5b; section 4, *Day*
- Cards and squares: a page's infobox with its map, its lead's first sentence and a footer of its address
  and day painted off the screen as a picture by the window's own drawing (`CWikiCardPainter`), saved beside the pages
  saved and put on the clipboard; a war's squares, one a month, copied as text; offered in the Save menu and on a right
  click on the infobox - `wiki.md`, section 5, *Cards and squares*
- The Wiki's pages made quick on a large record: a war's campaigns and its sideshows made once for a
  reading of the record and a group's end kept as it grows - a BlackICE commander's page of 86 battles from 10 to 12 s
  to 0.2 s on a record another page has read, about 1.4 s on one read afresh; the moves to a province kept by province
  once read, a province's page from 150 ms to about 40; the stories sifted for a subject's page alone; the record book's
  first build from 1.7 s to 1.4 - every page the same to the byte (`WikiSpeedTests`) - `wiki.md`, section 7, *Build
  times of a commander's and a province's page*
- A battle's men lost checked against the units' strength: BlackICE's battles of half a million men are the
  game's own count and nothing is counted twice - a stint a row, a division refitted and sent in again counting what it
  lost each time; the savegame tool's playthrough check setting each division's stints and months beside its strength -
  `playthrough.md`, section 8; `savecheck.md`
- The player's own notes in the Wiki: an "Article" and a "Talk" tab over every page, the talk the player's
  notes on it, written in place; articles of the player's own (`wiki://note/`), renamed and deleted; addresses in the
  text as links; the category "Your notes", the main page's box and the search; a saved page ending with its notes;
  kept in the save (`openhoi_notes`), but no game state, and a game sent between machines carries none -
  `wiki.md`, section 8; `savegame.md`, section 27
- A video of the war: `--export-video=` writes an enhanced game's record as a film, a frame a day - each
  side's land in its faction's colour (the maps' new factions mode), the front, each army's men interpolated between the
  months and written large over its land, the date, a caption from the record's events, no sound - drawn off-screen
  through the map's own surface and piped to ffmpeg, or as PNGs; the `video` command of the savegame tool walks one as
  text (`Interface/Wiki/Video`) - `video.md`; polished the same day: no figure ever over another (a garrison written
  with its neighbour, two over each other merged, one nudged onto its own land or over the sea, the last left out), each
  side one flat colour nearly solid, the sea a muted blue, and a war or a surrender captioned before a capital taken
  (`CWikiVideoLabels`) - `video.md`, sections 4 and 5; made in the game the same day from the Wiki's Save menu - a
  campaign's or a war's page as its own film, framed on its map from its first day to its last, or any region over any
  days - with the clock paused and held, a window of the frames done with Cancel, the file beside the Wiki's saved pages
  (`CWikiVideoDialog`, `CWikiVideoPlan`) - `video.md`, section 8; a video without ffmpeg the same day: a WebM written by
  the engine itself, each frame a VP8 key frame lifted out of Godot's own lossy WebP (`CWebpVp8`) and put in a WebM of
  our own (`CWebmWriter`, `CEbml`), always there; an MP4 by ffmpeg, or else by Windows' own H.264 encoder through Media
  Foundation (`CWikiVideoMediaFoundation`, not yet run on Windows); PNGs only where chosen and any other name refused,
  never a folder unasked; the Save menu's two items made one, *Save map video…*, its dialog with a Format, a size
  estimate, *This war's days*, and an end that says the file's length and size - `video.md`, sections 1 and 8
- The Wiki on any date: any page kept for past days as it read on a day, `wiki://country/GER@1938-03-09`,
  made from the record cut at the day's last hour (`CPlaythroughTable.Upto`, a view sharing the table's columns) with
  what has no past left out or read back from the record, and a hatnote saying so; a subject not yet recorded a page that
  says so; a page's history by month and two days compared line by line on red and green; the day as a control under
  every kept page's title - `wiki.md`, section 9
- The Wiki's round of fixes: a country told only while it stood - its laws, posts and research its own
  from the start or its forming to its annexation, one rule for every page (`CWikiLifetime`), and a paper's run with it -
  `wiki.md`, section 4, *A country's life*, and 4.2; a side named as it stood at the hour, by the country that began the
  war on it (`CWikiWarPage.SideLeader`; named by that leader's faction from later the same day, below), in the day's, the year's and the papers' lines and in a video's captions -
  `wiki.md`, section 4; `video.md`, section 5; the record's indexes warmed a step at a time ahead of the pages while the
  window is shown and the clock stopped, and a battle's camps and a war's engagements kept, so that a war's page, the
  first page after an hour and a comparison are made faster - `wiki.md`, section 5, *The record warmed ahead of the
  pages*, and section 7; the record's columns cut to their rows once a save is read and grown by a quarter past 65,536
  rows (`CPlaythroughTable.TrimExcess`) - `playthrough.md`, section 4; a video's export waiting for the hours in flight,
  reading each frame back while the next is drawn (`CWikiVideoReadback`), the game's map not drawn behind it, and
  leaving by the ordinary quit - `video.md`, sections 6 and 7, *The quit*; the world preset the map's whole width,
  letterboxed on the world's rows (`CWikiVideoArea.Bands`) - `video.md`, section 1; and the open window making no new
  arrays a frame - ImGui's staging kept and grown, a chart's shapes kept and one out of sight not painted - `wiki.md`,
  section 5, *What the open window costs a frame*; and a paper's capital ships those their unit files mark `capital`,
  not those whose key holds a word - `wiki.md`, section 4.2; two tables in the record before the final game - a
  country's month of replacements, strength brought back, the manpower it took and strength delivered new, by kind of
  unit (`country_reinforced`, its tally in the save), and every brigade's end with why (`brigade_removed`, told where a
  brigade leaves) - `playthrough.md`, sections 2, 3 and 5; on them a country's losses against its replacements with its
  crossover month (`CWikiCrossover`) and a brigade's end in its unit's table (`CWikiBrigadeEnd`), "not recorded" in an
  older game - `wiki.md`, sections 4 and 5b;
  the record keeping each country's capital as it begins and
  every move after (`capital_moved`), a commander's change of country (`leader_country`) and every level held as it
  begins (`technology_start`) - `playthrough.md`, sections 2, 3 and 5 - and the Wiki naming a capital and a commander's
  country on a past page, in a paper's masthead, datelines and "the Polish capital", a Fall and the capitals' story as
  they stood, "Not recorded" where an older record does not know, and counting the firsts in the world from the levels
  kept - `wiki.md`, sections 4, 4.2 and 9 (`CWikiCapitals`); a country formed at a day's first hour by an event's answer
  starting from the next midnight's look, one annexed twice ending at the first, and a war's commanders flagged by
  their own country - `wiki.md`, section 4, *A country's life* and *War*; the record's pacts - every alliance,
  non-aggression pact, guarantee, military access, embargo, influence, alignment, trade, lend-lease, technology shared
  and leave to run a debt made or ended, at the hour's look, and those standing as it began with their own start
  (`pact`, `CPlaythroughPacts`) - and what a war's end gave: each war goal enforced at a capitulation and what it did
  (`war_goal`), each peace by who offered it (`peace`), each government gone into exile or home (`exile`) -
  `playthrough.md`, sections 2 and 3; and the Wiki's telling of them: a country's foreign relations, a war's aftermath
  with its goals and peace offers and its result's government in exile, its course with the pacts its outbreak broke, a
  day's and a year's events and the papers' pact stories, a save from before counting them from its load and saying so, "Not recorded" as of a day before it - `wiki.md`, section 4
- The player's pages as the Wiki's own: the notes written in a small part of an encyclopedia's markup -
  headings, bold and italic, links to pages and to the player's articles, nested and numbered lists, tables, rules,
  categories of the player's own - read into the page model every page is drawn from (`CWikiText`), what cannot be read
  shown as typed in red with why; templates that pull an infobox, a map, a chart, a card and a small set of figures from
  the record, as of a day where one is given (`CWikiTemplates`, `CWikiFigures`); an editor of source and preview with
  Save and Cancel, a small bar and an undo of its own (`CWikiNoteDraft`); each save a revision, fifty kept in the
  save's notes block, with a history, a revision as it read and two compared (`CWikiNoteHistory`) - `wiki.md`, section
  8.1; `savegame.md`, section 27
- The Wiki's data round: a name held as its bytes read as the game draws it - "I. Ustaška divizija", not
  "Usta?ka", in the window, the cards, a mod's window and the AI debugger (the fonts' 0x80 to 0x9F mapped to Windows-1252's
  characters, `CImGuiTypeface`), found by "ustaska", and saved with its š (`CWindows1252.ToDisplay` in the search's fold,
  the saved page and its file name, and SaveCheck's writing); a unit that never held anything neither found nor drawn by
  Random article, its page kept for a link (168,788 pages to draw from on the BlackICE master game's 1944 save, 69,712
  after); a battle's strength as "men at the start" and, from its days, "men at most" (`CWikiBattleStrength`); and a
  country whose files declare no minister - BlackICE's helper `OMG` - not ranked beside the world, among the neutrals or
  in the mobilisation race, each note saying so (`CWikiRanking`) - `wiki.md`, sections 4 and 5
- The Wiki behind the lobby's rule to collect statistics: with the rule off no playthrough record, no
  save block and no Wiki by any way in - its top-bar button put away, no Alt and a click, no video - the player's notes
  kept in the save; a save's record dropped as the rule is turned off at Play, and begun at the load as it is turned on,
  its pages then calling its first day the chronicle's (`CPlaythrough.FollowRule`, `BeganAtLoad`); a save that holds a
  record read with the rule on; `nostatistics` for the savegame tool - `playthrough.md`, section 1; `wiki.md`, sections
  1 and 4
- A country's government and laws as galleries: a table's rows drawn as boxes of one width, each row of them
  as many as fit in the width at its top - beside the infobox or below it - and centred there (`CWikiGallery`), the rows
  still the table's, so that find, a past page, a comparison and SaveCheck's dump read them unchanged; a box an office -
  the post, the minister's portrait at twice its size or the politics screen's empty post, his name, party's colour,
  personality and "Since … · N days" - and a box a law group - a pip a law with the one in force filled, the law, since
  when, the law it replaced and the whole chain on hover - the oldest first, ties in the files' order
  (`CWikiGalleries`); the saved page's gallery, centred, each portrait once in its style; and the window's switch to the
  tables, the player's `wiki_galleries` - `wiki.md`, sections 4 and 5, *Galleries*
- The Wiki's explanations behind a "[?]": a hint beside a section's heading, on a block and after a run's
  words (`CWikiSection.Hint`/`Explain`, `CWikiBlock.Hint`, `CWikiRun.Hint`), its text on hover in a wrapped tooltip and
  pinned by a click (`CWikiWindowHints`), "Show explanations" under "Aa" printing them all, find in page reaching and
  pinning them; a saved page's footnotes and its list of notes at the foot; the player's `{{note|…}}`; about a hundred
  of the engine's notes moved into hints, the mixed ones split, what a reader must see left printed, and three older-record
  clauses printed only where the record is old - `wiki.md`, sections 4 (*Notes and hints*), 5 (*Hints*) and 8.1
- The Wiki's maps made light: one picture a section - a war's fronts and a campaign's course one map stepped
  through by the slider, each moment named on it, a country's territory one map switched between its largest and today,
  an encirclement's stages a row of small ones; a saved page every moment, as a gallery (`EWikiMapLayout`); a page's
  pictures kept while it is shown and let go as it is left, other tabs' within 256 MB; a picture through the map's surface
  stripped of its meshes and materials once drawn; the factions' wash filled at the picture's size; the province raster
  cut once a view on a thread of its own, by marking ids; the surface's uniforms read once a shader - `wiki.md`, section
  5a; `savecheck.md`, *The Wiki's maps in the client*
- A war's sides named as they stood: by the leader's faction then, "the Allies", in the faction's own name -
  else "Germany's side" - a leader holding no land passing the lead (`CWikiWarSide`); in a war's map, its captions, step
  names and key a moment at a time, its course, a day's page, a country's wars, the papers and a video's captions; a war
  map's "As it ended" dated as its page; how a war turned counted at its last hour fought - `wiki.md`, sections 4 and 5a
- The Wiki from the end-of-game screen: a mod's window `openhoi_endscreen_wiki` put into `back_end`, its
  button `wiki` opening the Wiki over the screen on its main page, none where nothing is declared or the game has no
  Wiki (`CEndGameWiki`); the session's keys stopped under the screen - `endgame.md`, section 3a; `wiki.md`, section 1
- A war's sides at the hour: a country that changed sides on both, each figure credited to the side it was
  on at the hour (`CWikiRecord.SideSpans`, `SideAt`, `SideIn`) - BlackICE's Italy of 1940-1950 with 6,371,912 men lost
  for the Axis and 27,134 for the Allies in the War of German Aggression, where all 6,399,046 went to "Poland and
  allies", its campaigns' "Won" the right way round (Roma 12–154, not 0–166), its own page a row a side; a side named
  for the whole war by the faction that named it most months, else by its opener (`CWikiBelligerents.Whole`); a war
  whose battles went to an earlier one saying so, where war 11 said "after no battles" of nine and a half years
  (`WarsTakingBattles`, `CountedElsewhere`); attrition off a war's page, which counted a country's men once in each of
  its wars - Italy's 1,657,019 as 4,741,495; a pocket's counters named and coloured by side honestly, its sides at the
  stage's hour; the paper's outbreak story naming sides as the war's map does; a country's enemies and the war
  squares' side read at the page's hour - `wiki.md`, sections 4, 5 and 5a; `playthrough.md`, section 2
- The unit panel's units under a headquarters sorted by level: army groups, armies, corps, divisions,
  fleets, air, each level in the order it is under the unit, as the original's insert does; they were in attach
  order, so a theatre's wings stood above its army groups - `unitpanel.md`, section 8
- The global `OpenHOI3` made in parts: one class that owns it, a part for each group of its members, put
  under it in two steps - what every Lua state has, and what the screens' state has for a mod's pages - with the one
  list of its members held by a test - `mods.md`, section 6; `modwindows.md`, section 6
- A script's own log lines: `OpenHOI3.Log(text)` in every Lua state keeps a line of the kind `script`
  among the program's log lines, in memory only, which a mod's page reads through `OpenHOI3.Logs`; BlackICE's
  `Utils.LUA_DEBUGOUT` sends its lines there beside writing its file, and its Logs page shows them - `logs.md`,
  section 5
- The machine, the graphics and the memory in the log, and the memory report: two lines at the start - the system and
  processor, the card with its driver and what the engine draws through - a memory line every five minutes and at
  each gigabyte's change, and a file `memory-<time>.log` that says what the memory is made of - the address space
  summed up, the ten classes there are most objects of and the ten largest objects named, the engine's objects, nodes
  and textures by class and size, the Lua states - written when a mod's page
  asks through `OpenHOI3.Memory`, by `--memory-report`, and by itself from 12 GB on; BlackICE's page is Memory, under
  its Debug tab - `logs.md`, sections 6 and 7; `modwindows.md`, section 6.11
- The lobby's button that opens the folder of saves: a mod's window `openhoi_lobby_save_folder`, a
  built-in button beside the Saved Games tab and shown only with it, opening the player's own folder of saves in the
  system's file browser - `frontend.md`, section 3
- An export's libraries built optimised: the simulation, the readers, the interface's text and the Lua's
  classes were debug code in every export before that, Godot's `ExportRelease` being no configuration the plain .NET
  SDK optimises for - an export's base game 98 to 108 days a minute at the top speed before, 172 after, the
  original's 118 - `docs/performance.md`, section 2
- The Wiki's main page and a campaign's figures: "The encyclopedia of *your* playthrough" under the title,
  the welcome two centred lines - the counts, then today and the player's country with its flag (`CWikiPage.LeadCentred`);
  a campaign's strength at its start and men in the field counted as its maps count, the land units in its battles'
  provinces and beside them at each month's turn, the strength row dated by that turn - BlackICE's Italian campaign of
  1942-1949 352,542 | 431,125 men at its start where it read 9,067,697 | 10,033,260, that turn the last at or before
  its opening, never one after it ended (`CWikiMapMen.Opening`) - and its encirclements those of that area - `wiki.md`,
  sections 2, 4 and 7
- The Wiki's bar and a past page's header: the bar's buttons as icons, a menu holding *Share*, *New
  article*, *Random article*, *Font size* and *Show explanations* (`CWikiWindow.DrawMenu`, `DrawBarIcon`); "View page
  history" a link at the tabs' right; a past page's "Revision as of 9 March 1938" with its older, latest and newer revisions - those its
  history lists - in place of the month buttons and the day field; and the switch "Government and laws as: Gallery |
  Table" dropped, government and laws always galleries and `wiki_galleries` no longer a setting; and a *Theme* in the
  menu - Classic, the window and pages as they were; Light and Dark, the default, a browser's window round a page in an
  encyclopedia's light or dark colours (`CWikiPalette`, `CWikiWindowTheme`); Army, Dark's window and page in the mod
  windows' `army_green` - kept as `wiki_theme` - `wiki.md`, sections 5 and 9
- The Wiki's page head and foot: the main page's title and the line under it centred
  (`CWikiPage.TitleCentred`); a page's categories one block flush against its right edge; no kind ("Country", "Battle ·
  land") over a title; no line "From the Wiki, the chronicle of this playthrough" under one; and a sentence counting
  over time saying "since" the record's first day - "three holders since 1 January 1936" - its `_SINCE` keys, not "in
  this playthrough" - `wiki.md`, sections 3 and 4
- The Wiki's list of countries: titled "List of countries", its day and its criteria for inclusion behind a
  "[?]", a country in a battle's camp that never held land listed too (the base game's Partisans); and beside the
  industry's river **Army sizes of the world** (`CWikiArmyRiver`), each country's men under arms by the month - on the
  base game's 1942 save 4,047,761 men in the world on 1 February 1936, 9,765,897 on 1 January 1942 - `wiki.md`,
  sections 4 and 5b
- The Wiki's savings: every sortable table's headings marked, a muted bar or the sort's arrow; a table saved
  as CSV from a right click, *Share* ▸ *as CSV*, in the reader's sort with every row (`CWikiTableCsv`); a chart or a
  map in the page's body as a PNG the same way, painted off the screen as a card is and named after its page and the
  heading over it (`CWikiPictureName`); every saving asking where with the system's own save dialog; and the URL
  commands, `wiki://export/<command>?…`, each saving a menu offers asked for by an address typed or followed as a link,
  what is wrong said on the bar with the right choices (`CWikiCommands`, `CWikiWindowCommands`) - not looked at in the
  client; the CSV with a byte-order mark, for Excel, and words that begin as a formula does kept words by an
  apostrophe before them; one save dialog at a time, a saving asked for while one is open refused with a word on
  the bar; a saving a mod's page asks for made only through the save dialog, never straight into `openhoi_wiki/`; a
  name with a dot of its own given the type's extension, only an extension the dialog listed kept; and a film with no
  title saved as `Video`, a key - `wiki.md`, section 5; `video.md`
- About the Wiki: `wiki://special`, the menu's last item, as an encyclopedia's Special:Version - the
  versions and checksums that made it, the mods laid over the install in the order a file is looked for in them, every
  URL command with its parameters and an example to click, and the credit "The Wiki was built by the BlackICE team",
  the forum a web link opened in the system's browser (`CWikiSpecialPage`, `CWikiRun.Url`) - `wiki.md`, section 4
- A country's page in fewer words: its map captioned "Germany on 1 January 1942.", a minister's card with
  his day in office and no count of days, the laws' lead "Between 1 January 1936 and today, Germany has changed its laws
  four times." counted over the country's own life (from its forming, to its annexation), why a country is not ranked behind the "[?]" of *Beside the world*, and its trivia one bulleted list
  with no subheadings and no contents line - `wiki.md`, sections 4 and 5a
- A battle's camps by their faction: a camp of one faction named by it - "Axis", or where a faction has no
  adjective a noun, "a decisive victory for the Allies" (`CWikiCampName`, `CWikiCamp`, the `_NOUN` keys) - where any
  three countries had been "German and allied"; the lead saying the infobox's grade; the battle's map's caption and key
  naming the camps the same ("17,958 men of the Allies attacking"); and a campaign's lead saying how it closed, "and the
  Battle of Vitteaux, a victory for the Axis, closed it on 7 March 1940", or that it is still being fought; every page
  and the papers naming the camps by one rule, at the battle's first hour and each against the other
  (`CWikiCampName.OfBattle`), so two camps of the Axis are never both "Axis"; and the possessive, "the Allies' side",
  made of the localisation's keys alone (`CWikiWords.Possessive`, `WIKI_POSSESSIVE_S_ENDINGS`) - `wiki.md`, sections
  4 and 5a
- The Wiki's consequences in its own words: an event's or a decision's effects, told as written, worded by
  the Wiki where the original's words leave a reader guessing (`CScriptWords.Prose`, `CEffectProse`) - a loss by how
  much, "Germany loses 10 in neutrality" for "loses -10"; a country's own figure with it named, "Germany gains 5
  dissent." for "Gain 5 in dissent."; "every country" for `ALL`; a building by levels; and a region's cores, cessions and
  control in words, "Sudetenland becomes core territory of Germany." - the game's tooltips keeping the original's -
  `wiki.md`, section 4, *Event*; `scripttext.md`, section 4
- A battle's units on their own side: the record gives a unit that left a battle and had its fire settled
  after the side its owner fought as, not the defenders' (`CPlaythrough.SideOf`); the Wiki reads every unit's side by
  its owner where the battle's countries put it on one side alone (`CWikiRecord.UnitSide`, `UnitCamp`), so a record
  written before reads right - BlackICE's 1952 battle 96377's Axis order of battle 20 rows, where 24 Soviet attackers
  had stood at its foot; the record keeping each open battle's countries by side itself and in a save
  (`open_battle_countries`), so a country whose units had all left a battle before a save is still on its side at its
  end after a load; and each row's side worked out once for the whole table, BlackICE's 1952 warm-up 3,516 ms to
  3,364 - `playthrough.md`, sections 3 and 5; `savegame.md`, section 26; `wiki.md`, section 4, *Battle*;
  `savecheck.md`; `performance.md`, section 2
- The Wiki's decisions: the record's `decision` rows tell who took each - the AI, a person, or not known
  where a person's diplomacy is handed to the AI - read from the game as the order runs (`EDecisionTaker`); a page for
  each decision taken with a title in words, the flag of the country that took it in its infobox, its text, what it did
  as its script writes it, the events it fires and every taking (`CWikiDecisionPage`); the list `wiki://decisions`; a
  *Decisions* section on each country's page; linked from the day's and year's pages, the country's history, the event
  it fires and the mod's page - the base game's 1942 save, 48 decisions, each with a page - `wiki.md`, section 4;
  `playthrough.md`, section 3
- The Wiki's way in: About the Wiki opening with *How to use the Wiki* - Alt+Click, tabs, the window, the
  player's notes, each sentence checked against the code; a link's card ending "Ctrl+Click or middle-click to open in a
  new tab.", and a map picture's links opening tabs as every other link does; the main page's "Did you know…" ending
  "More stories · Unusual articles · Lists", the lists' lead "A collection of lists processed by the in-game data."; and
  the engine's own Wiki button in the look and size of the game's alert icons - a frame of `GFX_alerticons` with its
  picture taken away, made from the strip's frames that inform, and a serif W in the colour of their pictures
  (`CWikiButtonFace`) - `wiki.md`, sections 1, 4 and 5; `compatibility.md`, entry 41
- The Wiki's places: "For other uses, see Berlin (disambiguation)." on every page whose title others have,
  from names made with the search's index and never made again for a page (`CWiki.Shared`); a province's State, Region
  and Continent read from the map's overlapping regions (`CWikiProvinceRegions`) - BlackICE's two Berlins "a province of
  the USA, in East Germany" and "..., in New Hampshire" on the disambiguation page, where both had read "a province of
  the USA"; its picture, the province window's (`CWikiPage.PictureOr`); "Country" for "Owner"; and its history one
  section with Owners, Units and Airfield under it, the capital's changes of hands under Owners - `wiki.md`, sections 4
  and 4.1
- The Wiki's battles and pockets: a battle's map showing its engagement of the most land units, an arrow
  from every attack, zoomed to them - BlackICE's close-ups about 40 map pixels wide where they were 90; its lead naming
  its campaign; a pocket's map captions counting the divisions drawn and their men as the stacks give them, so that
  caption and picture agree; and the siege's page gone, its one sentence of its own the end of its pocket's lead and
  every link to a siege opening the pocket - `wiki.md`, sections 4, 4.1 and 5a
- The Wiki's ships: a ship gone with its fleet - annexed, exiled, disbanded - no longer called sunk, but
  lost for its fleet's reason, or "left service" where the record cannot say (`CWikiRecord.ShipEnd`) - BlackICE's 1952
  Bismarck "Lost when its country was annexed", the lists of shipwrecks 2,678 warships where 2,772; a ship's page only
  for a ship, where `wiki://ship/1` had been a headquarters' brigade; the lists of shipwrecks with infoboxes and leads
  naming ships; and a battle's losses naming the ships of a side that lost five or fewer - `wiki.md`, section 4
- The Wiki's people: a commander's career a list, a step an item; a unit's brigades a list by name and
  type, and in whose land it fought, by country and years, where it said from where to where
  (`CWikiBattleLands`); the lists of two's battles with a casualties column and a total, and reached from a battle's,
  a list's and a commander's or unit's *See also* and Rivals and from a country's *Enemies* sentence - `wiki.md`,
  section 4
- The Wiki's countries: a country's losses and replacements ending with its life, as its other charts do -
  BlackICE's Spain 15 months, not 192; and its army's order of battle drawn as a tree of boxes after Niehorster's
  charts (`CWikiTreeLayout`, a chart style `Tree`), opened level by level within 40 boxes, what a reader opens kept with
  the tab, a strip that scrolls across where it is wider than the page, the list kept under it shut - BlackICE's 1952
  USA 2,567 boxes, laid out in 0.1 ms as it opens and 2.7 ms all open; every chart's shapes outside the clip passed
  over - `wiki.md`, sections 4 and 5b; `savecheck.md`
- The Wiki's wars: two map modes offered, mixed and factions, every map opening in the mixed; a war's
  length under its dates, "(9 years, 6 months, 16 days)"; a war left by an event's or a decision's effect naming it -
  BlackICE's war 11 "Ended by the event The Allies accepted"; a war's course opening with its bloodiest battles and the
  most valuable cities that fell, and telling each campaign's end; a campaign's infobox map at its most men, and its
  lead saying how it ended in a sentence of its own; and a list of battles saying the grouping rule whole - `wiki.md`,
  sections 4 and 5a; `savecheck.md`
- The second polish round's review answered: a campaign's strength row at its peak, "Strength (at most, 1
  Feb 1945)", the map's middle moment the same turn and its infobox map captioned "The campaign map as of 1 Feb 1945."
  - BlackICE's Italian campaign 2,150,716 | 4,612,402 men where "at start" gave 319,714 | 46; a battle's map reading
  each unit's road once for the scene and halving it, BlackICE's battle of 1,000 engagements 6 ms where 189; the Wiki
  window's place kept only from a drag let go of, never on a minimised or degenerate screen, and the window and its
  page always ended though a drawing throws (`CWikiWindowKeeper`); and Game Options' Apply laying its rows over the
  settings file as it stands, so that what the Wiki wrote while the options stood open is kept; the lists of two's
  battles sortable again with their total row; an old `wiki://siege/N` read as a redirect to its pocket, its Talk note
  moved to the pocket's as a save is read; a note's map in the old roles or political mode drawn in the mixed; a tree
  keeping the boxes opened or shut as chosen, not as flips against a default that moves; a war's end put to an event
  only by the option it ran; and the button's face sorted in buffers made once, its images let go - `wiki.md`,
  sections 1, 3, 4, 5, 5a, 7 and 8; `savegame.md`, section 27; `gameoptions.md`, section 5; `savecheck.md`;
  `performance.md`, section 2
- The Wiki's countries that came and went: a country's page telling, from the record's changes of owner,
  how it came into being in play and any time it lost all its land and came back - by how, from or to whom, and the
  event or decision that did it where the record tells which (`CWikiCountryLand`; the finder `CWikiScriptCause`,
  shared with a war's end) - in its lead, its history and its infobox ("Formed", "Restored", a fate not by annexation),
  and an annexation naming its script: BlackICE's 1952 Syria "held no land as the game began, and came into being on 3
  March 1946, when it was released from France by the event Syria Gains Independence", where it had read as a country
  always there; the base game's Estonia "annexed by the Soviet Union through the event Ultimatum - Estonia Accepts
  Annexation", its land gone earlier that day by its own. Nothing added to the record - `wiki.md`, section 4
- ~~The Wiki's open tabs in an enhanced save: each tab's address, title and scroll and the one in front in a
  block `openhoi_wiki_tabs`, opened again on the save's load~~ - taken out the same day on the maintainer's word, the
  tabs kept nowhere and lost when the game closes, as before; the About page's *How to use the Wiki* saying "Tabs are not
  saved with the game." The window's own settings in `openhoi_settings.txt` - its look, text size, explanations and
  place - stay - `wiki.md`, section 5; `savegame.md`, section 29
- A Chinese translation in the Dear ImGui windows, on the project's issue 10 - the Wiki, a mod's pages, the
  AI debugger and a map video's titles: a text read as GBK once, before it is laid out - the Wiki handed the reading
  for its words, its search's names and every page it finishes, each text of the page's model found by reflection and
  what a text names left as held; the search folding a name read, so Chinese typed finds it; Chinese lines broken
  between characters in the Wiki's runs, preview and dates. The characters drawn into the windows' atlas by the
  engine's own text server at 400 and 700, through two hooks added to the plugin, only those the windows were handed,
  the atlas made again after the frame a new one turns up. A mod's own Lua is UTF-8, as below. With it, every
  Chinese character not bold drawn at 400, where the typeface's own weight, its thinnest, had been drawn since issue 8.
  Checked with a test mod and against `main` in a Western game, the same to the pixel inside the window. And a mod's
  own Lua under `script/openhoi/` read as UTF-8 and made the game's character set as it is read, unless its own
  `common/openhoi_enhanced.txt` says `lua_encoding = "game"` - each mod's files by its own file, with `without` taken
  from the frontmost file that says it so that a submod's file of its encoding alone leaves BlackICE's fixes standing;
  the reporter's own UTF-8 article drawn in Chinese over BlackICE 16.0 RC5 - `interface.md`, section 6, *Text of another
  character set*; `enhanced.md`, *The shape*; `wiki.md`, section 6.7; `modwindows.md`, section 1
- The launcher's box to play on its own engine whatever the mods name: remembered in `launcher.txt`, two
  mods naming different engines playable together on it, the line beside Play saying which engine it stands in for -
  `launcher.md`, sections 4 and 6
- The launcher's list of graphics drivers - Direct3D 12, Vulkan, Direct3D 11 and OpenGL - for a player whose Intel
  graphics lost the device as a game loaded: remembered in `launcher.txt`, sent as Godot's own switches, so that engines
  given out before it take them too - `launcher.md`, sections 5 and 6
- The wars the record found over: a war with a side empty and no end told as the record begins or goes on
  from a save - every war ended before a save with no record's block, a bookmark's emptied at entry - written ended,
  how `BeforeRecord`, at that hour, once; the countries a load's entry takes off their wars for owning no land told
  leaving at the load, and the war ends they make, the loader handing the record the sides just before
  (`CPlaythrough.KeepSidesAtEntry`), nothing saved and a second load telling nothing; such a war reading "Ended before
  the record began", or its start and "date not recorded", on its page, its squares, its map, its countries' tables and
  the main page, a page of its sides alone where it was over before the record, and no day's, year's or paper's news; and
  a paper's enemies only those owning land at the hour, as the country's lead counts them - looked for after the
  maintainer saw Spain shown at war, its civil war long over; reproduced on the two reference saves with their record
  stripped - `playthrough.md`, section 2; `wiki.md`, section 4
- The Wiki's men rounded once: every figure of men lost the record's strength summed exact and made men
  once, where each `battle_unit` row was rounded down first - a country's casualties by war, a war's casualties, the
  enemies table, the record book's country figures, a versus page's total, a battle's camps, grade, order of battle and
  box score, a campaign's, the day's, year's and paper's figures, the list of countries by men lost; BlackICE's 1952
  USA 7,119,376 men in the War of German Aggression, where 7,113,984 - `wiki.md`, section 4; `savecheck.md`
- A country's casualties by war whole: a war whose battles all went to an earlier war a dash in each figure
  and the war page's note behind a [?], where a row of noughts read as nothing lost - BlackICE's 1952 USA's War of
  Italian Aggression; and its losses in battles of wars it was never in, "Beside others in …", and of none, "Outside
  any war", rows of their own, so that the total and the lead are all it lost - the USA 7,119,658 men, 406 warships and
  313,678 air strength (`CWikiRecord.LossesInOtherWars`) - `wiki.md`, section 4; `savecheck.md`
- The Wiki's maps across the Pacific: a unit's, a commander's, a country's and a province's map framed the
  short way round the cylinder the map is (`CWikiMapSeam`) - the provinces' box across the seam where their widest gap
  is wider than the seam's, and a view narrower than the map left about its land, running past the edge, rather than
  pushed inside it; its places at the copies nearest it, and a road's step across the seam opposite the view two
  pieces off its edges. BlackICE's 1952 Philippine Division framed over Manila, Hawaii, Panama and the east coast,
  where its infobox and slider had shown the Atlantic to India; a war's map kept inside the edges for its video -
  `wiki.md`, section 5a
- A battle's commanders the most involved: each camp's leaders by the stints their units fought over all
  its engagements, by `battle_unit`'s leader, equals by the engagements the game named each in - where they were the
  side's leaders the game named as each engagement ended, none for a side that had fallen back before
  (`CWikiBattleCommanders`); the same for the background's opening commander, the head-to-head and *See also*, a
  campaign's commanders and a paper's; a commander's page counting a battle still being fought in which the game names
  him - BlackICE's 1952 Fifth Defence of Gioia Tauro "–" for the Axis, now Fehn G., Krause and Reischle; 19,234 camps
  of that save and 1,693 of the base game's 1942 named where none was - `wiki.md`, sections 2 and 4; `savecheck.md`
- A war's casualties by month: in its statistics, a line a side, a point a month of the men it lost in the
  war's land battles, counted as the infobox and the casualties table count them (`CWikiRecord.WarLossesByMonth`, of
  which `WarLossesBySide` is now the sum), each month the running total made men less the month before's so that the
  months add up to the totals to the man; each line's worst month and its last labelled with the exact figure where
  there is room (`CWikiChart.Labelled`), every month's figure and running total on hover (`CWikiWarLossChart`). Every
  war with a chart on BlackICE's 1952 save and the base game's 1942 summed to its infobox's men; war 5's page as fast
  as before - `wiki.md`, sections 4 and 5b; `savecheck.md`
- A war's casualties to date: right after the casualties by month, a chart of its own on the same lines and
  months, each point the side's exact strength lost so far made men once, so that the last is the page's total to the
  man; each line's last point labelled with its figure, a highest held to the end labelled once, at the last
  (`CWikiWarLossChart.ToDate`, `CWikiChart.Labelled`). Every war of BlackICE's 1952 save with a chart ended on its
  infobox's two figures, war 5 28,341,818 | 15,562,255 - `wiki.md`, sections 4 and 5b; `savecheck.md`
- Campaigns by place: a war's land battles in the order they began, each joining the campaign of the nearest
  battle on the same land - its province's owner as the war began and its continent - within 600 km and fought in the
  last 60 days, a campaign closed a year after it opened or once its land's country surrendered, a battle near none
  joining one of its land opened in the last 14 days within 1,200 km (`CWikiCampaignGrouping`, the battles kept in
  squares of the map); a civil war's lands one where both capitals hold the same of its leaders' cores; named "Invasion
  of X", "X campaign", "Federated Malaya campaign" or "British campaign in Asia", two of one name told apart by years,
  then the region and the province (`CWikiCampaignName`); each side the war's, led by its country in most of the
  campaign's battles. A campaign's page gives its location and an invasion's surrender; a war's page and box list its
  campaigns a continent at a time; an encirclement's campaign is the one of its area; a campaign's old id opens the
  campaign holding its battle now, else its war, and its notes move there once (`CWikiFormerCampaigns`). The grouping is
  the same on the record cut at any hour, and the war's campaigns as quick as before: BlackICE's 1952 save 132
  campaigns where there were 120, the Italian campaign of 1942-1949 now Italy's one a year beside France's, Belgium's
  and the Netherlands', the Soviet front one a year - `wiki.md`, sections 2, 3, 4 and 8; `savecheck.md`
- A campaign's strength row as a battle's: "Strength", each side's men at the start and, where larger, its
  own most with its own date (`CWikiBattlePage.Strength`), where one date for both had read 0 men for a side gone by
  then - BlackICE's Invasion of Italy "528,224 men at the start, 582,835 men at most (1 Jan 1950) | 1,778,810 men at
  the start, 2,665,263 men at most (1 Jul 1950)"; its map still drawn at both sides' most - `wiki.md`, section 4;
  `savecheck.md`
- A campaign's Result (`CWikiCampaignResult`): an invasion the other side's victory, "Victory for the Axis;
  Poland surrendered"; one still fought "Ongoing"; else by the ground its battles were fought over, held by each side
  the hour before it opened and two days after its last battle (no later than the war's last hour) - a side that took
  more than the other by a quarter of those provinces and by two at least won, "German victory", else "Inconclusive",
  the figures behind a "[?]"; no row for a campaign opened within 60 days of a record begun at a load. The war's "Won"
  column stays each side's battles won. Every campaign of both saves listed with its result - `wiki.md`, section 4;
  `savecheck.md`
- Campaigns at sea (`CWikiSeaCampaignGrouping`, `CWikiSeaCampaignName`, `CWikiSeaCampaignPage`,
  `CWikiSeaCampaignMap`): a war's naval battles and air attacks on shipping, after its land battles are grouped and
  without changing them, join a campaign on land whose battle in a province their zone touches was fought in the last
  60 days, still open, of ten battles on land by then and amphibious - its first battle on an island of fewer than 40
  provinces, or a landing on its own land within 600 km of its battles; the rest chain into campaigns at sea within
  800 km and 60 days, a year at most, listed at ten battles or a quarter of the war's and three; convoy raids counted in
  the nearest, never grouping one. Named after a sea region of 5,000 km at most, else the coast by its owners as the war
  began ("off France and the United Kingdom", "off British Asia"), else the zone, two alike by years then zone; judged by
  the warships sunk, a quarter's margin and two, convoy ships told and deciding nothing. A battle at sea's "Part of" names
  its campaign; a campaign on land counts its battles at sea apart, lists them, adds the warships sunk to its losses and
  splits its box into "Land" and "Naval"; a campaign at sea's page has its sea, result, battles, raids, admirals and
  losses with no strength row, and a map of the zones fought in with its battles marked; a war's page and box list them
  under "At sea". The listing of every campaign on land on both saves is the same line for line; BlackICE's 1952 save
  222 battles at sea in 16 campaigns on land - the Invasion of Greece 26 - and 69 campaigns at sea - `wiki.md`,
  sections 2, 4 and 5a; `savecheck.md`
- Battles' titles as an encyclopedia's (`CWikiBattleTitles`, `EWikiBattleForm`): three forms more, each a
  fact of the record - "Landing at X" (a fleet put troops of either camp ashore on enemy ground in the first three
  days), "Capture of X" (the attackers took a town), "Action off X" (a fight at sea of one engagement within a day, no
  capital ship sunk, eight ships or fewer) - after Liberation, Fall, Siege and Defence; no evocative name, no "Action
  at". A form judged as the battle stood once over, capitals as they were, so a past day's page gives its title then.
  Battles of one name at a place told apart as MOS:MIL tells them: by year, numbered only within one, by month in a
  year of more than nine; a Fall, a Liberation, a Capture, a Landing or an Action by year, month or day, never numbered.
  Every earlier title a former name that redirects and search reach; a bare name the battles share ("Battle of
  Makale") a disambiguation page; categories of landings, captures and naval actions. Air battles over a sea take
  "the", and a numbered title starts with a capital. On BlackICE's 1952 save 47,230 of 53,966 titles changed, no
  ordinal past the Ninth where 16,844 were the tenth or later; 179 Captures, 24 Landings, 422 Actions - `wiki.md`,
  sections 2, 3 and 4; `savecheck.md`
- A campaign's sides by faction, its losses' band and its divisions lost at sea (`CWikiCampaignSides`,
  `CWikiLossesHeading`, `CWikiCampaignResult.LostAtSea`): a campaign's page and map, on land and at sea, name a side as
  its Result names the winner - "the Axis' side", "Axis", "Battle won by the Axis" - where they named it by its leader,
  "Battle won by Italy's side" beside "Victory for the Axis"; the band over an infobox's losses, a campaign's, a battle's
  and a war's, reads "Casualties" for men alone, "Losses" for ships or air strength alone, "Casualties and losses" for
  both; a campaign counts the divisions lost at sea in its battles, exactly by their engagements, no men given for them;
  a campaign at sea's map is captioned "Map of the naval encounters, as of 1 Jun 1942" - `wiki.md`, sections 4 and 5a;
  `savecheck.md`
- A battle at sea's ships (`CPlaythroughShipDamage`, `battle_ship`; `CWikiBattleShips`,
  `CWikiNavalOrderOfBattle`): the record keeps each ship of a battle at sea - its fleet, owner and side, its strength and
  organisation as first settled and after its last settling, what the battle took off it, and its fate (sunk, gone
  with its fleet before the end, there at the end, or gone from its fleet afloat) - read as each round settles every
  ship, written as its fleet leaves or the battle ends, kept over a save while the battle is fought (`ships_kept`,
  `open_battle_ships`; a battle a save from before had open keeps none, `partial_ships`). The battle's page lists each
  fleet's ships below it in the opposing forces, and its order of battle is a ship a row, as an encyclopedia's naval
  battle: type, fleet, strength and organisation lost, and "Sunk by Nashi", "Damaged; retreated", "Undamaged; held the
  field". A battle recorded before lists its ships from its fleets as they fought, sunk and hit as the record says, and
  "Not recorded" for the figures. 13.4 bytes a row in the save: 454 rows, 6,084 bytes, in three months of the base
  game's 1942; BlackICE's game to 1952, 25,725 ships in its battles at sea, would hold some 350 kB of its 245 MB save -
  `playthrough.md`, sections 2, 3,
  5 and 8; `savegame.md`, section 26; `wiki.md`, section 4; `savecheck.md`, `wiki ... ships` and `reload ... midsea`
- A map video's shading and what is drawn over the land (`CWikiVideoPlan.Shading`, `Overlay`,
  `EWikiVideoOverlay`, `CWikiWarVideo.Legend`, `CounterSize`): the dialog's *Shading* - the Wiki's three map modes,
  *Factions* first chosen - and *Over the land* - *Numbers*, *Counters* or *Nothing* - kept for the session; the
  switch's `--video-shading=` and `--video-overlay=`, a command's `shading=` and `overlay=`, the tool's `shading=` and
  `overlay=`. The frames, the wash and the legend follow the shading - the political and the mixed with no legend, the
  mixed fading a side's land less than a neutral's; the counters one a side's divisions in a province, in its side's or
  its owner's colour, sized by fives. The defaults are the video as it was, to the byte on BlackICE's 1952 save -
  `video.md`, sections 1, 4, 6, 7 and 8; `wiki.md`, section 5; `savecheck.md`, `video`
- A land unit setting out (`unit_set_out`; `CPlaythrough`, `CPlaythroughOpenHour.Headings`): the record
  keeps the hour a land unit's heading - its path's first province, 0 for none - changes in an hour it arrived nowhere:
  set out, turned or stopped; an arrival stays `unit_moved`'s alone, and a march going straight on from it is no row.
  So a map video can move a division's counter over the hours it marched, where `unit_moved` gave only the hour it
  arrived; a record from before has none. The open hour keeps each heading a command changed since the last look in a
  list of its own (`headings`), the `units` entries' six words left as older engines read them; a save without it takes
  the loaded game's paths. Some 8% of `unit_moved`'s rows: 4,615 against 56,509 in the base game's last four months of
  1939, 22 kB - `playthrough.md`, sections 2, 3, 5 and 8; `savecheck.md`, `reload` and the record's checks
- A map video that looks like the game's map (`CMapMirror.AlwaysNear`, `CWikiVideoChains`,
  `CWikiVideoCounters`, `CWikiMapOverlay.Bold`): the film drawn through the surface's near look at any height - terrain
  under the shading's colours as the political map tints them, the near sea, the beaches, the land borders - and drawn
  at twice its size where a map pixel is under 2.5 of the picture's; the wash gone; the front a smooth curve through the
  raster's edges; the counters 26 to 20 pixels of 1080 by the view, bold, a side's stacks that would cover each other
  one. The default look changed on purpose - `video.md`, sections 4, 6 and 7; `mapdraw.md`, section 7
- A map video's frames a second, apart from its days a second (`CWikiVideoTiming`,
  `CWikiVideoPlan.FramesPerSecond`, `CWikiWarVideo.DaysPerSecond`, `CWikiVideoLabels.Glide`): a frame is `24 × days /
  frames` hours of the war, showing the last hour of its share - 6.4 hours at the 8 days and 30 frames a second the
  dialog starts on; the caption's wait ten days of the war in frames, the labels' glide so far a day however many
  frames; the dialog's *Frames a second* (1 to 60, to 120 typed, kept for the session), the length in frames and a
  warning under a WebM's estimate past 500 MB; the switch's `--video-speed=` and `--video-fps=`, a command's `fps=`, the
  tool's `speed=` and `fps=`. As many frames as days is a frame a day, to the byte on BlackICE's 1952 save -
  `video.md`, sections 1, 4, 5, 7 and 8; `wiki.md`, section 5; `savecheck.md`, `video`
- A map video's counters that move (`CWikiVideoMotion`, `CWikiVideoLeg`, `EWikiVideoLeg`,
  `CWikiVideoTiming.ExactMoment`, `CWikiMapMarker.Between`): each division's legs worked out once a film, set out as
  `unit_set_out` has it, straight on from an arrival, or estimated 96 hours at most before the arrival; a counter glides
  eased between the provinces' unit points at the frame's exact moment, not eased through a province a march goes on
  through; divisions on one leg one counter; a hop between provinces that do not touch glided over two hours, a farther
  move jumped, a division at sea not drawn; the counters on their way merged with the stacks as the stacks are. The
  tool tells the legs and the counters' steps from frame to frame - `video.md`, sections 4 and 7; `savecheck.md`, `video`
- A map video's borders that move (`CWikiVideoSweeps`, `CWikiVideoSweepField`, `CWikiVideoSweepLines`,
  `CWikiVideoSweepPicture`, `WikiVideoSweep.gdshader`): every change of hands of land in view a sweep - the taker's
  colour crossing the province from the provinces its divisions came from, over the hours they marched in, each
  taker's leg set out as its counter's (`CWikiVideoMotion`), or a region handed over swept from the taker's land after
  it - with no fade: the map's surface drawn twice, the takers' laid over the holders' where each sweep's level reaches
  its field, antialiased over a pixel; the front cut where the moving edge meets it and drawn along that edge, smooth;
  every front's chains relaxed before their corners are cut (`CWikiVideoChains.Relaxations`); the two views each with
  corners of their own (`CMapSurface.Mirror`'s `ownCorners`); the tool's `sweeps=1` - `video.md`, sections 4 and 7;
  `mapdraw.md`, section 7; `savecheck.md`, `video`
- A map video's armies' men lettered onto their land (`EWikiVideoOverlay.CountersAndNumbers`,
  `CWikiWarVideo.Letters`, `CWikiVideoLetters`, `CWikiVideoLetterGrid`, `CWikiVideoLetterShape`,
  `CWikiVideoLetterFitter`, `CWikiVideoLetterInk`): *Counters and numbers* over the land - the counters, and under them
  and under the front each army's men, rounded to three figures and held, printed into the land it holds as an atlas
  names a country: the side's own land nearest its front, cut into cells, the line laid as large as that land holds at
  the angle - level to 60 degrees either way - it holds largest, from 16 pixels of 1080 to 12% of the view; kept from
  frame to frame by the land it shares, gliding and fading; inked a darker shade of the land's colour, multiplied into it
  so the terrain shows through; straight now, placed letter by letter for a curve later. The switch's, a command's and
  the tool's `counters-and-numbers` - `video.md`, sections 1, 4, 6, 7 and 8; `wiki.md`, section 5; `savecheck.md`, `video`
- An order of battle filtered (`CWikiOobFilter`, a page's filter bar `CWikiFilterBar`, `CWikiQuery`): by
  kind, status - in service, or gone and how - type of brigade, ship or group, the headquarters a unit is or was under
  and words of its or its commander's name, combined, over the units now, the history and the chart of where its
  divisions went; each choice counted with the others, "176 of 2,698 units in service and 9 of 5,113 gone shown"
  (BlackICE's 1952 USA, its armour), "Reset filters"; the
  filters the address's query (`wiki://oob/GER?kind=land&status=destroyed`), so Back, links and the tool carry them -
  `wiki.md`, sections 3, 4 and 5; `savecheck.md`, `wiki`
- A battle's map from the sea (`CWikiBattleMap`, `CWikiMapOffshore`): attackers aboard their fleet in a
  sea zone beside the province - a landing's attack - drawn off the coast with an arrow ashore; attackers standing in
  the province beside its defenders, with an arrow from where they set out where they were landed or dropped there; on
  BlackICE's 1960 save the land battles with no arrow 834 of 35,527 before, 646 after - `wiki.md`, section 5a,
  *Battle*; `savecheck.md`, `wiki ... arrows`
- Compressed saves (`CSaveArchive`, `CCompressSavesRow`, `CEnhancedSettings.CompressSaves`): a save, an
  autosave and the extra autosaves written as a zip archive of one entry, the save's text, deflated at .NET's `Optimal`
  level, where `compress_saves` in `openhoi_settings.txt` is on - with no key, in an enhanced game alone (the user's
  word; built on by default in any game); every reader of a save -
  the load, the lobby's list, a recording's place and start, the savegame tool - taking a file that begins `PK 03 04`
  through its entry and any other as text; the Game tab's box where a mod declares it, with its tooltip. BlackICE's
  1960 save 344 MB of text to 168, for 3 seconds more on the client's .NET 9 - `savegame.md`, section 30; `gameoptions.md`, sections 3 and 5;
  `docs/compatibility.md`, entry 49; `savecheck.md`, `compress`
- The text format read as it streams (`ClausewitzTokenizer`, `ClausewitzParser`, `CSaveArchive.Parse`):
  a token at a time from a file or a compressed save's entry, through a buffer, with no whole text and no list of
  tokens. A block's entries are listed when it closes. A scalar has no list. Short words are shared, and long bare
  words - the base64 - are kept as bytes and decoded from them (`CSaveStatistics.Bytes(ClausewitzNode)`). BlackICE's
  1960 save: the tree 1,649 MB to 866, the parse's peak RSS 3.8 GB to 1.1 and its allocation 4.6 GB to 1.2; the
  install's files parsed in half the time. The loader lets go of each top-level entry once read, and the whole load's
  peak RSS is 8.6 GB to 6.7. Every tree and report the same as the reader before it, which the tests
  keep as their reference - `clausewitz.md`, section 1; `performance.md`, section 10
- The playthrough record checked table by table (`CPlaythroughTableCompare`, `PlaythroughRoundTripTests`):
  the savegame tool's `playthrough` tells each table that is not written again word for word as the same row for row
  - an older save's years of fewer columns written of all - as its rows kept and more told at the load's hour, or as
  different, and the open part's keys gained or different. Its "DIFFERENT" on `decision` was an older save's two
  columns written of three: the base game's 1942 and BlackICE's 1952 saves are from before its `by`, which stays 0, not
  known - nothing in a save says who took a decision. Every table of those two and the 1960 save comes back row for
  row, and each save written once comes back word for word - `playthrough.md`, sections 5 and 8; `savecheck.md`,
  `playthrough`
- The Wiki gives back its memory while its window is shut (`CWiki.LetGo`, `CWiki.LetGoPast`,
  `CWiki.Outgrown`, `CWikiWindow.LetGoAsShut`, `CWikiWindow.KeepWhileShut`): as it is shut, the pages kept but each
  tab's own and the past days' records; the record's indexes as soon as the record has grown, or after two minutes
  shut. On BlackICE's 1960 save, in the client, some 1 GB of managed memory given back; the search's index's names
  folded without a string a character, 637 MB allocated to 376. `--wikitry=` `mem` and `shut:30`. Every page the same -
  `wiki.md`, section 5, *What the window holds while it is shut*; `performance.md`, section 20
- The playthrough record's memory (`CPlaythroughBlockBuffer`, `CPlaythroughIndex`, `CPlaythroughColumn`,
  `CPlaythroughStore`, `CPlaythroughFileStore`, `CPlaythroughStoreFolder`): a save's record read in one pass straight
  into its columns; each index four packed columns where it was a list a value; and the columns and indexes in
  chunks of 16,384 rows, kept in the client in a file of each game's own in the user's cache folder, mapped, made at
  the record's first row and gone with the game - the tests and the tool keep them in memory, `OPENHOI3_RECORD`
  chooses. BlackICE's 1960 save: the record read in 2.6 s where it took 9.7, allocating 177 MB where it took 14.7 GB;
  the whole load's peak RSS 7.2 GB to 4.2, the managed heap after it 3.2 GB to 1.4, the record's 1.6 GB in the file.
  Every row, every index's answer, every page of the Wiki and every save written the same, the hash the same -
  `playthrough.md`, sections 4.1 to 4.3 and 8; `performance.md`, section 11
- The memory a load leaves given back (`CMemoryReturn`): one aggressive collection, the large objects
  compacted with it, behind the loading screen once a game is made or loaded, before its hours begin, and again on the
  way back to the menu. BlackICE's 1960 save in the client: the process's own memory as the game comes up 3.8 GB to
  2.5, and over a minute at the top speed at most 4.5 GB to 3.8, for a second more under the loading screen. The game
  left is no longer kept alive at the menu by the music's question of who plays (`CMusic.LeaveGame`): the base game's
  heap there 765 MB to 337. The savegame tool gives back after the load in `headless` and `profile`. Midnight hashes
  the same in the client and the tool - `performance.md`, section 12
- One game held at a time through a load (`Main.BeginRecording`, `Main.LoadNetGame`, `CMapSurface.LetGo`,
  `CMusic.LoadingInPlace`, `CFrontEndContent.TakeWorld`): a game recorded beside its saves lets go of the game Play
  made, and of the front end, before it is loaded again; a map view freed lets go of the surface that outlives it,
  which kept its game; the session takes its question off the interface as it leaves, which kept the game left alive
  at the menu; a playback crossing a load or seeking holds nothing of the old game but its notes, and the music picks
  in the game loaded. BlackICE's 1960 save in the client: `--load` with `--recordreplay` peaked at 10.0 GB, 7.8 now;
  the lobby's load, Play recorded, resign and the same again 13.5 GB to 8.9; a playback across a load 8.7 GB to 8.1,
  its heap after the crossing 3.4 GB to 2.0. The recording made the same byte for byte, the hash the same -
  `performance.md`, section 13; `replay.md`, section 10.2
- A paused frame on a long game (`CGuiTextBox`, `CGuiButton.FollowVisibility`, `CGuiScrollbar`,
  `CSession.Leaders`, `CBuildingIcons.At`, `CUnitCounters.StackAt`, `CProvinceNames.SetView`, `CDiplomacyView`,
  `CProductionView`, `CDecisionEntry`, `CFactionBox`; `Debug/CFrameLog`, `CFrameSections`, `CThreadClock`): the
  interface's elements are called each frame only where a frame has something for them to do - an edit box, a button
  with state sounds or its own tooltip box while shown, a scrollbar held - where the engine called all of them, 4,951
  nodes with a country screen up; what is the game's alone is worked out again only where a command has run since
  (`CSimulation.Executed`) - the leaders' figure, the country screens' lists and lines; the pointer's tests walk plain
  figures; the province names are drawn again only where the drawing would differ. `--perf=` with a click script's
  `perf:name` phases measures it. BlackICE's 1960 save, paused, the main thread's work a frame: the map 3.6 ms to 2.5,
  the pointer over it 5.2 to 3.9, panning close in 5.5 to 3.1, the production screen 13.8 to 4.2, the diplomacy
  screen 15.5 to 4.4; allocated 340 to 1,000 KB a frame to 8 to 56. Every picture and the midnight hashes the same -
  `performance.md`, section 14
- Work kept in the hour's passes (`CUnitAiPassKept`, `CNavalBaseLists`, `CCountryLists.AnyEnemy` and
  `HasEnemy`, `CGameState.BuildingRoles`, `CGameState.CheckKept`; `CExile.HandLand` in `CProvinceHands.Batch`): what a
  country's unit-AI pass asks again and again of its own country and cannot change - the lift of its transports, whether
  another is a war candidate or a front-worthy enemy, a unit's figures on a ground - worked out once for the pass and
  dropped at its end; every country's naval bases made at once from the provinces with a base built, kept until a
  province changes hands, a building is set or a save loads; an exile's land handed over as one run; enemies asked of
  the wars with no list made; a building found by its role once a game. Every way each can go stale listed in its spec;
  `headless ... checkkept` works each out again at every ask and throws where they part. BlackICE's 1960 save, headless:
  12.5 s a game day to 8.6, the unit AI 126 ms an hour to 41, the movement 92 to 67, the exile's hour 5.2 s to 1.3. The
  midnight hashes the same on the base game's 1942 save, BlackICE's 1952 and 1960 saves, a recording played back the
  same - `performance.md`, section 15; `agents.md`, section 12; `fleetsandair.md`, section 2.1
- The Wiki's indexes grown with the record (`CWikiRecord.GrowFrom`, `CWikiBattleGrowth`,
  `CWikiBattleTitles.Grown`, `CWikiRecordBook.Grown`, `CWikiStoryFacts.Grown`, `CWikiStoryGrowth`, `CWikiUnusual`): a
  record read again after the record grew takes over the indexes of the one before and grows them where what they then
  hold is what they would hold read whole - the units' and brigades' names and kinds, the changes of hands, the roads,
  the provinces taken, by the rows added; the battles from the first engagement still being fought on, their titles
  place by place, the strength lost, the record book battle by battle, the stories' facts, four patterns and the
  unusual battles subject by subject, the campaigns of wars settled, the search's foldings - and makes the rest again;
  read whole wherever a new row or the game could change what is kept. The window keeps the indexes while it is shut
  (the two minutes' letting go of the same day withdrawn). BlackICE's 1960 save, headless: the first page after the
  clock ran an hour, a day or a month 4.4 to 4.8 s to 1.1 to 1.4, the warming after it 0.85 s to 0.29 to 0.36; grown on
  the hours instead it would cost 0.5 s an hour, so it is not. Every page the same, text and saved HTML, and every
  index - `wiki.md`, section 5, *The indexes grown with the record*; `performance.md`, section 21
- The hour's other repeated work (`CProvinceMaking`, `CLentUnits`, `CSupplyScratch`, `CSupplyArea.Number`,
  `CHandChanges.BuiltCountOf`, `BlockadeCount`): a province made alone keeps what its making worked out - joined to
  the capital, an open port in its area - for the next, while nothing those come from has moved; the officers' count
  walks the lent units once a pass; the supply network made with less work and the same result. BlackICE's 1960 save:
  `omg_extra_infra_recalc`, the decision that held a frame for a second at speed 3, 966 ms to 92; the officers 23.9 ms
  an hour to 3.0; the peace's midnight's provinces' day 3.7 s to 2.7; a making of the network on the base game's 1942
  save 5.6 ms to 4.0. `checkkept` covers all three. Midnight hashes and replays the same - `modifiers.md`, section 3;
  `organisation.md`, section 1; `supply.md`, section 2; `performance.md`, section 16
- The orders an hour posts drained beside the frame (`CSimulation.BeginDraining`, `IsDraining`,
  `OrdersHaveCome`, `CReplay.HasOrdersNext`, `CNetClient.StartHours`; `Debug/CFrameLog`): below the top speed, where
  no hour is due and anything is queued - the last hour's orders of the AI's, a player's - the queue is drained on the
  worker as an hour is, the game held for it until it is collected, where it was drained on the frame's thread after
  the frame was drawn; the same drain at the same place in the order and turn, recorded the same; a client runs what
  came between hours on the worker too. BlackICE's 1960 save at speed 3: the drain's main-thread time 1,616 ms in
  240 s to 7, frames over 50 ms 119 to 68, those with no hour 74 to 10; at speed 2 two frames held a second each by
  an AI decision's drain, 1,016 and 1,058 ms, now run on the worker with the worst frame a full collection's 602 ms,
  and frames over 50 ms 112 to 35. The midnight hashes the same on the 1960 save at speeds 3 and 2 and on the 1942
  save, recordings made before and after played back the same - `tick.md`, section 2; `performance.md`, section 17
- The frame after an hour, and the freezes of a full collection (`CMapSurface.SetColours`,
  `CProvinceTexels`, `CMapView.PutColour`, `CCountryMapNames.PieceOf`, `CBorderCorners.ActiveCorners`,
  `CSimulation.AfterHoursBeside`, `CMapUnitsRead`, `CGcSettings`): the map's recolouring keeps its buffers and writes a
  texture again only where a province's colour or fog changed; the counters, the map's buildings and the capitals are
  read on the hours' own thread after the hours and taken by the frame where nothing has run since; the collector's
  large-object threshold is 2 MB in an export's configuration and by `DOTNET_GCLOHThreshold` under the editor's binary;
  `--stillwater` holds the water's clock for pictures. BlackICE's 1960 save at the top speed for 240 s: frames held by
  a full collection 4 (547 to 584 ms) to none, the worst frame 584 ms to 196 (a day's), a frame that collects hours
  39.7 ms to 11.9 at the median, the frame's work after the hours 30.7 to 3.5, allocated on the frame's thread after
  them 17.8 MB to 142 KB. The midnight hashes and the pictures the same - `performance.md`, section 18
- The termination signal quits (`Main.AnswerTermination`): SIGTERM asks the main thread to quit as the
  window's close button does, and a second ends the program at once. Left to the .NET runtime, it had frozen the client
  for good - the runtime shut down and called `exit` on its own thread under the running engine - which is how a game of
  two hours on BlackICE's 1960 save was lost: sent the signal, closed, killed. So on `main` too; the window's close and
  the menu's Quit never hung - `ingamemenu.md`, section 7
- Many units selected without the lag (`CMultiUnitPanel`, `CUnitCounters`, `CHierarchyLayer`,
  `CSelection`): the multi-unit panel makes a row only while it is in view and writes its rows and buttons again only
  where a command has run or the selection changed; the selected units' ways have a drawer of their own, laid again only
  where the selection, the counters or the game changed and not as the map pans; the hierarchy's lines are worked out
  again only where a command has run; the selection keeps a set. BlackICE's 1960 save, paused, a box of 419 units: its
  frame 513 ms to 65, letting it go 127 to 29, a still frame 4.3 ms to 3.1, a frame panning 9.4 to 4.8 (1.7 MB
  allocated to 88 KB). The pictures and the midnight hashes the same - `performance.md`, section 19
- A map video's MP4 presets and its size estimated by the encoder (`EWikiVideoPreset`, `CWikiVideoPresets`,
  `CWikiVideoDiscord`, `CWikiVideoSampling`, `CMp4Frames`, `CWikiVideoEstimator`): *Quality* drawn at 3840 by 2160
  and packed at CRF 20, *Normal* the MP4 as before to the byte, *Low* CRF 26 `veryslow` at some 40% of it, and
  *Discord* under 20 MB - a bit rate from the length, smaller and fewer frames down a ladder, two passes, the file
  measured and packed again where over - offered where Low's estimate does not fit; the dialog's list, the switch's
  `--video-preset=`, a command's `preset=`. The estimate eight half-second windows drawn and packed with the chosen
  preset's settings, the clock held meanwhile, came out 5% to 9% under the films made; the WebM's and the pictures'
  estimates, far out, gone - `video.md`, sections 1, 7 and 8; `wiki.md`, section 5
- A desktop's title bar on the library's windows (`CImGuiWindowFrame`, `CWindowFrame`): the Wiki's, the mod
  window's and the AI debugger's without the collapse arrow, and left of the close box a button that leaves the bar
  alone and one that puts the window over the whole screen, a double click on the bar doing as that one does; one
  window over the screen at a time, the others in front of it, the map not scrolling under it; the place kept never the
  bar's or the screen's. Drawn and its buttons pressed in scripted runs, the real pointer to be tried by hand -
  `modwindows.md`, section 7, *The title bar*; `wiki.md`, section 5; `aidebug.md`, section 3
- Wiki intelligence, fog of war and information discovery (`EWikiIntelRule`, `CGamePlaySettings.WikiIntel`,
  `CProvinceIntel.SharesIntel`, `CWikiAccess`, `CWikiAccessKey`, `CWikiDiscoveriesPage`; `intel_month`): lobby game rule
  `wiki_intel` (`Open`, `FogOfWar`, `Discovery`), synced by `CLobbyOptions` and saved in `openhoi_statistics`
  (`wiki_intel=fow` / `discovery`, defaulting to `Open` on legacy saves). Full live access for self, allies/faction/
  puppets (`SharesIntel`), captured archives, observer mode, end-of-game screen (`CWiki.EndGame`), and `debug spy`
  (`State.SpyCheat`), with `debug fow` (`!State.FogOfWar`) lifting tactical province and unit spotting. Foreign
  countries in `Discovery` mode combine live `CEspionageEstimates` in the infobox with `CWikiAsOf` confirmed bodies
  lagged by `CCountryIntel.Factor` (`365` to `14` days) and monotonic monthly `intel_month` snapshots (excluded from
  the simulation hash/checksum), plus war-end and annexation declassification; OOB, unit, ship, province (`>= 6`
  buildings), battle, newspaper, search, list, template, `@AsOfDay`/`Compare` and export views filter through
  `CWikiAccess`, with `CWikiWindow` invalidating on `CWikiAccessKey`. Adds the `wiki://discoveries` briefing and Main
  Page "Recent intelligence" box with `CWikiComparePage` diff links - `wiki.md`, section 10; `playthrough.md`,
  sections 2 and 3
- The Wiki's intelligence rule made exact and cheap (`CWikiAccess.SpiedIc`, `KeyOf`, `Answers`, its
  constants; `CSaveTop.WikiIntelKey`): **a foreign figure is the espionage screen's or left out** - the IC, which the
  screen writes exact with one whole spy, and nothing else, the invented army, battle and loss estimates taken out; a
  war's side counted only where every country's records are held, never a part of its losses as the whole, merged into
  the page's own losses and `CWikiWarLossChart`. **One view shared** for a record and an hour by every page, keystroke
  and random article, `WasUnitFought` through `battle_unit`'s index; the window's key made from five figures as they
  move, nothing of the record or the world read for it, one key under the open rule. The rule a key of the save's top,
  `openhoi_wiki_intel`, an older save open; `intel_month` only the rows the Wiki can read; the end of the game's
  lifting put back as its screen is left. Typing "panzer division" in the 1952 save's search under discovery: 30 ms a
  keystroke to 5, as under the open rule (`savecheck.md`, `wiki`) - `wiki.md`, section 10; `savegame.md`, section 31;
  `playthrough.md`, section 3
- The rule on the Wiki's intelligence made reachable and its gates closed (`CWikiIntelRuleNames`,
  `CWikiVideoPlan.LastHourFor`, `HasDays`, `CWikiVideoExport.Until`, `CWikiTraitPage.HolderKnown`, `EarningKnown`):
  `--wiki-intel=` for the developer, and the lobby's `wiki_intel`, `wiki_intel_label` and `wiki_intel_help` written
  down for a mod, tried with `--click` as a submod over BlackICE beside BlackICE alone; a map video under a rule that
  restricts cut a year before the game's day in the dialog, a URL command and `--export-video` (a 1942 save as Germany
  under Discovery: "ends the film by 1 January 1941"), and not offered where that leaves nothing; every builder's
  `CWikiAccess` required, the whole record asked for by `CWikiAccess.Open`, and the callers that had forgotten it
  given the reader's; a trait's page, the index of traits, a trait's category and a commander's infobox, a campaign
  at sea's page and a sea zone's ships sunk filtered by the reader - `wiki.md`, section 10; `video.md`, section 8
- The rule on the Wiki's intelligence as dated revisions (`CWikiAccess.KnownDay`, `SeenDay`, `ShownDay`,
  `Visible`, `FirstHour`, `WorldDay`; `CWiki.MakeRestricted`; `CWikiRelink`; `CWikiDiscoveriesPage`): **a foreign page
  is the Wiki's own revision of it at the day the reader knows its countries to** - today less the lag its spies give,
  `round(14 + 351 × (1 − F)^1.6)` days, a year with none, never back from a month's - complete and exact for that day,
  and newer revisions released as the game goes on; the reader's own, its allies', an annexed country's, an ended war's
  and anything its side fought live; a page of several countries at the earliest of their days, a page about the world
  at the world's. The figure-by-figure rule taken out whole - the espionage screen's IC, the "last confirmed" figures,
  the "?" camps, the filtered war losses, the spotting, the traits by when earned, every builder's `CWikiAccess` - and
  the builders restored as they were before it. Every link, search result, category count, disambiguation and random
  article held to pages the reader may open; a comparison and a page's history to its day; a foreign order of battle,
  commanders and politicians not shown. The briefing rewritten: newer revisions with a comparison of the two, pages to
  read for the first time, records opened whole. Shown on the vanilla 1942 save as the United Kingdom and BlackICE's
  1952 save as Germany, under each rule, each page set beside its open revision line for line, the hash untouched; the
  open rule's pages the same as before the rule (`savecheck.md`, `wiki`) - `wiki.md`, section 10
- The Wiki's fog of war made one rule, on or off (`EWikiIntelRule` `Open` and `FogOfWar`,
  `CWikiIntelRuleNames`): it was meant so, never as three modes. On is what `Discovery` was - the lag of the reader's
  spies, a year with none, its side live - and the flat year of the old `FogOfWar` is gone with its branches and its
  checks. The lobby's `wiki_intel` a tick as `record_replay` is, its mode keys gone; the save's
  `openhoi_wiki_intel=yes`, none for off, the old `fow` and `discovery` read as on; `--wiki-intel=on` or `off` and the
  savegame tool's `intel=on` or `off`, the old names as on; between machines `0` or `1` - `wiki.md`, section 10;
  `savegame.md`, section 31; `multiplayer.md`
- The Wiki's main page made today under fog of war (`CWikiMainSight`; `CWikiAccess.PastAt`,
  `SeenDayOfUnit`, `SeenDayOfParties`; `CWikiRecord.DivisionKm(upto)`; the story boxes' sight): no longer the world's
  day, a year back wherever one country holds no spy, but **each item on it told as of the day its own page is seen at**
  - the reader's side's live, a foreign one as of its country's day, one of several countries at the earliest of theirs
  but live where the reader's side took part - from the record cut at that day, or left off where its subject was not
  held yet; the lead's counts of what may be opened; the great powers each with the date its figure was counted; a
  foreign story left off. With fog of war off the page byte for byte as before (both saves). Shown on the vanilla 1942
  save as the United Kingdom and BlackICE's 1952 save as Germany, each foreign entry's figures set beside its page of its
  day, the hash untouched; 4.8 to 5.0 s first in an hour on BlackICE, from 8.4 (`savecheck.md`, `wiki`) - `wiki.md`,
  section 10, *The main page*
- The Wiki's fog of war looked at daily, with each revision's source and the day it was collected
  (`CPlaythroughIntel`, `intel_change`; `CWikiAccess.KnownSource`, `Collected`, `SeenSource`; `EWikiIntelSource`;
  `CWiki.IntelHeader`): the record looks at what each country knows of each other at every day's turn and writes a row
  only where a pair's spies, factor or alliance changed, each holding to the next - spies placed and taken away within a
  month keep what they unlocked; `intel_month`, its monthly rows of the day before, passed over in a save. Each known day
  names the term that won - Espionage, Time, Diplomacy, or live by what opened its records - and the first day it was reached,
  worked out from the rows and the lag with nothing more kept. A foreign page's latest revision says "This is the latest
  revision available to our intelligence." and "Source: Espionage [collected: …]" in place of the past page's caveat;
  the briefing and its box name each entry's source and day collected, ordered and windowed by it, and leave diplomacy
  out - `wiki.md`, section 10; `playthrough.md`, section 3; `savecheck.md`, `wiki`
- The Wiki's fog of war names what opened a record and keeps time apart (`EWikiIntelSource.WarEnded`,
  `Annexation`, `Surrender`; `CWikiAccess.OpenedBy`; `CWikiDiscoveriesPage`): "Records opened" is now the cause the
  record tells - "War ended", "Annexation" or "Surrender", each its own word - in a page's source line and the briefing,
  a surrender listed only where it was to the reader's side. The briefing puts the countries known by time alone in a
  table of their own, "Released with time" - the country, the day known to, the day collected - and leaves the pages
  time released out of its new pages; the main page's box names no source and leaves time out, one item to a line,
  "Finland – Collected: 1 January 1942". Shown on the vanilla 1942 save as Germany and as the United Kingdom, the hash
  untouched - `wiki.md`, section 10
- The Wiki's briefing grouped by how things were obtained, and a page of several countries seen at its best-known one's
  day (`CWikiDiscoveriesPage`; `CWikiAccess.Of`, `OfEvery`, `Collected(address, day)`): three sections -
  "Pages fetched through espionage" (newer revisions with their comparisons and the pages new, no source column),
  "Fetched via other means" (a war ended, an annexation, a surrender, each named) and "Time passed by" - and a lead
  counting each. A battle, a war, a campaign, a pocket, a province or a story of several foreign countries is now seen
  at the latest of their days, live where one is live, its source and day collected the country's that gave it; the
  pages about the world and a comparison keep the earliest. Shown on the vanilla 1942 save as the United Kingdom and
  BlackICE's 1952 save as Germany - the Second Bombing of Tokyo at the United Kingdom's day, 16 July 1951, where it was
  Japan's 25 June - the main page and the list of countries as before, the hash untouched. BlackICE's `OMG`, a country
  for its scripts, holds an island and so stays listed (*Not established*) - `wiki.md`, section 10
- A country with no government out of the Wiki's lists of nations (`CWikiRanking.Ranked`, `NotListed`;
  `CWikiCountriesPage`, `CWikiDiscoveriesPage`, `CWikiAccess.World`): the rankings' rule - a country whose files declare
  no minister - asked the same way by the list of countries (with a note behind its "[?]", the rebels kept for their
  battles), the briefing's three sections and the main page's box, and the world's day, which such a country no longer
  holds back. Its own page stays, by its link; no tag is named. Shown on BlackICE's 1952 save as Germany - `OMG`
  ("BlackICE") gone from "Standing" and from "Time passed by", no other country gone - and on the vanilla 1942 save,
  where no country is gone; the hash untouched - `wiki.md`, sections 4 and 10
- The Wiki's fog of war after its review (`CWikiAsOf.HoldsLand`, `Ic`, `IcCounted`, `Skill`, `Rank`,
  `HasTrait`; `CWikiPaperPage.Known`; `CWikiMainSight.Tells`; `CWiki.PastRecord`'s world record; `CWikiRelink`): a page
  about the world made from the cut record gives every figure of its day - the list of countries' industry (its month's
  count, the column dated), alliance, overlord, capital and land, a category's, the traits', the neutrals', the
  production page's, an event's province owner - where it gave the game's of today under a dated header, and leaves
  out what the record cannot give; the reader's own paper prints each story at its own day or leaves it off; a story is
  told on the main page where one of its subjects is live; the world's cut record is kept apart from the three others, so
  that the search does not make it again after foreign pages; a list has the same two lines as any page and a revision
  header of its day; categories and revision steps relinked; the old modes' names and the `intel_month` skip gone.
  Shown on the vanilla 1942 save as the United Kingdom - Germany at 316 IC as of 1 January 1941 where the list gave
  today's 343, the paper without the German-Soviet battles - and on BlackICE's 1952 save, the search typed after five
  foreign pages 124 ms where it took 725; the hash untouched - `wiki.md`, section 10
- The lobby's Wiki behaviour, and fog of war on in a new game (`EWikiBehavior`, `CWikiBehavior`,
  `CLobbyOptionValues`, `CSaveTop.BeforeRead`, `CLobbyRulesText`'s `WikiBehavior` keys): one button of a mod's,
  `wiki_behavior`, of three values - Normal (the record kept, the fog on), No fog of war, Disabled (no record, no
  Wiki) - setting both rules, the `statistics` and `wiki_intel` ticks still read where a mod declares them. A new
  game's fog is on in every game, a faithful one having no Wiki to hide; the save says it both ways, and a save without
  the key, made before the rule, loads with it off. The lobby's line between machines made in the library and tested.
  BlackICE's row a patch for its maintainer (`blackice.md`, *Open*). The vanilla 1942 save written back with
  `openhoi_wiki_intel=no`; not tried in the window - `wiki.md`, section 10
- How a production line's cost and days were worked out, in its tooltip (`CProductionCostText`,
  `CBuildQueue.PriceUnit` and `PriceUpgradeOf`, `CBuildingLines.PriceOf`, `CBuildCosts.PracticalDiscount`): an enhanced
  game's, under the speed of every line in the queue, each by its own price - a unit's brigades with their own figures,
  every term of the bracket, the multipliers and the result for each brigade and the unit; a change of type's new and
  old brigade and what is taken off for the old; a building's figures and discount; a convoy's defines and technology -
  then the IC in all, and what a line priced on older figures still holds; twenty-three keys of the mod's, the heading's
  switching it on. The queue's own pricing gives the results, so they cannot part from the line's. Tested on the Graf
  Spee's 7.020 IC and 383 days, the cap, the least, the reserves, the speed and each other kind; seen with scripted
  hovers on BlackICE's Admiral Hipper, a convoy and industry in Eisenach - `productionscreen.md`, section 8
- A search in the leader window (`CLeaderSearch`, `CLeaderSelectionPanel`): an enhanced game's, two windows
  the mod declares put into the original's - a button that opens and shuts it, and ticks for names and traits over a
  box to type in; the list keeps the leaders whose name or a trait's name holds the text, capitals and accents aside, in
  the whole list's order. BlackICE's under the close button and over the trait filters, the auto-assign checkbox's
  picture for its ticks. A third tick lists the leaders deployed elsewhere, their unit and its province in two lines
  under the name (a third declared window, in every row), and lets one be chosen, which moves him (`CAssignLeaderCommand`
  with `onlyFree` off). Tested, and tried with `--click` on BlackICE - `leaders.md`, section 12
- A built-in element's raised border (`CBuiltInPainter`, `CBuiltInSprite.Raised`): `raised_border = yes` in a
  `built_in` block paints the original's leader trait filter's border - three pixels of shadow and a rim of four,
  read off its picture as shares of the fill - in place of the style's border and bevel; `:raised` at the end of the
  sprite's name. BlackICE's leader search stands on one - `builtin.md`, sections 2, 4 and 5
- Tables in a tooltip (`CTooltipTable`, `CTooltipTableText`, `CTooltipTableLayout`, `CBuiltInDraw`): an
  enhanced game's, asked for in place of columns of spaces - cells in columns, left or right, on bands of
  seven new built-in styles a mod may change, with a header, ordinary rows striped, groups across the table and totals,
  rules and a frame. A table travels inside the tooltip's text between control characters and is a line a row, so
  colour, trimming and scrolling are as before; the battle's figures and damage and the production cost block draw
  with it, and the spaces' `CTextTable` is gone. Tested on the encoding, the lines it is laid out as and the layout; seen
  with scripted hovers on BlackICE's Admiral Hipper and on the 80. Infanterie-Division in the Battle of Dno, 1943 -
  `builtin.md`, section 8
- Selection and words in an edit box (`CEditText`, `CGuiTextBox`), in every game, asked for: Shift
  with the arrows, Home and End selects, Ctrl makes the arrows a word's step, Ctrl and Backspace or Delete erases a word,
  a click places the caret, a drag or Shift and a click selects, a double click selects a word, Ctrl and A everything;
  typing, pasting, Backspace and Delete replace or erase what is selected, and Ctrl and C or X take it. Drawn as a blue
  band behind the shown line. `--click=` takes `csleft`, `cbs` and the like. Tested on each key and on the shown part;
  tried with `--click` in BlackICE's leader search - `interface.md`, section 8; `compatibility.md`, entry 51
- The event modifiers in the Strategic Effects window (`CEventEffectsText`, `CStrategicEffectsView`): an
  enhanced game's, asked for - two tabs the mod declares in the heading's place, the chosen one in its first
  frame, and a view of the country's event modifiers, soonest to run out first, each row's name and values with its
  expiry under the name in a second declared window, the date orange within a month and red within a week. BlackICE's
  on the battle plan window's tabs. Tested on the order, the date and the colours; seen with scripted clicks on
  BlackICE's 1943 Germany - `strategiceffects.md`, section 7. In both views the same day, asked after a screenshot:
  each row's values in a list of the original's kind the mod declares, a value a row, its scrollbar where they do not
  fit, and a word too wide for the name's column broken after an underscore (`CModifierCardText`, `CLongWordBreak`).
  Tested on the breaking and the lines; seen on `AI Zitadelle`'s eleven values scrolled - section 8
- A search in the Strategic Effects window (`CModifierSearch`, `CSearchMatch`, `CStrategicEffectsView`): an enhanced
  game's, asked for - a window the mod declares in the heading, right of the event tab, whose box narrows both views
  to the rows whose name or values hold what is typed, capitals, accents and colours aside; the text kept while the
  window is shut, the keyboard given back at a press elsewhere. The match is the leader search's, now one routine.
  Tested on the name, the values and the escapes; tried with `--click` on BlackICE's Germany in both views -
  `strategiceffects.md`, section 9
- Who is at war with whom kept as a table (`CWarPairs`, `CWarSide`, `CWarList`,
  `CGameState.WarSidesVersion`): every pair of countries' opposite sides and one side, and each country's being at
  war, worked out again at the first ask after a change to the wars or a side - which the wars' list and each side,
  types of their own, tell the game themselves - where every ask walked every war's two sides; a unit at war asked it
  of every unit in its province every hour. BlackICE's 1960 save: 5,178 ms a game day to 4,182, the ordinary hour's
  median 155 ms to 108, the movement 82 ms an hour to 37. `checkkept` sets it beside the walk; the hash the same -
  `war.md`, section 1; `performance.md`, section 22.1
- The battle look's tests that could not change its answer (`CCombats.CheckForCombat`, `Start`,
  `CUndeclaredWars`, `CAirIntercept.PickTarget`): a unit looks for an enemy standing where it would take its province
  only where the holder is the taker's enemy, as the capture's own first test asks; a battle's start remembers through
  one walk of a province's units whether the last country met is an enemy; the undeclared wars looked for with a loop,
  where a closure was made at every ask; an interceptor passes over a watched province with no foreign air unit before
  its tests. BlackICE's 1960 save on the table above: 3.9 to 4.2 s a game day to 3.75, the movement 36 ms an hour to
  19. `checkkept` asks the remembered answer again; the hash the same - `landcombat.md`, section 1; `aircombat.md`,
  section 5; `performance.md`, section 22.2
- Less made on the heap in the hours (`CUnitsHere`, `CGameState.BuildingsByKey`, `CCountry.UnitsInOrder`,
  `CTradeRoutes.RunCountry`, `CSupplyNetwork.AreaOfDelegate`): a province's units handed out by value, walked with no
  enumerator made; a building a condition names found by its key; a country's units in order made the size they were
  and sorted only where out of order; a country's trade gathering each pair's routes, not copying every route for
  every pair; the supply network's areas handed on as one delegate. BlackICE's 1960 save: 922 MB allocated a day to
  637, young collections 19 to 13, the tech minister 13.2 ms an hour to 6.0, 3.59 s a game day to 3.42; `profile`
  tells the collector's day. `checkkept` walks the buildings as well; the hash the same - `performance.md`, section 22.3
- The autosave made beside the frame (`CSession.BeginSaving`, `CSavesWriting`, `CSaveWriter.Make`,
  `CSaveArchive.Write(CSaveTextWriter, ...)`): the save's text made on the hours' worker in the hours' place, the game
  held for it while the frames are drawn, and its file written on a thread of its own while the game goes on - the
  menu's Save Game too; the writer's record blocks packed side by side, its figures and letters made with no strings
  between, the file written from the text's pieces. BlackICE's 1960 save in the window: a frame of 10.1 to 10.6 s an
  autosave to none over 100 ms, the game held 2.5 to 3.4 s; the midnight hashes and the autosaves' text the same as the
  build before - `performance.md`, section 23; `savegame.md`, section 11; `tick.md`, section 2
- `--hash`'s hash worked out after the hours (`CSession.DayHash`): on the hours' own thread after an hour
  that turned the day, where the frame's thread spent 160 to 200 ms on it in `Collect` - which was most of the "day-turn
  frame" measured before: 102.7 ms at the median to 8.4 on BlackICE's 1960 save, the same lines printed -
  `performance.md`, section 24
- The units' regains of organisation side by side (`COrganisation.RunHourly`, `RegainUnit`): each unit's
  regain reads its own brigades, its chain of command, the map and the countries' figures and writes only its own
  brigades, so the units go in chunks on the thread pool; a dropped unit's settling and a retreat's end after them all,
  in the walk's order. BlackICE's 1960 save, headless and warm: the step 10.4 ms an hour to 2.5; the state's hash and
  the playthrough record's digest the same after three days - `organisation.md`, section 3; `tick.md`, section 3, *On
  threads*; `performance.md`, section 25
- The playthrough record's hour beside the AI's phase (`CTick.RecordBeside`,
  `CPlaythrough.MayReadHourBeside`): an ordinary hour's look - the record begun, no day turned, nothing queued for
  removal - read on a thread of its own while the ministers, the placing and the unit AI run, which change nothing it
  reads; the rest in its place as before. `profile ... hash` writes the record's digest beside the state's hash.
  BlackICE's 1960 save: about 10 ms an hour off the hour's own thread, the ordinary hour's median 154 to 146 ms; the
  state's hash and the record's digest the same - `playthrough.md`, section 2; `performance.md`, section 25
- The production and tech ministers' scripts beside the unit AI's pass (`CTick.RunMinistersBesideUnits`,
  `IAiScripts.MayRunAside` and `RunAside`, `CAiWorkers.RunAside`, `CProductionAi.Due`, `ReadTheatreNeeds`,
  `CResearchAi.Due`, `CUnitAiPass.RunHourly` with its runs finished later): everything that writes the game first, in
  the steps' order - countdowns, desperation, what the scripts read made, the theatres' needs read before the pass
  changes the agents, the placing with its orders held back - then the scripts on a thread of their own while the pass
  runs, and what each posted on the queue after in the steps' order; not in a game recorded or played back, nor with
  the unit AI in turn, traced or fed. With the two above, on top of the war table's work, BlackICE's 1960 save 3.35 s a day to 2.93 and the ordinary
  hour's median 84 to 65 ms, its 1955 save 3.09 to 2.69 s; the state's hash and the record's digest the same on both,
  `replaycheck` and `twomachines` the same - `ministers.md`, *Ours*; `replay.md`, section 3; `performance.md`, section 25
- Who stands where kept through a unit's removal (`CGameState.PositionsKept`, `CUnitPositions.SameAs`;
  `CPendingUnitRemovals.Remove`, `CAnnexation.GoOver`): a unit taken out of the game or going over in a surrender no
  longer throws the table away, which the next removal made whole again - 686 times in the surrender of BlackICE's 1960
  save's second midnight. `checkkept` makes it again at each and throws where they part. The surrender's step 1.5-2.1 s
  to 0.6, its midnight 2.2-2.9 s to 1.2-1.4; the hash the same - `performance.md`, section 26; `units.md`, section 9
- The distances by sea measured beside the load (`CMap.NavalDistancesFor`, `CNavalDistances.MeasureAllBeside`,
  `Kept`): the table is the map's, made from the first world built on it and shared by every game after, every row
  measured side by side from then on - in the client while the menus show. The second hour after a load of BlackICE's
  1960 save no longer stalls on its sea targets (1.0 s to under 0.2), no load waits for it, and the map's cached
  `navaldist.bin` is not read (section 27 says why). `checkkept` sets the rows a game measures itself beside the map's;
  the hash the same - `performance.md`, section 27; `fleetsandair.md`, section 3
- A faction's order kept over a save and a load (`CSaveWriter.WriteFactions`, `CSaveLoader.ReadFactions`):
  the members written leader first, and seated again in the file's order, the history's seats dropped - where they were
  written in the countries' order and seated in none, so a load could change a faction's leader. In BlackICE's game of
  2026-12-11 Germany, in exile from May 1945 with Japan put at the Axis's head, led again after any load, came home and
  surrendered at the second midnight. Saves written before keep the countries' order; the original's own order and
  its load's are the same as ours now, read the same day (`reversing/findings/FINDINGS-faction.md`, section 13) -
  `savegame.md`, sections 14 and 20 and *Not established*; `factions.md`, section 1
- Sections 22 to 27 reviewed, 2026-12-13: the ministers beside the unit pass soaked against everything in turn on four
  BlackICE saves, 30 of 30 midnights the same; a country whose theatres' needs were not read before the pass refused
  with a throw, reading every country's costing 14.3 ms an hour; the record's look aside held to its rule in a
  debugging build and with `checkkept` (`CPlaythrough.BeginLookAside`); every save asked for made before the session
  goes (`CSavesWanted`), and a failed save shown in the original's `DefaultInfoDialog` (`compatibility.md`, entry 52);
  the sea distances' failure logged, a regain's unwrapped, no static empty list. On four cores the work still takes a
  third to a half off the 1960 save's day - `performance.md`, section 28; `savegame.md`, section 11; `playthrough.md`,
  section 2; `ministers.md`, *Ours*
- The tech minister's asking kept over its run (`CResearchKept`, `CLuaAi.Kept`, `CAiScripts.RunTech`;
  `CNamedConditions.Holds`): whether the country may research each technology worked out at the first `CanResearch` of
  a run and kept until the call returns - BlackICE's script asks the same 1,175 technologies at each of six passes - and
  the scope's country looked up only by the conditions that read it, not at every province of a building's walk.
  `checkkept` works each answer out again at every ask and at the run's end. BlackICE's 1960 save: `CanResearch` 494 ms
  in three days to 222, the tech minister's step beside the unit pass 525 ms to 320-443, waited for 260 ms to 120-154;
  the hash and the record's digest the same on the 1960 and 1955 saves - `ministers.md`, *Ours*; `performance.md`,
  section 29
- The supply network remembers its last making (`CSupplyScratch`, `CSupplyNetworks`, `CSupplyDigest`;
  `supplybench`): made whole in the same order with the same ties, but taking again what the last making worked out
  where nothing it read has moved - what is built while no road or naval base is built, a country's areas where its
  provinces that can start one are the last making's in order, a group's depot no capital decided where its areas and
  what its scoring reads are, a depot's distances where its provinces and their steps are; and a theatre's areas
  gathered without looking up a province's area again where it is the last province's. Never saved. `checkkept` makes
  every making again from nothing beside it and sets the two side by side in everything they give. A making 3.9 ms to
  2.1 on `supplybench`; the peace's midnight of the 2026-12-08 game's 1960 save 3.2 s to 2.3-2.4, its makings 3.7 ms
  to 1.9; the hash and the record's digest the same on that save and the 2026-12-11 game's - `supply.md`, section 2;
  `performance.md`, section 30
- The simulation speed work's last review: the clock owed after a save what the frame's thread owed it - an
  autosave's first frame beside it, none of a menu's save - where the whole of the save's making had made the next hour
  due at once below the top speed (Godot gives the frame after a long one at most eight physics ticks' time); a refusal
  inside the ministers' Lua beside the unit pass kept and thrown again after the join (`CGameState.RefuseBeside`); every
  walk of a province's units read for a change under it, the table now kept through a removal, none found; a save's
  file written whole beside it and then put in its place, an autosave's three shifted only then
  (`CSaveArchive.WriteWhole`); the sea distances' table made once when first asked from threads side by side -
  `tick.md`, section 2; `ministers.md`, *Ours*; `performance.md`, sections 23 and 26; `savegame.md`, sections 11 and 14
- The restructuring window (`CRestructure`, `CRestructureCommand`, `CRestructureDesign`,
  `CRestructureWindow`): an enhanced game's, asked for - three or more units standing together, land, naval or
  air, dealt out again as units of one template, from the multi-unit panel's reorganise button, which the original
  greys for three. A window the mod declares: what the units hold on the left, a line a type by priority and coloured
  by combined arms group as the builders' lists, the base groups' hundreds of headquarters a line a group where the
  tick has it so; the template in the middle; on the right how many units of it and what the order would do. One order
  of ours, refused in a faithful game: the selected units that hold most of the template become it and keep name and
  leader, units are made where there are too few, and what is left over stays where it is or goes to a selected unit
  with room. What may be moved and what becomes of a unit that gave or took are the original's own move's. A
  built-in button takes its colour of the builder's own sprite for its group (`color_of` - a mod's list
  of styles by number before that, a second copy of the colours). And, asked later: above the button a neighbouring
  province chosen by two buttons, staying among the choices, to which the order then sends the template's units as a
  click sends a unit - the move order's own tests and way, a unit that may not go left standing; the province chosen
  and the place the window was dragged to kept for the next window. Tested on the rules,
  the plan, the order, the sending and the window's lists and texts; tried with `--click` on BlackICE's French
  divisions, British fleets and Bomber Command - `restructure.md`
- Two faults of the multi-unit panel's slider, reported and mended the same day: it ran the wrong way - the rows
  at their top with the slider at the bottom, its arrows and a drag reversed - because the panel read the bar's own value
  where a bar that runs up and down here has its least at the bottom, and now reads it from the top as a list box does;
  and a line of the map showed between its top arrow and the track, the arrow picture's empty last row, which the track
  is now drawn on under. The original's layout of a bar read for it: the track and the slider's room run between the
  end buttons' whole boxes, as here. Tried with `--click` on Germany's 56 divisions, the slider dragged to its foot as
  the check - `selection.md`, section 5.1; `interface.md`, section 2
- The enhanced mode's choice `stranded_land_blocks`, a contributor's (`CStrandedLand.Stranded`,
  `Anchored`; `EChoice`; the week's hour asked of `CAgentWeek.IsWeeklyHour`, the one test the agents' hour asks too
  since this landed, where each wrote its own):
  land in no supply area that the original's hourly rule keeps - between two enemies, or beside a friend's land in no
  area, where it is for good, no army being able to take it - is looked at again at the original's weekly hour for the
  AI agents' areas, hour 1 of a day of the year divisible by 7, as a block of its side's land in no area: kept where
  its side's own ground in an area is beside it, and otherwise taken whole by an enemy around it whose land is
  anchored to its side's areas, between two or more the one holding the most, ties to the one met first in the walk
  from its lowest-numbered province. The original's rule runs every hour, with the choice too. BlackICE's Ghat, the
  Italian Social Republic's last province from 1943 to 1956, had kept the European war going. Built on its branch over
  two days for every game - first every hour, then once a week, then, after a review, with the anchors and
  a neutral's ground keeping nothing - then as a fix, and **made a mod's choice on the user's word,
  before it landed**: off unless named under `with`, a rule of ours that hands over a holder's own hinterland too, and
  the fault *Land in no area is handed over unevenly* left as not mended, its two cases standing. A game that is not
  enhanced, or does not name the choice, runs the original's rule alone as before. Both arms tested: two enemies, a
  tie, a block of two from either end, a block kept by its side's
  area and one whose keeper goes, a neutral's ground, two blocks against each other, two holders, the rebels, and
  without the choice and in a faithful game the original's answers. Two things the review found are told in the spec
  as built so: a lone province beside a neutral's area is never looked at, and an enemy's province in an area of one
  province is no anchor. The profile's two parts time the week's walk and the
  hour's look: on BlackICE's 1956 save of that game 0.4 and 0.3 ms a game day of some 5,000. Run by its
  contributor as the fix it then was: a faithful game's eight starts hashed as main's; that game's 1956 save saw Ghat
  handed over and the Republic capitulate at the first midnight with it, and neither without it. As the choice, on
  the rebase onto main: see `savecheck.md` - `war.md`, section 11; `enhanced.md`; `savecheck.md`
- A map video's area drawn by hand, asked for (`CWikiVideoBox`, `CWikiVideoPicker`,
  `CWikiVideoWorld`, `CWikiVideoDialogPicker`): the video dialog shows the world with the film's part of it marked,
  whatever the region and the zoom, and an area of the player's own is drawn there, moved and sized with the mouse -
  always the film's 16:9, inside the map's edges, remembered for the session. The export and the map frame a film by one
  function (`CWikiVideoFit.Framed`). Tested on the rules, and tried with the mouse's own events on BlackICE's June 1941,
  the film's view that drawn - `video.md`, section 8, *The picker*
- A map video's figures behind the front, asked for (`CWikiVideoGround`, `CWikiVideoCellSums`):
  *Numbers* wrote each army's men at its divisions' middle, mostly on the front and over the provinces changing hands;
  each is now written on its own land beside the front, off what changes hands from two days before to twelve after.
  Over BlackICE's nine-year game 41% of Europe's figures lay over a front and 0.8% do - `video.md`, sections 4 and 7;
  `savecheck.md`, `video`
- The weather's eight figures as custom map modes, asked for (`CWeatherMapSources`, `CCustomMapShade`,
  `CMapSurfaceTint`): on the Weather button's list, each in colours of its own, the temperature's blues and reds at the
  defines' cold and heat, the sea's provinces too but for mud and frost, following the hour. Shaded over the terrain by a
  tint of our own over the land's meshes and the water, or in full as the other custom modes, by a button of the legend
  that is kept. Tested on the bands, the colours and the setting; seen in the client on BlackICE's 1941 saves -
  `custommapmodes.md`, section 9; `mapdraw.md`, section 8
- The factions as a custom map mode, asked for (`CFactionMapColours`, `CFactionColours`): on the Political button's list,
  the land in its controller's faction's colour, striped with its owner's faction's, the colours the war videos' own.
  Tested on the colours and the legend; seen in the client on BlackICE's July 1941, chosen with the mouse's own events -
  `custommapmodes.md`, section 10
- The map inspector, the first stage of a map editor, asked for (`Content/MapCheck`,
  `Interface/MapInspect`, `src/MapInspector`): the launcher's button (*Map editor* since stage 2) shows a mod's map with no game - a province's
  sheet with the file and line of each thing said of it, twelve views of which two go pixel by pixel, its points marked, and a
  list of what looks wrong that the base game's map has not. The same list from the command line, `mapcheck`. It writes
  nothing. Tested on a map of six provinces; seen in the client on BlackICE, with the mouse's own events - `mapinspector.md`
- The map editor, its second stage (`Content/MapEdit`, `src/MapInspector`): terrain and climate painted with a brush, a
  province's points moved, with undo, the ground following at once; saved into the mod byte for byte but for what changed; an
  overview of terrain.bmp's 256 colours, where one may be given another terrain or look; and *Mend*, which proposes the fewest pixels
  for the provinces painted too cold or too warm, a kind at a time - BlackICE's 241 to nought on a copy. Tested on the six provinces;
  every control tried with the mouse's own events - `mapeditor.md`
- Province shapes in the map editor, its third stage (`Content/MapEdit`, `src/MapInspector`): borders and the coast moved with a
  brush, a province split off another with all eight files written, two made one where no script names the one that goes. BlackICE's own
  four splits made again give their maker's files; a map with a split and 26 merges plays - `mapshapes.md`
- Rivers in the map editor (`Content/MapCheck/CRiverFacts`, `Content/MapEdit`, `src/MapInspector`): drawn from point to point with their sources and
  junctions, widened, erased; a view of which borders are a river crossing and why, with five checks; the rows of `adjacencies.csv` - rivers, straits, canals, walls - set by hand - `maprivers.md`
- The map editor on a mod with climates of its own (`CWeatherRegion`, `CMapFacts.ClimateOf`, `CProvinceLists.WithRegions`): a climate painted
  by its name, a province's climate, weather region and year in its sheet, a view of the regions, and `map/openhoi_weather_regions.txt`
  written as provinces are split and merged. The game and the editor read the regions by the same code: on BlackICE's map every
  province's climate is the same in both. Tested in `MapClimatesTests` - `mapeditor.md`, section 2
- what a plan wants built counted at each type's place in the unit database, for every game, as the original's saves hold it: the two passes that write the counts used another order than everything that reads them, so under BlackICE a theatre asked for `gunther_rall` and `eng_twentieth_indian` where it wanted infantry and garrisons, Build could order neither, and the air units' distribution and the production script were told the same; found by the user on the production screen, and tried there on his Ireland save of October 1939 - 4 and 23 of the two before, 1 garrison and 9 infantry after, Build ordering two divisions (`CAircraftWants.IndexOf`; `agents.md`, section 9)
- the folders a replay is imported from and exported to made as the main menu comes up, in an enhanced game: a player given a replay had to make `save games/openhoi/import` by hand (`CReplayArchive.MakeFolders`; `replay.md`, section 17)
- the two names of the panel for one technology the right way round, for every game: the level's own name in the heading and the technology's with the level in brackets under it - `MP 38` over `Small Arms (2)` - where the reading, and so this, had them swapped; found by the user beside the original (`CTechDetails`; `technologyscreen.md`, section 7)
- How a research line's cost and days were worked out, in its tooltip, an enhanced game's, beside the production queue's (`CResearchCostText`, `CResearch.PlainCost`): the difficulty's cost, each category's share of the bonus with the country's level and weight, nuclear research, the cap and the cost in leadership-days; then the research efficiency, the year's penalty, the leadership the queue gives the line, what is left and the days - the cost and the days the research's own functions', so they cannot part from the line's date; fourteen keys of the mod's, the heading's switching it on. Seen with BlackICE, the mouse's own events: Germany's Small Arms, 153.075 leadership-days and 763 days, the line's 3 February 1938 (`technologyscreen.md`, section 9)
- How the consumer goods slider's need was worked out and what its setting does to dissent, in its tooltip, an enhanced game's, beside the two queues' (`CConsumerGoodsCostText`): the peace or war figure, the standing army's term with its brigades, IC and neutrality, the least or most the demand may be, the dissent modifier and the need, each as a share of IC and in IC; the setting and a day's change in dissent - the need the slider's and the change the top bar's own functions'; thirteen keys of the mod's, the heading's switching it on. Seen with BlackICE, the mouse's own events: Germany in 1936, -21.5% and +7.2% held at the least 1%, a need of nought, and 4.96% set taking 0.05 dissent off a day (`sliders.md`, section 6)
- a playback goes at once to a save the player loaded: the replay bar's next save and its list load the last start kept before the place, where a place ahead had always been run to; such rows are marked `*`, and the start of a game taken over from a playback is a place of its own with its own date (`CReplayPlaces.LoadFor`, `CReplayTimeline`; `replay.md`, section 18)
- a headless game recorded beside its saves and played on from each (`SaveCheck headless ... recordreplay`), its stand-in and its events' answers named in the recording's header and given to every playback; tried on nine years of BlackICE saved and loaded each quarter, 3,285 of 3,285 midnights played back the same (`CReplayHeader`; `replay.md`, section 10.2)
- Escape shuts the Wiki and the mod window, in an enhanced game: at once while one has the keyboard, else as the game leaves the key - after a selection, before the in-game menu - the one in front first (`CWikiWindow`, `CModWindows`, `CSession.HideAWindow`) - `wiki.md`, section 5; `modwindows.md`, section 5
- a catalogue of what an enhanced game has, a document and its test: every fix and choice by subject, what a player sees with how to reach it and what the mod supplies, the figures and keys, what a save holds, and what carries the engine's prefix in every game; the test fails for a fix, a choice, an `openhoi_` name or an `OPENHOI_` key of the sources the page lacks, for a row left behind, and for a link that leads nowhere (`EnhancedFeaturesTests`, `CRepositoryFiles`) - `enhanced-features.md`
- the resolution of `settings.txt` taken at the start, for every game, after a player reported it was not: a framed window of that size, centred, or as large as the screen allows; in Fullscreen and Borderless Window the screen's own mode kept and the map drawn at that size, stretched to it, the interface at the screen's pixels (`docs/compatibility.md`, entry 54); with no window mode chosen on the Video tab, `fullScreen` choosing as the original's start; the restart question asked against the size the run started at. Tried on an export beside main's as the control: 1280 by 800 a window of 1280 by 800 inside, where main's opened 1920 by 1080; 3840 by 2160 maximised on a screen 1440 high. Full screen not tried (`CScreenResolution`, `CGameOptionsWindow.StartWindow`; `gameoptions.md`, section 3, *The resolution*)
- a mod's page moves the map over a province, in an enhanced game: `OpenHOI3.Map.CentreOn(province)`, the camera alone, taken once a frame by the session and done also while hours run - BlackICE's OOB Browser's "Move to" (`CLuaPageCalls`, `IModPages.TakeMapCentre`; `modwindows.md`, section 6.10). And a page's label in a colour of its own, `PushStyleColor` and `PopStyleColor` kept paired with the other scopes, for the browser's rows that are red where a commander is missing (`CLuaImGui`; section 4)
- the Arcade game mode, on the user's word: the lobby's Game Mode row turns Normal into Arcade and back, and a game in it plays as the original's - every unit drawing on its country's stockpile with nobody paid, a day's supplies and fuel made straight into the stockpile, no supply pass, no supply convoy made and each four days old taken away, a country's usage the sum of what its units use, a new game's filling one round with no second, the Supply map mode's button and the convoy dialog's `create_supply` greyed, the land agent's front provinces weighing a flat 100 - all sixteen places the original asks the mode at, read from the fact base and measured against the original's own Arcade game, its figures written in the spec and held in a check that needs no savegame (`SaveCheck startfigures <install> arcade`, 84 of 84): at its first screen each great power's stockpile of supplies and fuel, usage, convoys and free transports the original's, and Germany's stockpile the original's to the thousandth over a month (`CGamePlaySettings.IsArcade`, `CSupplyDraw.DrawOnStockpile`, `CArcadeUsage`, `CSupplyStart.Fill`, `CSupplyConvoys`, `CMapModeButtons.IsGreyed`, `CLobbyOptions`; `supply.md`, section 19; `docs/compatibility.md`, entry 18, struck). A Normal game's every midnight is the build's before; an Arcade game recorded, saved and loaded twice plays back the same day for day; tried with `--click` in the lobby and in play, a Normal game beside each
- the specs taken off the saves of one machine, on the user's word: `savecheck.md` says how every game a result names is made and whose its figures are - anybody's for a first screen and a country nothing was ordered in, one game's for what the AI did - each spec passage that named a file says which, and `SaveCheck startfigures <install> [arcade]` sets a new game of 1936 beside the original's first screen with no savegame, the Normal table in `stockpile.md`, section 3, and the Arcade one in `supply.md`, section 19: 35 of 35 and 84 of 84, five supplies of the Normal filling told apart as one game's (`CStartFiguresCheck`)
- the saves of a mod's earlier versions in the lobby, an enhanced game's, on the user's word: a `.mod` file names each earlier version it loads by its `user_dir`, a scalar line `openhoi_save_compat = "..."` each, which the original passes over; the Saved Games list gives those versions' saves below its own, newest first in each, each row with the mod's `openhoi_lobby_save_compat` - BlackICE's the original's green arrow in a box at the card's end - whose tooltip names the version and whose press chooses the save (`CModReader.SaveCompatKey`, `CDirectorySettings.UserFolderWith`, `CSaveCompat`, `CLobby.FillSaves`; `mods.md`, section 1; `frontend.md`, section 3). Tested on a mod beside another and a game not enhanced; tried with `--click` on BlackICE's working copy naming two earlier versions' folders: both listed and marked, a name in two folders listed twice, the tooltip shown, and the mark's press loaded a 16.0 save
- the settings of a mod's earlier version taken over by the first start of a new one, an enhanced game's, on the user's word: a `.mod` file names the versions by their `user_dir`s, a line `openhoi_settings_from = "..."` each, and where the player's folder has no `settings.txt` yet, that file, `openhoi_settings.txt` and `messagetypes_custom.txt` are copied from the one played last (`CSettingsCarry`, `CModReader.SettingsFromKey`; `settings.md`, section 3; `mods.md`, section 1)
- the battle plans saved in a mod's earlier version taken over by a new one, an enhanced game's, on the user's word: the versions of the same `openhoi_settings_from` lines, the one played last that has a `battle plans` folder, copied at a start where the player's folder has none yet - so by a version already started too (`CBattlePlanCarry`, `CEarlierVersions`; `battleplans.md`, section 15)
- the primary display's size as the resolution of a player with no `settings.txt`, or one with no `size` - a mod's first run among them - on the user's word, as the original's constructor takes the desktop's size; 1024 by 768 the least, and with no screen (`CUserSettings.ForDesktop`, `CGameOptionsWindow.TakeDesktop`; `settings.md`, section 1)
- the AI's odds of an attack counted as a battle's shots land, in an enhanced game, on the user's word: the first piece of a "Phony War" for BlackICE, whose AI stormed the Maginot Line and the Westwall on odds of 50 to 1 (the fix `ai_odds_as_battle`, `CAttackOdds`; `moving.md`, section 11.4; the runs in `savecheck.md`). And `SaveCheck headless ... savedates=` keeps a save of a day named, and `without=` takes a mod's choice off as well as a fix
- quiet fronts, on the user's word, the second piece of the "Phony War": a mod's `common/openhoi_quiet_fronts.txt` names provinces the AI sends no land unit into while a trigger holds for the country, unless too few divisions defend them; BlackICE's keeps the Allies out of the Westwall until Germany goes for the Low Countries and Germany out of the Maginot Line until Verdun or Paris falls, neither past 1 September 1940 (`CQuietFrontReader`, `CQuietFronts`; `moving.md`, section 11.7; the runs in `savecheck.md`)
- a quiet front's limit and reserve, on the user's word, the third piece of the "Phony War": `max_divisions` of an entry is the most divisions the AI lines up in a province facing it, and what the line has no room for is held back behind it (`CQuietFronts.LimitAt`, `.Surplus` and `.NextOverLimit`, `CCommitment`, `CLineFill`, `CReservePlacing`; `moving.md`, section 11.7); BlackICE's file limits both sides of the Rhine
- prepared fronts, on the user's word: a mod's `common/openhoi_prepared_fronts.txt` has the AI line up along a border with at least so many divisions, or count it for no more than so many, while a trigger holds for the country; a country faced with a least is kept clear of land units, and `from_allies` counts the faction members' borders, the land of those at peace opened to its agents for it (`CHostLands`) (`CPreparedFrontReader`, `CPreparedFronts`; `moving.md`, section 11.8; the runs in `savecheck.md`)
- two on_actions for a province cut off, on the user's word: a mod's `common/openhoi_on_actions.txt` names events for a province encircled and for one sieged, fired on the first day and every seven after, with the days as conditions and in the save (`CCutOffProvinces`, `COwnOnActionReader`; `events.md`, section 8.2; the run in `savecheck.md`)
- the enhanced mode's effect `load_oob_openhoi`, on the user's word: a `load_oob` whose `relocate` blocks put the units of a province in another one, by a trigger asked of the province, `any` for every province the country holds; the tooltip names where they would stand (`COobPlaces`, `COrderOfBattleStand`; `units.md`, *load_oob_openhoi*; the games in `savecheck.md`)
- the enhanced fix `allied_access_attacks`, on the user's word: a land unit attacks out of the land of a friend at peace though it has military access there, which in the original closes that border (`CMovementRules.MayLandUnitStep`; `movement.md`, section 3)
- the enhanced fix `unbuildable_ships_transfer`, on the user's word: a ship whose type is not buildable may be moved between fleets, and the AI makes no new fleet for a ship of a fleet on loan, so its empty fleets are gone (`CSubUnitTransfer.MayTake`, `CFleetRegroup.MaySplit`; `agents.md`, section 11). A BlackICE Germany of February 1936, its theatre the AI's, with a convoy raider among destroyers and torpedo boats, followed 72 hours: a new empty fleet each day without it, none with it, the raider alone in a fleet of its own from the first pass
- each player of a game between machines hands his own country's areas to the AI and nobody else's, kept across a game sent again; and a new game's first two days are not the AI's for the players waiting in the lobby (`CGameState.AutomationOf`, `CSaveAutomation`, `CGameStateLoader.StartNewGame`; `multiplayer.md`, sections 7 and 16)
- a client of a game between machines whose game no longer fits what the host sends says so and is sent the game again, where it stopped with a replay's message and the host waited for good; and a drain between hours is not begun on a part of what it called, which brought that about (`CClientSession`; `multiplayer.md`, sections 5 and 9; `SaveCheck twomachines ... frames`)
- the enhanced fix `invite_alert_puppets`, on the user's report: the alert that countries can be invited to the faction passes over puppets, whose invitation is greyed (`CAlertPass.Invite`; `alerts.md`, section 2)
- every machine of a game between machines says how far a game being sent has come, the host and the clients that hold it among them, over the loading screen and under the top bar (`CNetGame.OthersProgress`, `CNetStatusLine`; `multiplayer.md`, section 13)
- in an enhanced game, each country's own names for the corps, armies, army groups, fleets and air units the game names by counting, out of the mod's localisation (`CCountryUnitNamesReader`, `CUnitNames.Numbered`; `builders.md`, section 13)
- effects of the enhanced mode's own, on the user's word: `if` with `else`, events for a later day, sums with variables, damage to buildings, units and stockpiles, `remove_unit`, `convert_brigade`, `upgrade_brigade`, `set_technology`, leaders' traits and skill, `change_law`, `add_nukes`, `add_convoys`; a fixed price for a line of the build queue; and repair as a modifier of a country or a province (`COwnEffectKeywords`, `COwnEffectLines`, `CDelayedEvents`, `CScriptedDamage`, `CBrigadeConversion`; `effects.md`, section 10; `events.md`, section 14; `buildqueue.md`, section 2.1; `bombing.md`, section 11; `savegame.md`, section 34)
- conditions, decisions and modifiers of the enhanced mode's own, on the user's word: a triggered modifier whose values go with a variable (`scale_by`, `CModifierCurve`; `modifiers.md`, section 5.1); a decision taken against a country, listed once for each (`target`, `CDecisionOffer`; `events.md`, section 9.1); `check_variable` with `min`, `max` or another variable, a figure of any of them another country's variable by `FROM.name` or `THIS.name` (`CScriptValue`), and `lost_unit` (`COwnTriggerKeywords`, `COwnConditionLines`; `triggers.md`, section 9); and `on_unit_lost`, `on_province_captured` and `on_monthly` (`COwnOnActions`; `events.md`, section 8.1)
- a volume of the player's own for each sound effect, an enhanced game's, asked for by a player: `OpenHOI3.Sounds` for a mod's page, a sound that is playing following the slider, kept as `sound_volumes` in `openhoi_settings.txt` (`CSoundEffects`, `ISoundVolumes`, `CLuaSounds`; `sound.md`, section 9; `modwindows.md`, section 6.12); and the choice `battle_sound_stops`, a battle's sound ended with its window (`CCombatWindow`; `sound.md`, section 8)
- observer games, asked for by the user: a mod's button in the lobby starts a game nobody plays, or goes on with a save so; a window asks beforehand how the events the mod lists are answered, what was chosen last remembered; nothing is ordered from outside, the end date stops it, and an enhanced save keeps that it is watched, and nothing is hidden by the fog of war, in what is shown alone; and a click on a province looks through the country that holds it, the interface alone made again; and it is recorded and watched again as a game played is (`replay.md`, section 19) (`CSession.LookThroughNext`, `CShownIntel`, `CObserverGame`, `CObserverStart`, `CObserverSetup`, `CObserverSetupWindow`, `CSaveObserver`; `observer.md`; the checks in `savecheck.md`)
- an event waiting for its player's answer kept through a save, a load and a multiplayer sync, on the user's word: the enhanced fix `saved_open_events` (`CSaveOpenEvents`; `events.md`, section 7; `savegame.md`, section 36), one of a country nobody plays any more answered by the AI;
- a post in the government asked for its minister's type in an enhanced game, on the user's word: `minister_of_security = prince_of_terror` (`triggers.md`, section 9), which took a mechanic out of BlackICE's Lua that kept a variable for each.
- the dates of the orders windows quicker to set in an enhanced game, on the user's word: the choice `quick_mission_dates` - 5, 10 or 100 at once with Alt, Ctrl or Shift, the mouse wheel over a date, and "continuous" cleared by moving one (`CDateWidget`, `CAirOrdersControls`; `fleetsandair.md`, section 4).
- the next division's name in the designer and a player's own names for a design's divisions, in an enhanced game, on the user's word: a text kept with the template, a count for each text, its number set by hand (`CDivisionNames`, `CDivisionNaming`, `CSaveDivisionNames`; `builders.md`, section 14).
- the name `change_province_name` gave a province kept through a save and a load, on the user's word: the enhanced fix `saved_province_names` (`CSaveProvinceName`; `effects.md`, section 5; `savegame.md`, section 38).
- what a country can refine in a day taken from its refineries and not its IC, on the user's word: the choice `refinery_capacity` and the modifier of that name (`CConversions.CrudeOilCapacity`; `ic.md`, section 4.2).
- land in no area kept from the rebels, and given back where they hold it, on the user's word after a player's report of rebels in provinces no unit can enter: the enhanced fix `rebels_leave_stranded_land` (`CStrandedLand.FromRebels`; `war.md`, section 11).
- the army a released country starts with set by a mod, on the user's word: `common/openhoi_released_armies.txt` in place of three infantry brigades a province with industry (`CReleasedArmyReader`, `CReleasedArmies`; `rebels.md`, section 12.1; `SaveCheck release`).
- the AI's front sectors kept in a recording, so that a save written from a playback or on a client holds them (`CSectorWatch`, `CSetSectorsCommand`; `replay.md`, section 3; `mechanics/sectors.md`, section 7).
- A mod's front end look, ours and an enhanced game's (`Content/Frontend`, `Interface/Frontend`, `src/FrontEnd/CMenuScene`):
  `interface/openhoi/frontend.txt` gives the loading screen a slideshow by the clock, the title music two parts split at its drop,
  and the main menu a scene of layers - drifting, warped, lit by lightning with its thunder - an entrance timed to the drop, no
  Quick Start and elements hidden; and `interface/openhoi/buttons.txt` a look for the buttons of a sprite - glass blurring
  the screen behind, a picture under the mouse, the words' colours, the frame catching the lightning - with the loading
  line placed where the mod says; an icon's glass and the game options' open tab marked chosen, for a look to show. Asked for by the user as the start of BlackICE's new look - `frontendlook.md`
- A mod's window motion, ours and an enhanced game's (`Content/Frontend/CWindowMotionReader`, `src/Gui/CWindowMotion`):
  `interface/openhoi/windows.txt` gives a window of a name a way in and out - a slide kept within its own place, a fade, a
  pull from a blur into focus coming in, and going out a picture of it read back from the screen - drawn alone, the window
  shown and hidden at once for the game. Asked for by the user with BlackICE's victory conditions drawer - `frontendlook.md`, section 8
- A country screen's window moved by a mod's motion, ours and an enhanced game's (`CCountryView`, `CGuiWindow.ShowQuietly`,
  `CNativePages`): the screen shows and hides its own window so the motion plays, and keeps its node up until the way out has;
  a way in that waits (`delay`), and a native page's opener coming in as its host opens. Asked for by the user: BlackICE's
  production page "dropping down, like you are pulling the page through its bookmark" - `frontendlook.md`, section 8
- A window's change, ours and an enhanced game's (`CGuiWindow.PlayChange`, `CTechnologyView.BuildTree`): what
  a window shows going as a picture over what it shows next, the technology tree cross-fading between folders at the
  user's word ("fade in fade out to the new ones"); and the way out's picture read through the canvas's stretch - `frontendlook.md`, section 8
- A view over part of a window, ours and an enhanced game's (`CWindowViewLook`, `src/Gui/CWindowView`): a
  mod's elements drawn larger in a clipped rectangle and scrolled by the wheel or a drag - BlackICE's technology tree at
  1.3, at the user's word ("make each item in the tree bigger and scrollable") - `frontendlook.md`, section 8.1
- The technology screen's home, ours and an enhanced game's (`CTechnologyView.BuildHome`, `CWindowView.Show`,
  a motion's `zoom`): a mod's home of the folders the screen opens on, its tiles opening a folder's tree and a back key
  leading home, the two zooming one into the other "similar to phone apps", and the tree dragged with the left button
  too - at the user's word and sketch - `frontendlook.md`, sections 8 to 8.2; `technologyscreen.md`, section 8
- A swaying lean and a blur behind the screens, ours and an enhanced game's
  (`CMapView.StepSway`, `CScreensBackdrop`): the leant camera leaning a little more or less as it moves, and what lies under a
  country screen blurred and darkened with the minimap and the outliner kept up - at the user's word -
  `mapdraw.md`, section 9; `countryviews.md`, section 6
- an enhanced game's year as a curve, on the user's word: a mod's `map/openhoi_climates.txt` gives each palette index of `climate.bmp` its own summer and winter, by day and by night, which a province painted with it is drawn between along the year - coldest on 15 January, warmest on 15 July, eased at both ends - in place of the original's base, terrain temperature, five steps and night fall; and the choice `smooth_seasons` draws the original's own summer and winter terms along the same curve (`CSeasonCurve`, `CClimateSeasonReader`; `weather.md`, section 1a)
- an enhanced game's climate weather, on the user's word: a climate of `map/openhoi_climates.txt` may give its land its own `humidity` and `precipitation` in place of the terrain's and any province its own `wind` to settle back to away from a front - its sea zones a `sea_wind` of their own, and the winter's wind chill counting only the wind above it, with no fixed chill and no cold of what falls on a climate's target - each for the year or by summer and winter along the same curve; and the define `OPENHOI_LAND_RAIN_BAR` lets land hold cloud away from a front without raining it all at once (`CClimateFigure`, `CClimateSeasonReader`, `CProvinceWeather`; `weather.md`, section 1a)
- an enhanced game's winter and mud, on the user's word: `OPENHOI_LAND_LEAST_WARMTH`, the least warmth land's humidity gathers by, so frozen land clouds and snows; `OPENHOI_CLIMATE_BLEND`, each province's climate temperatures blended with those about it at load; and `OPENHOI_MUD_DRYING_PER_DEGREE`, mud drying faster over 15 degrees, since taken out for `OPENHOI_MUD_DRYING_WARM` (`CClimateBlend`, `CClimateTemperatures`, `CProvinceWeather`; `weather.md`, section 1a)
- an enhanced game's dry interiors, on the user's word: `OPENHOI_FRONT_LAND_HUMIDITY`, the share of a front's humidity a land province it takes is handed, so a front off the ocean dries as it crosses a continent, and `OPENHOI_FRONT_ARID_HUMIDITY`, the share in its place over land whose climate is dry that season (`CWeatherFronts`; `weather.md`, section 1a)
- an enhanced game's frost, on the user's word: `OPENHOI_THAW_ABOVE`, `OPENHOI_THAW_PER_DEGREE` and `OPENHOI_DRY_FROST_PER_DEGREE`, frozen land thawing only above a temperature and by the degree over it, and dry cold freezing by the degree (`CProvinceWeather`; `weather.md`, section 1a)
- an enhanced game's weather regions, sea cloud and equator, on the user's word: `map/openhoi_weather_regions.txt`, a climate's `sea_precipitation`, `OPENHOI_SEA_RAIN_BAR` and `OPENHOI_EQUATOR` (`CWeatherRegionReader`, `CProvinceWeather`, `CSeasonCurve`; `weather.md`, sections 1 and 1a)
- an enhanced game's spring and autumn, a front's moisture by climate and a region's temperatures, on the user's word: a climate's or a region's `spring_` and `autumn_` figures, which the year is drawn through half way between summer and winter, its `front_humidity` and `sea_rain_bar`, a region's `winter_day` and the rest, and `OPENHOI_COLD_PRECIPITATION_HALF`, cold air letting less fall (`CClimateFigure`, `CSeasonCurve`, `CWeatherFronts`, `CWeatherRegionReader`; `weather.md`, section 1a)
- a climate's or a region's `rain_bar`, the cloud its land holds away from a front before it rains, as `sea_rain_bar` is for its sea zones (`CClimateSeason`, `CProvinceWeather`, `CWeatherRegionReader`; `weather.md`, section 1a)
- a climate's or a region's `rain_strength`, how hard it rains on its land beside how often, and `OPENHOI_MUD_DRYING_WARM`, how fast mud dries over 15 degrees (`CClimateSeason`, `CClimateDay`, `CProvinceWeather`, `CWeatherRegionReader`; `weather.md`, section 1a)
- a climate's or a region's `sea_clearing` and `sea_rain_drying`, how fast its sea's sky clears in dry air and how much of the moisture its rain takes (`CClimateSeason`, `CClimateDay`, `CProvinceWeather`, `CWeatherRegionReader`; `weather.md`, section 1a)
- a climate's or a region's day and night temperature for mid-spring, mid-autumn and any month, `autumn_day` and `oct_night` and the like, the year drawn through them and the blend made month by month where one is in reach (`CClimateSeasonReader`, `CWeatherRegionReader`, `CClimateBlend`, `CProvinceWeather.AlongTheCurve`; `weather.md`, section 1a)
- an enhanced game's years that differ, on the user's word: `OPENHOI_YEAR_WARMTH`, `OPENHOI_YEAR_WETNESS` and `OPENHOI_YEAR_CELL`, a warmth and a wetness for each region and year from the game's seed, blended over the map and the year (`CYearAnomaly`, `CProvinceWeather`; `weather.md`, section 1a)
- an enhanced game's spells, on the user's word: `OPENHOI_SPELL_WARMTH`, `OPENHOI_SPELL_WETNESS` and `OPENHOI_SPELL_DAYS`, a warmth and a wetness drawn again every so many days over the year's cells, and `OPENHOI_WETNESS_CLOUD`, the year's and the spell's wetness moving a front's moisture over land and the land's bar for cloud as well as its humidity (`CYearAnomaly`, `CProvinceWeather`, `CWeatherFronts`; `weather.md`, section 1a)
- an enhanced game's weather by month, on the user's word: a climate's or a region's `jan_` to `dec_` figures, the year drawn straight between the middles of the months (`CClimateFigure`, `CSeasonCurve.DayOfItsYear`, `CClimateSeasonReader`; `weather.md`, section 1a)
- an enhanced game's harder winters, on the user's word: `OPENHOI_WINTER_WARMTH`, the year's and the spell's warmth growing by how far the day stands under its climate's summer day (`CProvinceWeather.BaseTemperature`; `weather.md`, section 1a)
- an enhanced game's swing by climate, on the user's word: a climate's or a region's `swing`, how many times the defines' warmth and wetness its years and spells take (`CClimateSeason`, `CProvinceWeather`; `weather.md`, section 1a)
- an enhanced game's `warmth_swing`, on the user's word: the same for a climate's or a region's warmth alone, so that Britain's and France's years differ in rain without differing as much in warmth (`CClimateSeason`, `CProvinceWeather`; `weather.md`, section 1a)
- an enhanced game's winters and summers of the century, on the user's word: `OPENHOI_EXTREME_SEASON_CHANCE`, `OPENHOI_HARD_WINTER`, `OPENHOI_HOT_SUMMER` and `OPENHOI_EXTREME_SEASON_CELL`, each winter and each summer rolled for over large cells from the game's seed (`CExtremeSeasons`; `weather.md`, section 1a)
- an enhanced game's fronts over the date line, on the user's word: a border's bearing by the short way round the map kept beside the original's (the fix `date_line_fronts`, `CMapGraph.ShortBearing`, `CWeatherFronts`; `weather.md`, section 3)
- an enhanced game's slider automation weighed once every country has traded: the supplies later countries buy that midnight counted in the need (the fix `sliders_after_trade`, `CProductionAi.WeighedAfterTrade`, `CTick.RunEconomy`; `ministers.md`, section 5)
- an enhanced game's roads that soften mud, on the user's word: `OPENHOI_MUD_ROADS_FROM`, the infrastructure above which roads stop making less mud and drying it faster and take their share off mud's toll on a march and a load of supplies instead (`CWeatherEffects.MudRoadRelief`, `CProvinceWeather`, `CSupplyFigures.Loss`; `weather.md`, section 1a)
- convoys of a country's own beside the automatic ones, drawn on the map, and seas its convoys avoid or never enter, for the player and the AI, in an enhanced game, on the user's word, with a convoy map mode to draw them, remove them and mark the seas in: the choices `own_convoys`, `convoy_sea_marks` and `convoy_ai` (`COwnConvoys`, `CConvoyWays`, `CConvoyHarbours`, `CConvoyDanger`, `CConvoyAi`, `CConvoyDrawing`, `CConvoyPicker`, `CConvoyMapTool`; `ownconvoys.md`; `savegame.md`, section 39; `SaveCheck headless convoys=`, `convoyorders=`, `markseas`, `convoyways` and `convoylook`).

## The diary

**Built as far as three screens and four windows need**, and then
the deploy menu and its alert, the panel of a selected unit, the window of orders a
fleet or an air unit is sent from, and the window of a battle.
`docs/mechanics/interface.md` is the spec, and `topbar.md`, `countryviews.md`,
`sliders.md`, `productionscreen.md`, `technologyscreen.md`, `builders.md`,
`mapunits.md`, `unitpanel.md` and `combatview.md` the
screens', `tooltips.md` how every tooltip is shown, with `movement.md` for the right click that orders a land unit and
`fleetsandair.md` for the one that asks a fleet or an air unit what it is to do;
`lib/OpenHOI3.Content/Gui` reads the files, `src/Gui` builds windows, icons,
buttons, checkboxes, text boxes, scrollbars, list boxes and boxes of overlapping elements
from them, and `src/Screens` holds the screens. **The unit counters are not interface
elements**: they are declared in an `objectTypes` block of a `.gfx` file, read by
`lib/OpenHOI3.Content/Map`, worked out and painted in `lib/OpenHOI3.Interface/Map` and
drawn on the map by `src/Map/CUnitCounters` - `mapunits.md`. They and the deploy menu were
checked with `--click`; they were reviewed in play and the near counter
is laid out from a screenshot of the original's. **A land unit's march -
`movement.md` - was checked with `--click` too, and has been reviewed in play**; its
distances agree with the original's own cache edge for edge and its speed with savegames
hours apart, division by division. The hour of an arrival rests on the reading. **The unit
panel - `unitpanel.md` - was built from a reading and checked with `--click`; it was set
beside the original and its bars were wrong twice**, under two guesses at
how a rotated icon turns - the second one "confirmed" by a fit to the art that was a
coincidence. A screenshot of the original gave the rule, and two more: the panel's entries touch, and
where an edit box puts its text (`interface.md`, sections 2 and 7). All three are measured
on that screenshot and none is read. **Fleets and air units - `fleetsandair.md` - and the
buildings on the map were built from a reading and checked with `--click`, and have
not been reviewed in play.** Their sailing, their routes and the whole table of distances by sea
agree with the reference saves and the original's cache; the size of a building's picture and the
orders window rest on the reading and on the art. **The art corrected one rule on the
way**: a window's background that is a plain picture keeps its own size at the window's
corner and is not stretched - no window built before had one (`interface.md`, section 3).
**A land battle - `landcombat.md` - is the least checked thing here: read out of the
original, tried with `--click` and with `OpenHOI3.SaveCheck battle`, and set against
nothing.** No save had a battle in it then (several have since, `savegame.md` section 7) and the original's rolls cannot be made again without its generator's whole state, so its
figures rest on the reading alone. The review in play covers five things:
a week for two like divisions "seems right", an attack delay stops all movement but the walk
into the province attacked, occupied ground is striped (`map.md`, section 10), units that
attack together fill the front until the width is used, and one that joins later waits in
reserve and comes up by its chance. The order the first hour puts units on a front in, and
the score between two reserves, are still the reading's alone. Only
land units fight. Fifteen things bear on a unit each round - the ground, a river, forts, the
night, experience, being dug in, crowding and the rest (`landcombat.md`, section 4) - and
`CCombatModifiers` is where those that wait will go: shore bombardment and
the others listed there. **Each side picks a tactic** out of `common/combat_tactics.txt`
(`landcombat.md`, section 11), and with a battle's leader not built it is nearly always the
plainest.
**Reading for this corrected the fact base twice**: the weather
and the night are against a unit's attack and leave its defence alone, and of a tactic's two
numbers the one written down as what counters it was its own. There was no weather yet (`weather.md`),
and at the time no diplomacy and no AI, so a war was given with `--war=GER:POL` and the enemy stands
still.
**A battle on screen - `combatview.md` - was built from a reading, checked with `--click`,
and then set against three screenshots of a battle in a reference game; ours was reviewed in play
and found good, with one thing asked for: opening a battle's window does not move the map**
(`docs/compatibility.md`, entry 8). It shows the marker - a land battle's alone, and from its
fourth hour - the row in a unit's panel, the window. Its upper half lies on the original's to
within a pixel, after the screenshots corrected four things about how the interface draws,
all measured and none read (`interface.md`, sections 5 and 7): **a progress bar's picture
is drawn upside down** - one of the unit panel's two bars had been the wrong way round
since it was built - **a turned flag turns about its own middle** where a turned bar turns
about its corner, **a round shield cuts its flag to a disc**, and **a name too long for a
`fixedsize` box ends in three dots**. The number on the marker, the bar and the marker's
colour are one figure, the attacker's share (`combatview.md`, section 6), and it read 6 on
the original's screenshot and on ours for the same kind of fight.
**The supply network - `supply.md` - is the best checked thing read out of the original
here**: which depot every province draws on, worked out from areas, groups of areas on one
side and a score, agrees with three savegames province for province - and the original
was then watched moving the depot of Manchukuo and Korea as one Korea and the other were released,
and the score gives each state seen (`supply.md`, section 9). **The
original takes some days to group a released puppet with its master and this does it at
once**, because the network here is made whole each time it is asked for - kept so by
decision (`docs/compatibility.md`, entry 9). The account of the original's behaviour given before
the reading - a puppet is in its master's network unless the two do not touch, allies keep
their own - was read exactly so. The areas it makes are also what home production, the
`overseas` modifier and the placing of a unit ask, each of which had guessed at them.
**The daily pass - `supply.md`, sections 11 to 17 - is the second of supply's three pieces,
and it reproduces the original's own figures**: with a save's units,
laws and production, a day, the filling of the provinces and a day give 184 of 234 networks
the same in every province and every figure the save keeps, Germany's 245 provinces and
Sweden's 210 among them (124 before the convoys, 171 before what leaders do to a unit's use). **It is written to do what the original does step for step, its oddities with it** -
the order its sort leaves equal provinces in, a share that stays cut, fuel tested by today
where supplies are tested by yesterday - because who goes short on a full road is decided by
nothing else; do not tidy them. A unit draws on the province it stands in, a marching unit
takes fifteen days of supplies with it, and a day's supplies and fuel are made where the
factories are and travel to the stockpile a province a day. **A new game fills its provinces
when it is made**, which takes about two seconds, between the two days it runs before its
first hour.
**Those two days - `tick.md`, section 6 - were built and are checked like for
like**: a new game runs what the original runs as a game is entered - a day, the filling, a
day, a month's pass, one hour, with the clock standing still - as `CTick.RunFirstDays`, and
all of it with `IsBeingMade` set, which is the original's "no game is running yet": a
brigade may then have its own figure of organisation and nothing else, the month decays
nothing and a convoy is manned for nothing. Given the laws Germany's days were run under,
it is the start save's Germany brigade for brigade and good for good, supplies 0.030 apart.
**A plain new game is not the original's first screen and is not meant to
be**: there the AI has changed laws by then, and here the player keeps his history's
(`docs/compatibility.md`, entry 6) - so nothing holds a reserve down before the first hour
played does, and one sent to attack before that hour fights above its ceiling. Decided on
that: "The two days for the brigades is ok for now. Maybe it comes up again
later" - leave it. **The savegame tool's older checks load a game with `firstDays: false`** and
reason from day nought; leave them so, they are how each rule was pinned down.
**Convoys - `convoys.md` - are the third piece, and the best checked
thing here after the network**: a new game's convoys are the start-date save's, all 261 -
the same runs, the same way province for province, the same transports and escorts on each,
the same free ones for every country. So the route search and **its heap, down to which of
two equal entries comes out first**, are the original's, and so is the order of an area's
harbours - **largest naval base first**, which is what "an area's first harbour" means
everywhere; do not tidy either. A convoy lands in harbours and the daily pass carries it to
the depot; what cut-off land yields waits in its block's largest harbour. **Everything lying
in cut-off land is moved there each day, and a province's pool is also the stockpile of any
country whose capital it is - so the goods of a country that does not exist are shipped to
whoever holds its capital.** That is the original's, shown by the save, and the decision
was to follow it; it was first built with the yield in a pool of its own
and the harbours' money came out wrong. With it go two more things the save bore out:
consumer goods and supplies are charged whatever the stockpile holds, and a day ends by
holding every good in a land province between nothing and 99999. Nothing attacks a convoy,
none was built until the convoy lines (`convoylines.md`), and trade and lend-lease have none. **The supply map mode - `supplymap.md` - was read branch by branch and
looked at once with `--mode=supply`**; the button `mapmode_8` by the minimap turns it on (`minimap.md`), and
the tooltip of the province under the mouse carries the original's lines. There is no
intelligence, so it shows the player's own land. Supply was reviewed in the
game and nothing was raised against it.
**A battle at sea - `navalcombat.md` - is the first of five pieces air and naval combat was
cut into, and like the land battle it was read out of the original and set
against nothing**: no save had one then. **The cut is this project's and has not
been decided on** - the go-ahead was given, not the how: fleet against fleet; a fleet's missions with the
raid on convoys; the battle in the air; bombing; and all of it on screen. A fleet at war looks
each hour at the first enemy fleet in its sea province and rolls to see it; each ship then
stands at **a distance of its own**, picks a target by its side's positioning, shoots, and
closes or opens the distance; a side whose ships average under one organisation has lost and
runs for its port; and a battle nobody loses ends when an hourly roll has set the fleets
counting and passes again. **It is written to roll in the original's order, its oddities
with it** - a ship that has lost the enemy shoots at its own side seven times in a hundred,
and the walk that picks which friend ends on the side's last ship; a transport, having no
target, runs in at full speed; a crowded fleet's own penalty leaves it hardly ever finding a
target at all - do not tidy them. **An idle fleet of a country nobody plays starts no battle**,
which is the original's and is why `CGameState.Played` exists; with no AI the enemy's fleets
never leave port, so `--sail=ENG:10531` sends one to sea for a trial by hand. There were no
leaders in it at first (`leaders.md`, section 10). Reading for it corrected the fact
base's record twice.
**The sea battle on screen - `combatview.md`, section 10 - was built from a
reading and checked with `--click`; it was reviewed in play the same day - "The sea battle
window looked perfect"**: the land
battle's row and window, the window with halves of its own (`CNavalSideView`,
`CCombatShipEntry`) - each side's positioning and a list of its ships, **each ship's picture
standing along its row by the ship's distance**, forty and more at the far end. No picture of
the original's was measured against it, so it has a review by eye and no measurement. **It had the
land battle's marker on the map when it was reviewed, and has none now**: the marker is a land
battle's alone in the original, and from its fourth hour (`combatview.md`, section 8) -
found later that day, reading for the air side, which corrected a sentence of the fact base.
**That has not been raised for a decision**; `CCombatViewText.HasMarker` is the one place that says so.
**A fleet's missions - `navalmissions.md` - are the second piece and,
like the battle, read and set against nothing**: reserve, patrol, intercept, sortie, the raid
on convoys and their escort; **transport and invasion are built** with carrying (`transport.md`).
The order set at the time was fleet missions first, then the combat screen, then the new
game's two days - so the sea battle's marker and window came
next, ahead of the air, and the new game's two days after them; all three are built. A mission is an order asked
every hour whether it is still going, and that asking is where it does everything; all of
them send a **player's** fleet too worn for its stance to the nearest harbour, and nobody
else's. **A raid on a convoy is a battle**: the convoy's two counts become a throwaway fleet
of `destroyer`s and `transport_ship`s and five rounds of the sea battle are fought on the
spot, the raider shooting with `convoy_attack`. **Six things in it are the original's and
look wrong, and are built so - do not tidy them; `navalmissions.md`, section 12, lists them,
and the decision on them is "All those things are correct, and they may
be bugs, but thats ok"**: an order that has told its fleet to return to
base never takes that back, so **an interceptor goes out once** and then lies in port under
its order; **a patrol sinks convoys** every twelve hours like a raider; a sortie ordered
from anywhere but its base is left with a path that does not begin where it is. **How well a
country knows a province is read whole** (`docs/mechanics/intelligence.md`):
made again once a day - 9 for the holder and its friends and for a foreign unit's owner on land,
2 at sea and 9 for a patrol shadowing somebody, 3 and more on the land beside, and radar - and
**raised at the end of every hour for the provinces units left or entered**, which is how a
fleet in port sees without rolling. The view at first had been that it
is daily, before that hour's raise was read; once it was, the decision was "Keep it as read."
There is no AI, so `--mission=ENG:patrol:10531` gives a country's fleet a mission for a
trial by hand. Reading for it corrected the fact base's record five times - the plainest
that the raid's caller the record had under the raid order is the patrol's.
**The battle in the air - `aircombat.md` - is the fourth piece, read
out of the original and set against nothing, and it has not been reviewed in play**:
air superiority and the intercept as missions (`CAirMissions`, `CAirSuperiority`,
`CAirIntercept` in `Sim/Missions`), and the air battle (`CAirBattle`, `CAirFire`,
`CAirModifiers`, `CAirRetreat` in `Sim/Combat`). An air mission is an order asked every hour
whether it is still going, and outlives its sorties: home under "return to base" the unit
flies again until the order's end hour. Air superiority goes round the mission's provinces
and flies one province ahead of the strongest enemy air unit it knows of; the intercept waits
at its base, watches two steps around its provinces and turns for home once it has caught
its target. **Anything in the air may be fought; a unit sitting at its base only by a unit
under one of the two orders, and only while it is itself fit to fly** - which corrected the
fact base, whose record had both orders needed everywhere. A battle is four hours of each
wing firing its `air_attack` in shots at one wing it keeps to, and a unit out of one starts
and joins no other for an hour **while it stays where it is - its first move ends the wait**,
which the reading for bombing corrected. **Eight things in it are the original's and look odd, and are built
so - do not tidy them; `aircombat.md`, section 9**: a beaten unit beside the sea flies out to
sea and not home, a worn unit at its base cannot be attacked and yet takes off every third
hour, a wing's defence and its `air_defence` do nothing, a critical hit multiplies the
strength alone. Settled: that the defence does nothing is "a bug
in the original", and of the others raised then, "Just note them" - none is to be mended
unless the user says so. **What a country knows of a province was read in part for it, and whole
later** (`Sim/Intelligence`, `docs/mechanics/intelligence.md`): 9 for whoever holds it
and their friends and for a country with a unit on its ground, 2 with a unit in its water, the
land beside at 3 or more, grants and radar; nothing draws a fog of war. **A mission's area is a list of provinces that comes with the order**, and the air
orders window makes it - **built whole, read out of the original, tried with
`--click`, and it has not been reviewed in play** (`fleetsandair.md`, section 4;
`aircombat.md`, section 2): four shapes (`CAirArea` - point, region, circle, cone, the cone's
arc in single precision as the original works it), three sliders, a right click on the map
that aims a circle or a cone and moves a point or a region, shift that adds, the boxes of the
hours, two dates held to the defines' and "continuous", the ladder that ticks the first row,
what the window keeps for the next, and the map coloured by the unit's reach while it is up.
**Nine things in it are the original's and look odd, and are built so - do not tidy them**,
the plainest that **the air window's priority is never sent**; the worklist's *Next up* lists
them. Regions are read from `map/region.txt` for it (`CRegion`, `CRegionReader`). With no AI,
`--mission=GER:airsuperiority:1928` gives a country's air unit a mission for a trial by hand,
and `--select=Luftflotte II` selects an air unit no click can reach at its base outside the
air map mode.
**The air battle and the bombing on screen - `combatview.md`, section 11 - were built
from a reading and checked with `--click`, and they have not been reviewed in
play**: the land battle's row in a unit's panel and its window, with a third kind of half
(`CAirSideView`, `CCombatWingEntry`, and `CAirCombatText` for what they say). A side's list
is its wings; **the bombed side of a bombing lists first what of the province the first
bomber's mission bombs** - each building, what lies there of a good, what is made of one -
each with a bar of what is left. A bombing's window stays up with nobody on the bombed side,
and its retreat button sends an air unit where a beaten one goes and leaves it no order
(`CFallBackCommand`). **Neither has a marker on the map, and that is the original's**: it
shows them only once they are over, as icons in its air map mode, counted from a list of
finished battles - both built since.
**The air map mode - `airmap.md` - was built, read whole out of the original,
tried with `--click`, and it has not been reviewed in play**: grey, green where the
player's intercepts reach and red where its air superiority does, the sea too; a ring of range
round each of its air bases for each range of aircraft there, drawn with the original's
`map/Sector.dds` and coloured red to green by strength as its `circle.fx` does; the air bases
and anti-aircraft guns as large pictures by their level, **the large air base asked before any
counter on a click** - how an air unit at its base is picked there; and the three icons of the
week's air battles and bombings (`CAirMapColours`, `CAirMapIcons`, `CAirBaseCircles`,
`CAirMapText`, `src/Map/CAirMapLayer`). Under it, **`CCombatHistory`, the list of finished
battles, which keeps a week**: every battle of every kind goes on it as it ends, each side
named by the first of `CCombatSide.Standing` - the countries still in the fight, made again
from the units left whenever one is taken off, so a beaten side is named by nobody; do not fold
it into `Countries`, which keeps every country a side fought as. **Four things in it are the
original's and look odd, and are built so - do not tidy them; `airmap.md` lists them**: its
colours are made when the player's fighter orders start or go and not each day, a count of
battles is a signed byte, a beaten side is named by nobody, and an air base the player knows
little of is drawn at the size of a level 1. Its colours' alpha, which the original's shaders
use in a way not read, is laid over the ground turned grey - ours.
**Leaders - `leaders.md` - were taken up and cut in four, the cut this
project's: who they are and who commands what; how far a command reaches; what a leader does
in a battle; and the window he is chosen in. The first is built, read whole out of the
original, and it is the original's unit for unit**: the start save's 1555 unit leaders and 101
countries' lists of leaders in service all agree (`CLeaderCheck` in the savegame tool's
start-date run). `history/leaders` and `common/traits.txt` are read (`CLeaderReader`,
`CTraitReader`); a leader's history is folded to the start and his experience raised to his
skill's floor; every leader with a rank is put in service as a game is made, and others on
the day their history first gives them one, at rank 1 (`CLeaders`, `Sim/Leaders`). **Every
unit with no leader is given the best free one of its country**, in the order the units were
made: skill and one in thousands, a set amount for each trait effect that suits the unit, the
first of equals winning, and a land unit taking only the exact rank of its level. A unit put on
the map or joined gets one the same way while the country's `AutoAssignLeaders` is on. The
panel shows a unit's leader, in red without the rank, and his portrait; the counter keeps the
unit's name (`docs/compatibility.md`, entry 7). **The second piece, how far a command
reaches, is built too, read whole and checked against the same save** (`leaders.md`, section
8; `CCommandReach`): a headquarters reaches in full within its first brigade's radio times the
`RADIO_*_LEADER_DISTANCE` define of its level, the radius over the distance out to twice
that, and nothing beyond, the links multiplied up the chain; a trait comes down the chain
halved at every step. The army's commander adds his skill by his reach to every brigade's
organisation ceiling - all 764 brigades under one agree with the save, 142 did - and the
army group's takes a twentieth a point off what a unit uses, with the leaders'
`supply_consumption` traits. **A new game's stockpile is reckoned before its leaders are
chosen**, as the original does it, so `CLeaders.SetAtStart` puts on only the files' leaders and
`CLeaders.AssignAtStart`, called after `CStockpile.AddUnitGoodsAtStart`, chooses the rest; keep
that order. The panel's radio icon and a broken dark red line on the map show a unit out of
range, checked with `--click`. **Distances here are the game's kilometres, which are
quarters of a map pixel** - the same measure as an aircraft's range: a corps reaches 200 km in
full, an army 400, an army group 600, a theatre 2000. **Each rank's skill does one thing of its
own**, as set out (`leaders.md`, section 8): a division's combat
efficiency, a corps' chance of bringing up a reserve, an army's organisation, an army group's
supply use, a theatre's stacking penalty - the division's, the corps' and the theatre's in
battle. **The third piece was cut again, this project's cut: a land battle - built,
`leaders.md` section 9, `CCombatLeaders` and the leader terms through
`CCombatModifiers`, `CFrontLine`, `CCombatDamage`, `CAttackDelay` and `CMovementSpeed`, read
out of the original and set against nothing as the land battle is - then sea and air, built
the same day (`leaders.md` section 10, through the `CNaval`, `CAir` and `CBomb` classes of
`Sim/Combat`), then the experience and traits a battle gives, built the same day too
(`leaders.md` section 11; `CCombatExperience` and `CTraitGain`).** A unit's leader's bonus is
gated whole on his rank and skill, so an unled unit gets none of its commanders' offence or
defence traits; a side's leader is its highest ranked, first of equals. At sea and in the air
the bonus has no trait in it, and **a unit's own leader also draws a fleet up, picks targets
and finds ships for bombers whatever his rank** - `CCombatLeaders.UnitSkill` and not
`Bonus`; eleven traits come in there (`leaders.md`, section 10). Two technology figures went
in with the admiral because they sit in the same lines: `targeting_chance` and
`targeting_choice`. The aggressiveness a tactic is picked with is the leader's unit's, by the first plan or setting of its own from it upward (`unitpanel.md`, section 9). **Experience comes only from battle, in each unit's own hour** - `CMovement.RunUnitHour`,
after its order - and rolls a die of the game's own generator there, so a battle's rolls hang
on it; keep it in that place. **A trait is earned by hours banked at the head of each side's
fire and counted when a unit leaves a side** (`CCombatSide.Remove`, which takes the state for
it) **and at the battle's end** (`CCombats.Finish`); a tactic's `trigger` and a gainable
trait's are one class now, `CCombatCondition`, read by `CCombatConditionReader`.
`CLeaders.SetLeader` takes the original's two flags - throw away his banked hours, cost the unit
organisation - and **only a player's change of leader passes them**; the choosing passes neither.
**The fourth piece, the window a leader is chosen in, is built too** (`leaders.md`
section 12; `CLeaderSelectionPanel` and its rows in `src/Screens`, `CLeaderWindowText` and
`CLeaderTraitFilter` in `Interface/Screens`, and four commands), **read out of the original,
tried with `--click`, and reviewed in play: "Everything looked good
with the leaders"**, with each side's leader in a battle's window.
**Tooltips - `tooltips.md` - were taken up next, and the mechanism is built:
read out of the original, tried with `--click`, and it has not been reviewed in play.** One
box, `core.gui`'s `ToolTip` (`CTooltipBox`), on a layer over everything; each frame
`CTooltips` asks the element under the mouse - a `CGuiObject`'s `Tooltip` - or over the map the
province (not built: `MapTooltip`), adds a button's shortcut line, and shows a tooltip's
delayed half under a line of fourteen dashes once the mouse has been still past the next whole
second of the clock; the box hangs 64 below its element's corner, stands on it in the lowest
fifth of the screen, and is kept inside the right and bottom edges only. **No `.gui` file of
the original's or of BlackICE's sets a tooltip of its own** - every tooltip is a screen's code,
chosen by the element's name - so what each says comes screen by screen, in the order the
worklist's *Next up* gives. `--click` takes `m460,40` to move the pointer
without clicking and `w2` to wait two seconds, which a delayed half needs, and
`d560,140>760,340` to drag - **a window whose file says `moveable` is dragged by the left
button held anywhere on it but on a button, a scrollbar or a list** (an
account of the original's event window; `interface.md`, section 7).
**The map's tooltip is built too** (`tooltips.md` section 7, `CProvinceTooltip` in
`Interface/Tooltips`): `ProvinceTooltip_Build` read whole - a selected army's `UTM_*` warning,
the name and owner, the terrain, political, supply and air modes' parts, the distance from what
is selected - tried with `--click`; it was set beside the original and
"the style looks good", and the screenshot of the original has the province's tooltip standing over the
minimap, built since (`minimap.md`, section 6). **The top bar's is built too**
(`topbar.md` section 14, `CTopBarTooltips`): by the element's name, read whole -
each picture a heading with its description delayed, each resource's number its day's ledger,
IC, dissent, diplomacy, national unity, officers and manpower - tried with `--click`, and
reviewed in play: "Looks good". **Four of them end in where a modifier comes from**: a
country's rebuild now keeps every source it adds, in order, the scaled ones as their copies
(`CCountry.ModifierSources`), and `CModifierText` writes them out as the original does, each
kind by its display key and two flags, percent and more-is-better, read for all 107 of the
original's kinds (`CModifierKinds`, `modifiers.md` section 8). **A table's `\n` is a line
break from now on**, made so where localisation is read. Three oddities are kept as read,
`topbar.md` lists them. **The production and technology screens' are built too**
(`productionscreen.md` section 8, `technologyscreen.md` section 9, `sliders.md` section 6;
`CProductionTooltips`, `CTechnologyTooltips`, `CShareTooltips`), read whole, tried with
`--click`, and reviewed in play: "Looks good". **A slider's tooltip is what its share
would do at the slider's position**, before it is sent - the two screens turn a position into a
share in different orders, rounding before or after dividing, and each is kept. An entry window
answers for all its elements through `CGuiWindow.SetTooltips`, **which leaves a text box letting
the mouse through** so that a background button keeps its clicks. **`£` and a name in a text draw
that unit's counter**, the middle of `GFX_counter_` + name (`CCounterIcons`, `CTextIcons`). **Its
last two parts were built later** (`technologyscreen.md` section 9; `CRequirementText`, now `CConditionText`,
`CTechnologyEffectsText`), read whole and tried with `--click`, and they have not been reviewed
in play: why a technology may not be researched is its `allow` block's account of itself, every
condition with an asterisk and its words turned round inside a "none of", **indented as the mod's
DLL corrects the original, by decision - "Please use the fixed logic"**
(`docs/compatibility.md`, entry 10); what levels do is what a first level allows, each unit
type's figures on one line and the country's, all times the level the entry speaks of. Only the
base game's conditions have words yet. **The four builder windows' are built too** (`builders.md` section 11,
`CBuilderTooltips`), read whole, tried with `--click`, and they have not been reviewed in
play: **only the column headers, the step buttons and the designer's combined arms and terrain
speak** - everything else in them is silent in the original too - with the designer's **terrain
summary** worked out from its brigades' adjusters, and **the practical icon** answered by the game
screen before any window, from the key the window keeps on it. **The step of ten is Ctrl**, which
the step buttons' own tooltip says; it was shift until then. The game state now carries the
terrains in their file's order (`CGameState.Terrains`) for the summary. **A scrollbar's end
buttons repeat while held, Shift makes a press ten times as long and Ctrl a hundred** - Shift
by decision, "Its shift."
(`interface.md` section 2, `CScrollbarSteps`), read out of the original after an
account of the original's sliders, tried with `--click` (which holds a button with `t1.5:`, Ctrl with `c`
and Shift with `s`): **each frame counts the whole time held in 0.15 s repeats**, so a held button speeds up
the longer it is held and with the frame rate - the original's, kept. A list box's bar moves a
line a press. **The unit panel's are built too** (`unitpanel.md` section 10;
`CUnitHeaderTooltips`, `CUnitStatusTooltips`, `CUnitOrderTooltips`, `CBrigadeTooltips` and
`CLeaderTooltip`), every entry's routine read whole, tried with `--click`, and they
have not been reviewed in play: **a brigade's summary** names its model and each technology's level -
a level with no text of its own is `Model` and **a year**, the technology's `start_year`,
`first_offset` and `additional_offset` - and **a leader's tooltip** is his everywhere he is
shown. **A text box over a button answers first and leaves the button its clicks**
(`CGuiObject.PassiveTooltip`, opted into by name with `CUnitPanelEntry.AnswerFor`), as the
original's topmost element answers - looked for down through a list's rows too. An idle unit's
order describes itself as nothing, and a headquarters out of reach is yellow, not red - both
the original's. **The deploy menu's and the orders windows' are built too**
(`mapunits.md` section 10, `fleetsandair.md` section 8; `CDeployMenuTooltips`,
`COrdersTooltips`), read whole, tried with `--click`, and they have not been reviewed in
play: a deploy line lists its unit's brigades, a finished fleet's or air unit's nothing;
`accept` says why only while it cannot be pressed; and **both windows' priority buttons say
nothing**, the original asking twice for a name its file does not have - kept. **A battle's are
built too** (`combatview.md` section 12; `CBattleTooltips`, `CBattleUnitTooltips`,
`CBattleRowTooltip`), read whole, tried with `--click`, and they have not been reviewed in
play: the in-game screen gives the window's elements to the window **by their group**, so its
close button alone says `CLOSE` and the modifier icons, carrying their id, say the modifier's
name and description; **the attacker's reserves say their chance of coming up and the
defender's a unit's whole**, and in a battle's row **one fleet's ships run together**, both the
original's. **The leader window's are built too** (`leaders.md` section 13;
`CLeaderWindowTooltips`), read whole and tried with `--click`: a trait's icon says its name and
a line for each effect, and what the window leaves unsaid falls to the unit panel header's
names - so a row's button says "Assign new leader.". A leader's own tooltip says how many he may
command only where he commands a fleet or an air unit, which corrected the unit panel's
reading. **That the original shows them at all the bytes read did not settle**; a
screenshot of the original has a trait's name over its icon. **`@` and a tag in a
text draw that country's flag**, 23 by 11 (`CFlagIcons`); **an occupied province's flags are the
holder's and then the owner's**, which the decompiler shows the other way round and the listing
does not. The supply mode's lines are the original's put together line for line, colours and
the line on infrastructure with them, and the readout of a selected province no longer repeats
them. **Its list is sorted with the original runtime's own `std::sort`, `CStdSort`,
copied step for step** - it is not stable, so which of two leaders of one skill comes first is
the sort's - and checked by running the original's code under an emulator on 1,360 lists; use
it wherever the original sorts with `std::sort` and the order of equals shows.
**Twenty-five things in the pieces are the original's and look odd, and are built so - do not
tidy them; `leaders.md` lists them**: the plainest that an order of battle's leader goes on
whoever he is, that nothing later in a leader's history than his first rank is ever applied,
that a command's reach drops from half to nothing at twice the radius - the one of them raised
for a decision - that `fort_defence` and `surprise_chance` do nothing in a land battle,
`dissent_impact` nothing at sea or in the air, that a raid on a convoy never counts the
hours its raider's leader banked, so `seawolf` cannot be earned by raiding, and that a unit's
portrait opens the leader window where its leader button cannot be pressed.
**Bombing - `bombing.md` - is the fifth piece, read out of the original
and set against nothing, and it has not been reviewed in play**: the eight bombing
missions (`CBombingOrders`, `CBombingMissions`, `CBombingProvinces` in `Sim/Missions`), the
bombing itself (`CBombing`, `CBomberFire`, `CProvinceBombing`, `CAntiAircraft`,
`CBomberModifiers`, `CBombTargetModifiers`, `CRadarCover` in `Sim/Combat`) and the day's
repair (`CProvinceRepair` in `Sim/Provinces`). A unit flies out, bombs a province for four
hours and is told to return the hour after. **A bombing is a battle of its own kind, one to
a province and kept apart from a unit's battles** (`CUnit.Bombing`, not `Combats`): a
division under bombs is not "fighting" and marches as before, and an air unit in one stays
over it. Each wing fires at a target its mission goes for and then **bombs the province** -
whole runs of its strategic attack, never fewer than one. **A building has two levels since
then**: `BuildingMaxLevel` is what was built and `BuildingLevel` what works of it; a
province's modifier is made from the second, "is there a port" is asked of the first
(`CMovementRules.BuildingLevel`, by name, answers the first), and which the remaining rules
mean was not read - the worklist's *Loose ends* says what each was given. **Nine things in it
are the original's and look odd, and are built so - do not tidy them; `bombing.md`, section
12 - and none has been raised for a decision**: a bomber with no leader has a ship on its
list of targets one time in a hundred, ten more for each point of his skill, so strikes at
ships wear the port and hardly touch the fleet; a fleet in port fires its air attack three
times over through its province; a second unit cannot join a bombing of the ground alone;
ground attack goes round its list and weighs nothing, and interdiction flies only at ground
its country sees into - the land beside its own and beside its units, and
what its radar reaches (`docs/mechanics/intelligence.md`). **A carrier's
aircraft are built** (`transport.md`, sections 13.1 and 13.2). With no AI,
`--mission=GER:strategicbombing:1928` gives a mission for a trial by hand, and the orders
window gives all eight - checked with `--click`.
**The province readout under the top bar is scaffolding and shows only for a selected
province** - decided when it followed the mouse: "Very distracting." **Since the province view,
it is put away behind a switch of the debug menu, on Shift and 4** - by choice, mirroring the original's
console on Shift and 3 (`src/Debug/CDebugMenu`); `--click` presses Shift and a key with `K4`.
**The four windows a unit is ordered
from - `builders.md` - have been tried by hand once and never measured against the
original.** That try found seven buttons that could not be pressed in windows every
scripted check had passed, because the checks opened and filled them by name and pressed
nothing: **check a screen with `--click`, which sends the mouse's own events, before
calling it working.** Edit boxes are drawn as their text, and typed into where a screen asks - the save dialog's - as the original's take typing (`interface.md`, section 8; `--click` types with `type:Text`); a dialog's
shields are drawn, the popups' flags. **The two later screens were built from a reading nothing
checked against a running game.** They were tried by hand twice and
what was wrong is mended - the worklist's *Next up* and *Loose ends* say what is left.
**When something on screen is a unit or two from the original, measure a screenshot
against the art and read the routine**; two guesses at where centred text goes were
wrong before the font's own arithmetic was read.
- a mod's windows drawn with Godot scenes of its own, for a week, in an enhanced game: BlackICE's whole interface was
  found in them, window by window; the interface language took their place and the engine's support for them is gone -
  `uilanguage.md`, sections 1 and 22. What came with them and stayed is below.
- a country screen going where it stands: `CGuiWindow.GoInPlace` - `frontendlook.md`,
  section 10; and the technology screen's folders' trees, once made behind the loading screen and kept, made as
  each is opened - `technologyscreen.md`, section 8; `performance.md`, section 58.
  And everything else the declared interface and the map look held and ran for nothing (2026-12-31): from 1,290 MB over the game without them to 235,
  from 12 per cent slower at the top speed to 2, from 7.5 seconds longer to load to 4 (`performance.md`, section 58).
- the intelligence screen's country list keeping its rows between fillings -
  `espionagescreen.md`, *Ours*; and a window hidden by its own flag not processed, so that holding the interface while
  hours run passes over the hidden screens (each hold some 70 ms down to 4-7) - `tick.md`, section 2.
- the theatres screen's list of forces keeping its rows between theatres - `theatresscreen.md`, section 9.
  Choosing BlackICE's Italian supreme command took about twenty milliseconds and now one to three.
- the developer switch `--combat=land|naval|air`, bringing up the window of the game's first battle of that kind
  (above `RunDeveloperArguments`).
- the unit panel going in place as the last unit is let go, a card let go by `Leave` freed once it has gone
  (`frontendlook.md`, section 8), and a brigade row's
  model level written once an hour instead of every frame - the panel's steady allocation, some 22 MB a second with a
  division selected and a collection about every second, back to what the game makes with nothing selected
  (`unitpanel.md`, *Ours*).
- the Wiki's window coming in and going by a mod's `window_motion` for `openhoi_wiki` - `frontendlook.md`,
  section 8 (`CImGuiWindowMotion`). First used by BlackICE: it rises and fades in, and sinks away.
- the statistics and strategic warfare screens drawn once behind the loading screen - `frontendlook.md`, section 10;
  a ledger page's title without the page (`CLedgerPages.Title`, tested against the built pages).
- a list of entries' own heights scrolled in part, `CGuiListBox.ScrollFrom` - `frontendlook.md`, section 10;
  and the reorganise window let go by `Leave`. First used for BlackICE's unit panel, which keeps its head in view over
  its brigades and the units under it.
- event windows and message popups of a mod's look - `events.md`, section 10; `messages.md`, section 4: the option a
  playback took marked by `chosen`, both kinds waiting for their way out.
- the loading slideshow carried on through the main thread's work;
  the options' Controls tab's interface sway and camera lean; the leant camera turned as it goes east or west -
  `frontendlook.md`, section 2; `gameoptions.md`, section 3; `mapdraw.md`, section 9: `CLoadingScreen.Breathe`,
  `CMotionRow`, `CInterfaceMotion`, `turn_sway` in the map look.
- native pages docked in a screen's or the top bar's window - a page's `dock` and `Act` -
  `nativepages.md`, section 7. First used for BlackICE's utility made native: the national focus, war exhaustion and
  IC days on the top bar, the focus card in politics, the industry card in production, the research efficiency, the
  readiness in theatres and the BlackICE window behind its key; the Insert key's pages kept as they were.
- a mod's own screen among the country screens - a native page's `screen`, `CModScreenView` -; a window's
  tooltips standing over the minimap's corner as a province's -
  `nativepages.md`, section 8; `frontendlook.md`, section 10. First used for BlackICE's BICE screen and tab.
- a mod's screen opened by a key of its own (a page's `shortcut`, F9 for BlackICE's) and a docked page told the
  country the open screen is about - `nativepages.md`, sections 7 and 8. First
  used for BlackICE's puppet focus in the diplomacy's dossier.
- the leader window's rows made over a few frames, its filter's after (355 ms held to about 60 on BlackICE's Italy), its
  going played as it closes - `leaders.md`, section 12.
- a window of orders leaving as it closes, so that its going plays - `fleetsandair.md`, section 4.
- the political map mode told to the map's effects as `OpenhoiPolitical`, so a mod's look can be kept to it -
  `mapdraw.md`, section 9. First used for BlackICE's map look: every other mode drawn as the original's, its border lines
  back.
- a battle's sounds muffled with the music behind a hushing window - `frontendlook.md`, section 8.4.
- a save chosen in the lobby read on a thread of its own, the lobby drawing on and a mod's window told -
  `frontend.md`, the lobby's tabs. First used for BlackICE's lobby: the map veiled, a plate naming the save.

- **Battle plans: the pen's short strokes and its cost**: the pen takes every mouse
  event and runs on to the release, a tap leaves a dot; plan objects set their materials only on a change and a copy off
  screen is hidden - 149 pen lines went from 3.2 ms a frame to 0.2. `docs/mechanics/battleplans.md`, sections 9 and 11.

- **A mod's opening event**: `opening_event` in `game_start` names an event fired for
  the player once a new game has opened, the camera come down - posted as the player's command, never for a save loaded
  or a playback. BlackICE's welcome. `docs/mechanics/frontendlook.md`, section 3.

- **The front-end look's review fixes**: a save read for the lobby is let go when the
  lobby has shown another world or been left meanwhile, and the bookmarks, tabs and Back wait for it; the Wiki's and a
  video's off-screen maps give a mod's look the political flag and none of the live game's fog, selection, fronts, night or
  fields; a window's goings counted and its timers safe on freed windows; the panels' carriers, hidden
  windows left unprocessed and the battles' world bus only under a mod's windows or hush - a faithful game built as before;
  the opening event fired in a recorded game and, between machines, by every player on the game the host sent at its
  first frame (a new line `N`); and smaller costs taken off the frame. `frontend.md`, the lobby's tabs; `mapdraw.md`,
  sections 7 and 9; `frontendlook.md`, sections 3 and 10; `multiplayer.md`, its lines.

- **The interface language, stage 0**: a mod's windows declared in its own files,
  `interface/openhoi/ui/**/*.ui` in the Clausewitz syntax - tokens, themes and densities, styles with layers and states,
  containers laid out by Clay's passes and the flexbox loop, a value's `change` - read and checked at load
  (`lib/OpenHOI3.Content/Ui`), resolved, laid out and turned into a display list with no engine
  (`lib/OpenHOI3.Interface/Ui`), drawn by the client's surface over the original's elements, still found by their names
  (`src/Ui`); materials in a shading language of the mod's, `.shade`, checked and written into Godot shaders, a refused
  one caught by a sentinel uniform and worded by a logger; reload on save (`--uiwatch`), an inspector (Ctrl+Shift+U),
  `--uicheck` headless; and `tools/OpenHOI3.UiCheck`, every window laid out on ten screens under every theme and
  density with no window. It replaces a mod's Godot scenes, which go at its end; with no `interface/openhoi/ui/` nothing
  changes. `docs/mechanics/uilanguage.md` (the spec, its section 24 for how each piece was built), `docs/uicheck.md`.

- **The interface language, stage 1's first two proofs**: BlackICE's yes-or-no dialogs
  and its leader window declared in `.ui` files, their scenes and generators gone. Windows' ways in and out, veils over the
  whole interface, presses, shields, gliding lists with rails, windows a screen puts in another, facts, icons as meters;
  windows laid out once seen, drawn once behind the loading screen, long lists freed by steps. `uilanguagenotes.md`.
- **Stage 1's third proof**: the Diplomacy screen declared, at two densities, switched live
  from the Video options with the screen open; its fourteen scenes and their generator gone. Places a screen puts elements in,
  `states_of`, swept rules, tooltips aside, windows prepared at load, native pages docked in a declared window, a figure's
  range, `ui_theme` and `ui_density`; and a group that leans in perspective, pressed where it is drawn. `uilanguagenotes.md`.
- **Stage 2's first family**: the event windows and the message popups declared, the
  election's result with them, at two densities; their four scenes and generator gone. Windows that are cards of one deck,
  raised, put back, taken out to stand beside it and put in again, and dragged as one;
  grips; containers that scroll; a window shut into a line as it is answered or opened out of its strip; a node's own
  animation; the mod's own sound files; an event's photograph drawn as a layer. `uilanguage.md`, sections 11.8 and 24.
- **The in-game interface in the interface language**: one plane leaning with the map's camera, its windows, the
  panels and the minimap on it, pressed where they are seen; windows beside a named part of another; a style given its sign or
  hue by the node; wells lit whatever in them is pointed at; figures rewritten where they stand and rolled at every speed; lights
  that swell with nothing drawn again; a native page's data, keys that open screens and pages; the tooltip's ground a style.
  `uilanguage.md`, sections 7, 9.3, 13, 14, 15.3 and 24; `topbar.md`, section 15.
- **The politics screen in the interface language**: a scroll that holds and cuts the engine's own elements, lists as high
  as their rows, text in columns, a colour and a flag taken from an element, a ring that answers the pointer, a veil and a height
  for a window inside a window; what the country screens share in one file. `uilanguage.md`, sections 9.4, 10.2, 10.3, 13, 16 and
  24; `politics.md`, section 11.
- **The intelligence screen in the interface language**: the names of windows put in one page each their own, leaning blocks,
  colours too dark to be seen lightened, the parties' shares as facts; BlackICE's page, its target and its rows, its ten scenes gone
  ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), *Found while building Intelligence*; [`espionagescreen.md`](mechanics/espionagescreen.md), *Ours*).
- **The theatres screen in the interface language**: flags and counters in a text's line, a state for a list's odd rows, windows put in
  a window inside another, a live switch that leaves what is hidden for later; BlackICE's page, its theatre and its rows, its six scenes gone
  ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), *Found while building Theatres*; [`theatresscreen.md`](mechanics/theatresscreen.md), 9).
- **The technology screen in the interface language**: a view that enlarges and moves what it holds, sliders drawn by styles,
  pictures cropped and shaded where they are fitted, two of the engine's materials; BlackICE's page with its home, its trees, its queue and its sliders,
  its nine scenes gone ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), *Found while building Technology*; [`technologyscreen.md`](mechanics/technologyscreen.md), 8).
- **The production screen in the interface language**, the last of the country screens: a value marked on a slider, a text's lines in pairs, the
  mod's words on a button; BlackICE's page, its four build windows with their tables, its dialogs and a search over the ports, thirty-two scenes gone; the
  screen's figures asked again only as the game moves ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), *Found while building Production*;
  [`productionscreen.md`](mechanics/productionscreen.md), 9).
- **The province view, the battle window and BlackICE's three automatons in the interface language**: one layout for both sides of a battle on
  land, at sea and in the air, a building's sign lifted off its picture by a material of the mod's, the Sliders AI and Trade AI out of the original's khaki;
  seventeen scenes gone; a province with no picture of its own no longer shows the last one's
  ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), *Found while building the panels at the screen's side*).
- **The unit panel, the order of battle and the cards in the interface language**: a list whose first rows stay while the rest scrolls as one,
  windows that go to a new place or come up beside a row, rows made as they come into view - a theatre of 566 units chosen without a held frame -, their figures asked
  again only as the game moves; thirty-three scenes gone ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), *Found while building the unit panel and the order of battle*;
  [`unitpanel.md`](mechanics/unitpanel.md) and [`oobbrowser.md`](mechanics/oobbrowser.md), *Ours*).
- **The orders windows, the statistics and the strategic warfare in the interface language**: a window dragged by its head whose next one comes up where it was
  left, a `table` whose columns stand by what they hold and which draws the rows in view alone, a chart's lines and a ring's palette, words of the mod's for an element's
  tooltip, and offsets below nought read as such - by which the unit panel and the cards came in from too far; nine scenes and their two generators of 2,374 lines gone, and
  the statistics' pages no longer offered to a scene ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), *Found while building the orders, the statistics and strategic warfare*;
  [`statistics.md`](mechanics/statistics.md), section 4).
- **The options, the multiplayer menu, BlackICE's own pages, the battle plans, the Strategic Effects and the go-to box in the interface language**: a container's
  content repeated for every entry of a page's data, actions that set a fact or ask the page, a slider of the mod's own, a window over all else in what holds it; keys
  that stand in columns, a list of uneven rows, the tool in hand said of its key; BlackICE's pages working out in their Lua all they show; and, found on the way, a bar's style
  drawn twice, lines too thin for a small canvas, a window inside another that could never come narrower, a flag left at the sprite's small shield, a picture that would not
  be smaller than its file; thirty-six scenes and their three generators of 3,043 lines gone ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), its last three parts;
  [`nativepages.md`](mechanics/nativepages.md); [`battleplans.md`](mechanics/battleplans.md), 9; [`strategiceffects.md`](mechanics/strategiceffects.md), 8).
- **The attach list and the victory conditions in the interface language**, the last windows of the game itself on the `.gui` files' look: each headquarters with its rank,
  its province and how far it is, its rows made as they come near; the three factions' tallies with how many win, and the day a condition was met
  ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), its last part; [`attaching.md`](mechanics/attaching.md), 2; [`endgame.md`](mechanics/endgame.md), 5).
- **The battles' markers, the end screen and the loading screen in the interface language**, the last of stage 2: a `marker`, made for each battle and kept on its place
  by the engine whatever the map does; a screen whose columns rise with everything in them, its points run up and its bars filled; a window of the engine's own, up before anything of
  the install is read, its line typed in and its blocks lit hot. Their scenes and their two scripts are gone; what is left of the scenes is the front end's
  ([`uilanguage.md`](mechanics/uilanguage.md), 11.7, 11.9, 14.1 and 24, its last part; [`combatview.md`](mechanics/combatview.md), 8; [`endgame.md`](mechanics/endgame.md), 3; [`frontendlook.md`](mechanics/frontendlook.md), 2).
- **The lobby in the interface language**, stage 3's first half: its two slabs leant towards the player with all that stands on them - the lists, the chat typed into, the options' windows - pressed where they
  are drawn and swaying with the map's camera, for which a leaning group became a plane of its own; its coming in and its going under the lightning declared beside it. Its scenes and the last of the scripts that wrote scenes are gone
  ([`uilanguage.md`](mechanics/uilanguage.md), 14, 15.3 and 24, its last part; [`frontendlook.md`](mechanics/frontendlook.md), 3 and 7).
- **The game menu in the interface language**: its five entries, the save dialog and the message settings, three pages on the options' slab over a veil that covers the whole screen, coming and going by their own
  declared ways; its baked pictures' place taken by text. With it, for every declared window: a typed line in the middle of its field, a checkbox's own words, and no shortcut answered by a window on its way out
  ([`uilanguage.md`](mechanics/uilanguage.md), 10.3, 14 and 24, its last part; [`ingamemenu.md`](mechanics/ingamemenu.md), 2).
- **The main menu in the interface language**, and with it the last of BlackICE's Godot scenes gone: the bar lying back with sections that stand up off it, by the pointer or the arrows, the searchlights and the snow as
  shaders of the mod's, the guns as effects of the engine's, all of it on the city's picture as that creeps in ([`uilanguage.md`](mechanics/uilanguage.md), 13.2, 15.1, 15.3, 16 and 24, its last part).
- **The windows left on the old look in the interface language, and the colours made the theme's**: the six windows of a diplomatic action, unit deployment, the map modes' list and legend, the restructure
  window, a playback's bar, the chat, the console, the notices and the small rows inside windows already done - every window of the game but the credits; their screens tell what is chosen and give them
  their own way out; a box and a list laid by what a declared entry comes to. And every colour written out in BlackICE's window files a named token of its theme
  ([`uilanguagenotes.md`](mechanics/uilanguagenotes.md), its last part).
- **The declared interface in small windows**: a mod says how far the canvas may be shrunk, a window under that having a smaller canvas; a density may begin from another, be had by itself on a
  narrow canvas and be kept from the options, whose choice "by the screen" is gone; the window resized in play both ways. BlackICE is played at 1024 by 768 on a canvas of 1365 by 1024, its pages over the whole
  width. With it, a picture's frame bound in a style followed as it changes, and steps of `--click=` that size the window, save a picture and press an element by its name
  ([`uilanguage.md`](mechanics/uilanguage.md), 8.3, 18 and 24, its last part; [`uicheck.md`](uicheck.md), 3).
- **The user's review taken to every screen, begun with Diplomacy**: what the shared rules of BlackICE's look wanted of the interface language - a list's `gap` and `border`, a box
  whose elements are whole and scrolled, a text element's own words, sentences tidied, a patch on a window inside another - and what the diplomacy screens now tell a declaration of
  ([`uilanguage.md`](mechanics/uilanguage.md), 10.3, 13.3 and 24, its last part).
- **A declared interface's tooltips**: where a mod has the tooltip's box in a style of its interface language, a line drawn in place of the dashes, the theme's colours in the text, and none higher
  than half the screen, or the share a theme gives, the rest scrolled with Alt and the wheel. In every declared window the words that are drawn cut say the whole of themselves under the pointer, over whatever else is
  said there; a picture, a figure or a row may have words of the mod's without taking a press from what it lies on; and a key may say why it is off. With it, steps of `--click=` that write what the tooltip says,
  what on screen says nothing and which words are cut ([`tooltips.md`](mechanics/tooltips.md), 3, 5 and 8; [`uilanguage.md`](mechanics/uilanguage.md), 10.3 and 16).
- **The zoom's motion, and what held the frames at speed**: the wheel turned fast and to and fro moves the camera by one speed that changes evenly, each notch sized by the height wanted,
  the map's point under the pointer staying there through the zoom and the lean; the interface held for the hours in under half a millisecond again; no event's card made while another is shut. With it, the steps
  `wheel:` and `cam:` of `--click=` ([`mapdraw.md`](mechanics/mapdraw.md), 9; [`performance.md`](performance.md), 50).
- **The player's movement of the map wins over a zoom**: from the first frame of an arrow, the screen's edge, a drag, the minimap or a Go To the spot under the pointer is let go of, the height easing on about the
  middle; the wheel turned during any of them zooms and leaves the place to it. With it, the steps `edge:`, `middle:`, `centre:` and `also:` of `--click=` ([`mapdraw.md`](mechanics/mapdraw.md), 9).
- **The unit counters on their way**: under BlackICE's map look a counter travels to where it comes to stand - the next province, the side of an order, a battle's side, a fan making room - its pointer turning the shorter
  way and coming out and going in, a counter fading as it comes or goes and answering as it is selected, the arrows, the hierarchy's lines and the battle markers with it; quick, cut as the game runs faster, never
  late at the top speed, asked of nothing in the game; clicked where it is drawn. A selected unit's arrow keeps to the leant ground as the camera moves. The player's box switches it off. With it, the steps `units:`
  and `counter:` of `--click=` ([`mapunits.md`](mechanics/mapunits.md), 13).
- **A second theme can be built and chosen**: a theme has, beside its tokens and styles, materials, effects, animations, pictures and sounds in place of others by their names, the original's colour escapes in its own colours, a pace for every
  motion, the colour its veils go towards, its own scene for the main menu and its own loading pictures; and **grounds**, what its tokens are on some of its plates - dark ink on a light key and on paper - for all that stands on them, no window's file
  knowing of it. Chosen in the options, in the menu and in a game, every window restyled where it stands. What proves a look unchanged and finds words on the wrong ground, over every window with none opened: `UiCheck`'s `faces=` and `contrast=`
  ([`uilanguage.md`](mechanics/uilanguage.md), 8.2, 8.6 and 18; [`uicheck.md`](uicheck.md); [`frontendlook.md`](mechanics/frontendlook.md), 2 and 4.2).
- **The map belongs to the theme**: a further `map_look` for a theme of the declared interface, laid over the first and taken at once as the theme is switched, in a game and in the lobby - the countries' colours, the names' one
  colour, the grade and the vignette, the minimap's, what lies behind a screen, and figures for the parameters of the mod's effect files, so that one file serves every theme. With it, a lamp over the political map: the player's own land in the light,
  his friends' nearly, the rest in the dusk, the light run out softly over the borders and moving as they do; in the lobby on the chosen country ([`mapdraw.md`](mechanics/mapdraw.md), 9).
- **The arrows of units' ways fill evenly**: under BlackICE's map look the filling goes on between two hours at the pace the unit has, at every speed of the game, stands as it stands, never goes back while the unit
  goes on, and runs into the next province with the counter as one motion. A figure of the arrow's material a frame; an arrow whose way is as it was is no longer laid again each hour. With it, the step `ways:` of `--click=`
  ([`mapunits.md`](mechanics/mapunits.md), 14).
- **The battles shown on the map**: fire exchanged between the counters, shells, smoke, ships, bombers and fighters over the player's own battles, by who is winning, who fights and the hour of the day; one instanced drawing, every shot
  worked out in the shader from a seed and a clock ([`mapbattles.md`](mechanics/mapbattles.md); [`performance.md`](performance.md), 53).
- **What the battles on the map tell** (the user: "I hope they are only rendered for battles that we are aware of"): held to what the rest of the interface tells the player at the same hour, by one rule, `CBattleSight` - no raid on a convoy, no
  fight before its message or after his last unit has left it, no artillery told of behind a counter that does not say so; and the battles of his allies where he sees the province, with a marker of their own kind where a mod declares it and a box in the
  options ([`mapbattles.md`](mechanics/mapbattles.md), 1; [`combatview.md`](mechanics/combatview.md), 8).
- **A theme's last corners** (from the review of the second theme): the name of the country the lamp is on in a colour of its own (`name_colour_lit`), the provinces' colours by their numbers for a mod's water effect, so that the end of
  an aircraft's reach at sea is the sea zone's border and no smear ([`mapdraw.md`](mechanics/mapdraw.md), 5.2 and 9; [`shaders.md`](mechanics/shaders.md), 2), and the credits in a theme's letters ([`frontend.md`](mechanics/frontend.md), 10).
- **A counter nearer the viewer is drawn over one farther off**: under BlackICE's map look the stacks lie by the row their foot is on, a province's together in the original's order, a counter on its way among them by where it is drawn, and a
  click finds the one on top; the original's order, by the kind of stack, without it ([`mapunits.md`](mechanics/mapunits.md), 15). And no animation of a declared window begins, nor sounds, on what a fact begins with
  ([`uilanguage.md`](mechanics/uilanguage.md), 14).
- **A loading slideshow's groups, and one that carries on**: a shuffled `loading_slideshow` keeps the pictures of a group the mod names apart, all the way round, and goes on in the next loading screen where the last one stopped, where
  the mod says so ([`frontendlook.md`](mechanics/frontendlook.md), 2).
- **A battle's marker has two views** (where a mod's `marker` declares `views`): the plate it was from close by, a small badge from far off that says with its ring, its point and its colour how the battle goes, the one opening into the
  other as the camera crosses a height, or under the pointer, by the renderer alone; a friend's battle likewise, and one that ends now goes as it came ([`uilanguage.md`](mechanics/uilanguage.md), 11.7; [`combatview.md`](mechanics/combatview.md), 8).
- **The Godot scenes' support taken out** (the user's word): a mod's `.tscn` is read nowhere any more - not for a window, the tooltip, the loading screen or the battles' markers -, and what stood in the screens for it is gone. The interface
  language is the one way a mod draws a window ([`uilanguage.md`](mechanics/uilanguage.md), 1 and 22; [`frontendlook.md`](mechanics/frontendlook.md), 10).
- **An edit box shows that it is typed into** (the state `focus` of an `edit`, a caret in the letters' own colour), Escape empties and leaves a search box before it shuts anything, and **a list of `uneven` rows shows no row its filter left out**:
  the Technology search had shown lines of what was typed before under what is found, which no press chose ([`uilanguage.md`](mechanics/uilanguage.md), 9.3 and 10.3; [`technologyscreen.md`](mechanics/technologyscreen.md), 8).
- **A whole deck of events or messages closed at once** (the action `deck = close`, a deck's `clear`, the fact `deck_closes`): asked for by the user, in the game's own yes-or-no dialog. A message goes, and an event with no more than one
  option, answered with it by the command a press posts; an event with a choice stays, the question saying how many ([`uilanguage.md`](mechanics/uilanguage.md), 11.8; [`events.md`](mechanics/events.md), 10).
- **Offers as popups, and a choice's tooltip beside its window** (the user's list before the push: "you can't press enter to accept", "popups instead of blocking your whole screen", "blur everything BUT the top bar"; "show tooltips on a side
  of the event window"): a pile of offers under one veil that leaves the top bar in use, Enter and Escape answering the one on top ([`agreements.md`](mechanics/agreements.md), 10), and `tooltips = beside` ([`tooltips.md`](mechanics/tooltips.md), 8).
- **The top bar clear of an event's dark** (the user: "an event shouldn't blur/darken the top bar too. Exact change we did for diplomatic requests"): a window of an event or a report that says `top_bar = over` has the bar over it while it is up
  ([`events.md`](mechanics/events.md), 10; [`uilanguage.md`](mechanics/uilanguage.md), 11.3). And an event comes up over the Statistics and the strategic warfare too, where it had stood unseen under them, and Enter and Escape reach no
  report or offer under an event ([`messages.md`](mechanics/messages.md), 4).
- **An Accessibility tab in the options, and an interface that stands still** (the user's words: "We need an accessibility tab to the settings ... an option there to disable all UI animations"): a fifth tab a mod declares, in which any of the engine's
  own rows may stand ([`gameoptions.md`](mechanics/gameoptions.md), 3), with `interface_animations`: off, every declared motion is over as it begins, the materials' clock stands, and so does what the engine moves of its own - the main menu's
  scene, the ways between screens, a loading screen's pictures, a game's opening ([`uilanguage.md`](mechanics/uilanguage.md), 14.2). Set beside each other, every window's face in BlackICE is to the letter what it was with it on.
- **How fast the interface moves, a slider** in the place of that box (the user: "In accessibility make interface animation speed a slider"): 25% to 200% and off at its lower end, by one clock all that is declared moves by ([`uilanguage.md`](mechanics/uilanguage.md), 14.3).
- **The map dragged by the right button held** (the user: "Holding RMB down on the map should let you move it smoothly"), its click an order as before, with a box to switch it off ([`map.md`](mechanics/map.md), 8).
- **The volume of each sound on the options' Audio tab**, in the groups a mod gives, each opened to its sounds, tried, put back to full, and put back as it was where the options are left without Apply ([`gameoptions.md`](mechanics/gameoptions.md), 3).
- **A panel of a page made as large as the page** (the user: "it would be cool to add in a fullscreen button that makes it open wide"): in a mod's declared interface any part that `widens` takes all of its `wide_area` by one key and goes back by it,
  by Escape or by the page's X; laid out for the room by the fact `wide`, its lists where they stood, and the page under it neither laid out nor drawn meanwhile ([`uilanguage.md`](mechanics/uilanguage.md), 10.4).
- **A theme that is another arrangement, and not another colour** (the user, of BlackICE's "Classic": "It should have the actual classic feel"): a theme of a mod's declared interface may have a window whole for itself in place of the one
  for all, its elements the union of every declaration's, so that a switch while the game runs makes and frees none; its compact size only where its words can be read, and its small canvas where it says ([`uilanguage.md`](mechanics/uilanguage.md),
  8.3 and 8.4). For what such a theme arranges as the original did: the Technology screen without a home of the folders ([`technologyscreen.md`](mechanics/technologyscreen.md)), a province's buildings in two columns
  ([`provinceview.md`](mechanics/provinceview.md)), a theatre's forces on one line ([`theatresscreen.md`](mechanics/theatresscreen.md)), a faction's filter that says which it is ([`espionagescreen.md`](mechanics/espionagescreen.md)), a menu picture
  without the frame its file has ([`frontendlook.md`](mechanics/frontendlook.md)), and a key that presses one of a window not up. With it two faults: the haze behind a country page came back the first time only, and lost its place with every
  change of the window's size ([`countryviews.md`](mechanics/countryviews.md), [`interface.md`](mechanics/interface.md)). The other themes draw as they did, set beside each other window by window. Each theme names its mouse cursors ([`cursors.md`](mechanics/cursors.md), section 5).
- **The rows of several selected units scroll by the pixel, and each says what its unit is doing** (the user: "When selecting multiple units the selection scroll isn't smooth", "you can't tell their status, as in moving, regrouping, defending, attacking"):
  a list a mod declares (`openhoi_unit_rows`) holds them in place of the original's slider, kept where it was scrolled to as units leave the selection; and the original's activity sign, which BlackICE's themes but Classic had left out of the
  rows, with a word beside it ([`selection.md`](mechanics/selection.md), 9; [`unitpanel.md`](mechanics/unitpanel.md), 3).
- **The collector's spare room given back while nobody plays** (the user: "If it can reset in specific moments without stuttering for the player"): the clock stopped, another window in front and nothing touched for a minute, never between
  machines; 900 MB after five minutes at the top speed (`CSpareRoom`; [`performance.md`](performance.md), 61).
- **Auto renew, a tick by the research queue** (the user: "Rn the game renews the research once it's finished, it goes for the next level. I want the possibility to disable it"): off, the client orders
  each level the research renewed off the queue again as the day that finished the one before is over; the rule, the save and the hash as they were (`CAutoRenew`; [`technologyscreen.md`](mechanics/technologyscreen.md), 6.1).
- **How the production sliders are automated, for a mod's own controls** (the user: "It should be manual/auto, and auto shows a settings button that takes you to a modal"): a page reads and orders the level (`OpenHOI3.SliderAutomation`,
  `SetSliderAutomation`), shows at the next frame what it ordered, and its window over a screen leaves the top bar clear; a slider or a typed figure whose entry is gone goes with it. First used for BlackICE's IC Spending ([`nativepages.md`](mechanics/nativepages.md), 6 and 7).
- **The convoy map mode's one window in a mod's own look**: the tools, the brushes and the convoy clicked are windows put into `openhoi_convoy_tools`, the tool in hand `chosen`; the Naval button's list says that its rows are map modes, and no button's tooltip lies over its list ([`ownconvoys.md`](mechanics/ownconvoys.md), 7).

# What an enhanced game has

A game is **enhanced** when a mod it is played from has the file `common/openhoi_enhanced.txt`. With no such file a
game is the faithful one and plays as the original does. This page lists everything that is different in an enhanced
game and is built: what a player sees, which rules change, and what a mod switches on or builds with.

What is only planned, and the decisions behind each entry, are in [`enhanced.md`](enhanced.md). How the mode reaches
BlackICE is in [`blackice.md`](blackice.md).

**Much of it shows only where the mod supplies its part.** The engine makes no control of its own and words nothing:
a window is there because the mod declares it in `interface/openhoi/`, and a line of text because the mod's
`localisation/openhoi/` has its key. Each table says what that part is. A rule is different: a **fix** is on unless
the mod names it, and a **choice** is off unless the mod names it.

A test keeps this page in step with the sources (*Keeping this page*, at the end).

## Switching the mode on

| | |
| --- | --- |
| The file | `common/openhoi_enhanced.txt`, in any mod played. It may be empty. The original never opens it. |
| `without = { ... }` | The fixes the mod does not want, by name. Every other fix is on. |
| `with = { ... }` | The choices the mod wants, by name. Every other choice is off. |
| `lua_encoding = "game"` | The mod's Lua under `script/openhoi/` is in the game's character set. Without the line it is UTF-8. |
| Several mods | `without` is taken from the frontmost mod's file that has the key, and `with` the same way, each key for itself. |
| A name the engine does not know | Reported in the log and left out. |

- **A game keeps the rules it was made with.** They are written into its saves, and a loaded save's rules stand
  whatever the mod's file says by then.
- **The host can switch a fix or a choice in a running game**, by an order a mod's page gives (`OpenHOI3.SetFix`,
  `OpenHOI3.SetChoice`; [`modwindows.md`](mechanics/modwindows.md), section 6.6). The change is saved with the game.
  Three fixes cannot be switched so; their rows say why.
- **An enhanced game's saves are kept apart**, in `save games/openhoi` under the player's folder. Nobody loads one in
  the original.
- **A mod's script can ask.** Lua finds `OpenHOI3.Enhanced` true and each fix that is on under `OpenHOI3.Fixes`. A
  condition asks `has_global_flag = openhoi_enhanced`, which holds in an enhanced game and which the original answers
  false ([`effects.md`](mechanics/effects.md), section 3.1).
- **Where a player sees which rules a game has**: the Wiki's page *About the Wiki*, under *Version*.

The rules themselves are [`enhanced.md`](enhanced.md), *The shape* and *What is built*.

## What the player sees

"The mod's part" is what a mod has to supply for the feature to show. Where the cell is empty the engine needs
nothing.

### On the map and in the game's windows

| What | How to reach it | The mod's part | Spec |
| --- | --- | --- | --- |
| **The Wiki**: the playthrough as an encyclopedia - wars, battles, commanders, units, countries, a newspaper, war videos, the player's own notes | The W button in the top right corner; Alt and a click on a unit, a province, a battle, a commander, a flag or a message; a button on the end-of-game screen. Only while the lobby's rule to collect statistics is on | Nothing for the Wiki itself. Optional: a button of the mod's own, `topbarbutton_openhoiwiki`; the end screen's window `openhoi_endscreen_wiki`; articles in `script/openhoi/wiki/`. What it exports goes to `openhoi_wiki/` in the player's folder | [`wiki.md`](mechanics/wiki.md); [`video.md`](mechanics/video.md) |
| **The Wiki's fog of war**: other countries' pages as they were a year back | A rule of the lobby | A row in `openhoi_lobby_rules`; `OPENHOI_RULE_WIKI_...` | [`wiki.md`](mechanics/wiki.md), section 10 |
| **Units dealt out again as units of one template** | Select three or more units in one province and press the reorganise button | The windows `openhoi_restructure_window`, `openhoi_restructure_entry` and `openhoi_restructure_template_entry`; `OPENHOI_RESTRUCTURE_...` | [`restructure.md`](mechanics/restructure.md) |
| **The next division's name** in the division designer, and names of your own for a design's divisions, counted: `#. Sturm-Division`, with the number to start at; kept with the template | The box over the design's brigades, and its Edit button | The windows `openhoi_division_names` and `openhoi_division_names_edit`; `OPENHOI_DIVISION_NAMES_...` | [`builders.md`](mechanics/builders.md), section 14 |
| **A search in the leader window**, and a tick that lists leaders already commanding a unit | The button under the leader window's close button | The windows `openhoi_leader_search_button`, `openhoi_leader_search` and `openhoi_leader_deployment`; `OPENHOI_LEADER_SEARCH_TIP` | [`leaders.md`](mechanics/leaders.md), section 12 |
| **The filter of traits ticked or unticked whole**, and a trait found in it by its name | In the leader window's filter of traits | The window `openhoi_trait_filter_keys` (the keys `all_on` and `all_off`, an edit box `search_text`) | [`leaders.md`](mechanics/leaders.md), section 12 |
| **The headquarters a unit may be attached to searched**, and put in order by distance, name or rank | In the window the unit panel's attach button opens | The window `openhoi_attachment_search` (an edit box `search_text`, the keys `by_distance`, `by_name`, `by_rank`) | [`attaching.md`](mechanics/attaching.md), section 2 |
| **A search over the figures of a brigade's or a unit's card** | In the card, over its figures | The window `openhoi_card_search` with an edit box `search_text` | [`brigadecard.md`](mechanics/brigadecard.md), *Ours: a declared card* |
| **The three stances of a headquarters under the AI side by side** | In the unit panel | The window `openhoi_unit_stances` with the place `openhoi_stances` | [`unitpanel.md`](mechanics/unitpanel.md), *Ours* |
| **The rows of several selected units scrolled by the pixel**, like the other lists, and kept in place as units leave the selection | In the panel of several units | The window `openhoi_unit_rows` with a list `list`, put at the panel's place `unitlist_start` | [`selection.md`](mechanics/selection.md), section 9 |
| **One word for one and another for more**: "1 Division", "2 Divisions" for "Division(s)" | The unit panel's heads and the order of battle's tooltip | The localisation keys `OPENHOI_ONE_...` and `OPENHOI_MANY_...`, each before the original's own key | [`unitpanel.md`](mechanics/unitpanel.md), *Ours* |
| **A search over the ports** a new convoy may sail from or to | Under the title of the ports' window, from the production screen's New convoy | The window `openhoi_port_search` with an edit box `search_text` | [`convoywindows.md`](mechanics/convoywindows.md), section 9 |
| **A search over the nations**, and the list's filters in a window of their own | Over the diplomacy screen's and the intelligence screen's list of nations | The windows `openhoi_diplomacy_search` (an edit box `search_text`, a key `filters`), `openhoi_diplomacy_filters` (`all_button`, `majors_button`, `neighbours_button`, `unaligned_button`, `self_button`, `close`; the places `diplomacy_sort_faction_start` and `continent_offset`), a row of it for each faction, `openhoi_diplomacy_filter_faction` (a button `faction`), and `openhoi_espionage_search` (`search_text`) | [`diplomacyscreen.md`](mechanics/diplomacyscreen.md), section 3.5; [`espionagescreen.md`](mechanics/espionagescreen.md), *Ours* |
| **A word on a type of minister** beside its figures: in BlackICE the buildings he works towards | The tooltip of a minister's row in Politics | The localisation keys `OPENHOI_MINISTER_...`, one a type of `common/minister_types.txt`; none where a type has none | [`politics.md`](mechanics/politics.md), section 11 |
| **Event modifiers in the Strategic Effects window**, each with the day it ends, and long lists of values that scroll | The second tab of the window's heading | The windows `openhoi_modifier_tabs`, `openhoi_modifier_expiry`, `openhoi_modifier_effects` and `openhoi_modifier_effect_line`; `OPENHOI_MODIFIER_EXPIRES`, `OPENHOI_MODIFIER_PERMANENT` | [`strategiceffects.md`](mechanics/strategiceffects.md), sections 7 and 8 |
| **A search in the Strategic Effects window**: both lists narrowed to the modifiers whose name or values hold what is typed | The box in the window's heading | The window `openhoi_modifier_search`; optional, `OPENHOI_MODIFIER_SEARCH_HINT` for what the empty box says | [`strategiceffects.md`](mechanics/strategiceffects.md), section 9 |
| **A decision taken out of the "decisions available" alert** | The tick left of a decision's "?"; with Ctrl, every decision the list shows | The window `openhoi_decision_alert`; `OPENHOI_DECISION_ALERT_...` | [`events.md`](mechanics/events.md), section 12 |
| **The decision list folded into groups** | A click on a group's header | The window `openhoi_decision_group`; `openhoi_category = <id>` in each decision; optionally `interface/openhoi/decision_categories.txt`; `OPENHOI_DECISION_CAT_<ID>`, `OPENHOI_DECISION_GROUP_...` | [`events.md`](mechanics/events.md), section 12 |
| **More map modes**: a building's level, a resource's amount, supply figures, the weather's figures, the factions | A right click on the Political, Infrastructure, Resources, Supply or Weather map mode button | The windows `openhoi_mapmode_list`, `openhoi_mapmode_entry`, `openhoi_mapmode_legend` and `openhoi_mapmode_faction_legend`; `OPENHOI_MAPMODE_...` | [`custommapmodes.md`](mechanics/custommapmodes.md) |
| **A convoy map mode**, under the choice `own_convoys` or `convoy_sea_marks`: convoys clicked to see their way, their ships and why one does not sail. Under `own_convoys` a new one is drawn there - the harbours light up, a click on one and on another makes it, and the pointer says what it would need and meet - and the manual ones are removed by a click; an automatic one only while the automatic convoys of its kind are off. In the production screen a tick makes any supply or resource convoy manual or gives it back, and each is shown on the map. Under the same choice a convoy that does not sail, a trade or a lend-lease one too, says why and what can be done, in its window and its row's tooltip | A right click on the Naval map mode button, then *New convoy* or *Remove convoys*; *Create convoy* on the production screen; the button on each row of its list | The windows `openhoi_convoy_tools`, `openhoi_convoy_map`, `openhoi_convoy_settings`, `openhoi_convoy_own` and `openhoi_convoy_mark`; `OPENHOI_CONVOY_...` and `OPENHOI_MAPMODE_CONVOYS`; the arrow type `convoyArrow1` | [`ownconvoys.md`](mechanics/ownconvoys.md), section 7 |
| **Seas your convoys avoid or never enter**, under the choice `convoy_sea_marks`: painted on the map by a click or a box, the convoys' ways bent at once; a mark of the AI's painted over is yours; before a mark that leaves convoys with no way they are named and you are asked | *Mark seas* in the convoy map mode | The windows `openhoi_convoy_tools`, `openhoi_convoy_seas` and `openhoi_convoy_warning`; `OPENHOI_CONVOY_...` | [`ownconvoys.md`](mechanics/ownconvoys.md), section 7 |
| **A whole unit's summed figures on the brigade card** | A click on the ribbon over a selected unit's brigades | `OPENHOI_UNITCARD_...` | [`brigadecard.md`](mechanics/brigadecard.md), section 7 |
| **A country's own conversions**: energy into crude oil, crude oil into fuel, set by the player | A page of the mod's windows | A page that gives the order | [`ic.md`](mechanics/ic.md), section 4.1 |
| **Five more rows on the options' Game tab**: a save some days before the month ends, a save by time played, scrolling at the screen's edge, where an event's window comes up, where a message's popup comes up | Options, Game | The window `openhoi_game_options` with, for each of the rows `premonth`, `timed`, `edge`, `event` and `popup`, `openhoi_<row>_label`, `openhoi_<row>_value` and the two arrows - the `popup` row may be left out; `OPENHOI_OPT_...` | [`gameoptions.md`](mechanics/gameoptions.md), section 5 |
| **The mod's own windows**: pages a mod's Lua draws | The Insert key, until the player chooses another | Pages in `script/openhoi/windows/`; `OPENHOI_WINDOWS_MENU`, `OPENHOI_WINDOWS_UNGROUPED` | [`modwindows.md`](mechanics/modwindows.md) |
| **How loud each sound effect is**, one by one, kept for the next game | A page of the mod's windows: BlackICE's Options, Sound Volumes | A page that sets it by `OpenHOI3.Sounds` | [`sound.md`](mechanics/sound.md), section 9 |
| **Pages of a mod's inside the game's own screens** | A button the mod puts on a screen | A page that names a window, a screen and an opener | [`nativepages.md`](mechanics/nativepages.md) |

### In tooltips

A line is on where the mod's localisation has its text, unless its row says otherwise. Without the text the original's tooltip stands.

| What | Where | The mod's part | Spec |
| --- | --- | --- | --- |
| How a line's cost and time were worked out | A line of the production queue, with Alt held; without it, one line saying so | `OPENHOI_PRODUCTION_COST_...`; the heading's key switches it on, and `OPENHOI_PRODUCTION_COST_HOLD_ALT` puts it behind Alt | [`productionscreen.md`](mechanics/productionscreen.md), section 8 |
| How a level's cost and days were worked out | A line of the research queue | `OPENHOI_RESEARCH_COST_...`; the heading's key switches it on | [`technologyscreen.md`](mechanics/technologyscreen.md), section 9 |
| Why a project gets no leadership though those under it do: it is on hold, and what it needs | A line of the research queue | `OPENHOI_TECH_HELD_TIP`, which switches it on | [`technologyscreen.md`](mechanics/technologyscreen.md), sections 6 and 9 |
| How a theory or practical grows: the technologies, units, buildings and battles that add to it, how many technologies it makes cheaper, that it fades | A theory or practical in the technology screen | `OPENHOI_SKILL_GROWS`, which switches it on, `OPENHOI_SKILL_GROWS_...`, `OPENHOI_SKILL_HELPS`, `OPENHOI_SKILL_FADES`, `OPENHOI_SKILL_MORE` | [`technologyscreen.md`](mechanics/technologyscreen.md), section 9 |
| How the need was worked out | The consumer goods slider | `OPENHOI_GOODS_COST_...`; the heading's key switches it on | [`sliders.md`](mechanics/sliders.md), section 6 |
| A leader's skill with his max skill | The leader window | `OPENHOI_LEADER_SKILL` | [`leaders.md`](mechanics/leaders.md), section 12 |
| What a `load_oob` or `load_oob_openhoi` file would do | An option's tooltip | `OPENHOI_LOAD_OOB_...`; `OPENHOI_LOAD_OOB_UNITS` switches it on | [`scripttext.md`](mechanics/scripttext.md) |
| A land unit's summed figures and the damage it dealt and took | A unit in a battle's window | `OPENHOI_BATTLE_STATS_...`, `OPENHOI_BATTLE_DAMAGE_...`; `OPENHOI_BATTLE_STATS_BASE` switches it on | [`combatview.md`](mechanics/combatview.md), section 12 |
| Whether a design may be dropped by parachute, and what a combined arms group gives | The division designer | `OPENHOI_DESIGNER_PARADROP_...`, `OPENHOI_DESIGNER_CA_...` | [`builders.md`](mechanics/builders.md), section 11 |
| The unit, the place and the manner of a `kill_leader` | An option's tooltip | `$UNIT$`, `$LOCATION$` and `$WHERE$` in the mod's `KILL_LEADER_EFFECT` | [`scripttext.md`](mechanics/scripttext.md) |
| The manpower need by branch, rotation, attrition and trickleback | The top bar's manpower | `$LAND$`, `$AIR$`, `$NAVY$`, `$ROTATION$`, `$ROTATIONCOST$`, `$ATTRITION$` and `$TRICKLEBACK$` in the mod's `MANPOWER_DETAILS_IRO` | [`topbar.md`](mechanics/topbar.md), section 14 |
| A province's manpower and leadership | The Resources map mode | | [`custommapmodes.md`](mechanics/custommapmodes.md) |
| The lines a scrolled tooltip leaves out, above and below | Any tooltip taller than the screen (the fix `tooltip_scroll`) | `OPENHOI_TOOLTIP_MORE_ABOVE`, `OPENHOI_TOOLTIP_MORE_BELOW`; a yellow "..." without them | [`tooltips.md`](mechanics/tooltips.md), section 8 |
| A drawn line in place of the dashes, the theme's colours in the text, and no tooltip higher than half the screen, or the share of it a mod gives, the rest scrolled | Every tooltip, where the mod has the box in its interface language's style `tooltip` | the style `tooltip_divider`; the theme's `number` token `tooltip_share` | [`tooltips.md`](mechanics/tooltips.md), sections 3 and 8 |
| The whole of words a declared window draws cut | The words | nothing | [`uilanguage.md`](mechanics/uilanguage.md), section 16 |
| A mod's words for a part of a declared window that is nothing to press, and why a key is off | The part; the key while it is off | `tooltip` and `off_tooltip` in a `.ui` file | [`uilanguage.md`](mechanics/uilanguage.md), sections 10.3 and 16 |
| Every event or message of a deck closed at once, after a question; an event with a choice stays | A key on the deck's top card | the action `deck = close` in a `.ui` file; the words `OPENHOI_ASK_HEAD_...`, `OPENHOI_ASK_SAY_...` and `OPENHOI_ASK_STAY_...`, of `CLOSE_EVENTS` and `CLOSE_MESSAGES` | [`uilanguage.md`](mechanics/uilanguage.md), section 11.8 |
| The lines a message's popup leaves out | A popup taller than the screen (the fix `popups_on_screen`) | `OPENHOI_POPUP_MORE_LINES` | [`messages.md`](mechanics/messages.md), section 4 |
| What a province's modifiers come to | The province view's resource figures (the fix `building_contributions`) | `OPENHOI_MODIFIERS_TOTAL` | [`provinceview.md`](mechanics/provinceview.md), section 7 |
| Every ship of a fleet and every wing of an air unit with its strength, not only the damaged | A unit's strength figure, in the unit panel and a list of selected units (the choice `strength_lists_all`) | `OPENHOI_UW_FOLLOWING_UNITS`, the heading; none without it | [`unitpanel.md`](mechanics/unitpanel.md), section 10 |
| Fleets and air units in the outliner under the commands they belong to, each command with its number of ships or wings; one with none is left out | The outliner's naval and air sections, opened by a row's plus (the choice `outliner_hierarchy`) | | [`outliner.md`](mechanics/outliner.md), section 2.1 |

### Before a game and around it

| What | How to reach it | The mod's part | Spec |
| --- | --- | --- | --- |
| **The lobby's rules**: collect statistics, record a replay, let in machines whose other files differ, the Wiki's fog of war | The lobby | The window `openhoi_lobby_rules`; `OPENHOI_RULES_TITLE`, `OPENHOI_RULE_...` | [`statisticsrecord.md`](mechanics/statisticsrecord.md); [`replay.md`](replay.md), section 10; [`multiplayer.md`](multiplayer.md), section 15 |
| **A replay of a whole game**: recorded beside its saves, played back through every save and load, watched through any country, taken over at any hour, given to somebody else as one file | Tick the lobby's rule to record. To watch, choose a save of the game in the lobby's Saved Games and press the button shown there | The windows `openhoi_lobby_replay`, `openhoi_replay_bar`, `openhoi_replay_saves`, `openhoi_replay_save_entry`, `openhoi_replay_countries` and `openhoi_replay_country_entry`, with the search `openhoi_replay_search`; `OPENHOI_REPLAY_...`, `OPENHOI_WATCH_REPLAY` and `OPENHOI_WATCH_REPLAY_...`, `OPENHOI_EXPORT_REPLAY` and `OPENHOI_EXPORT_REPLAY_...`, `OPENHOI_IMPORT_REPLAY` and `OPENHOI_IMPORT_REPLAY_...` | [`replay.md`](replay.md), sections 10 to 18 |
| **An observer game**: the AI runs every country and you watch, a new game or a save going on; with no fog of war; a click on a province shows the screens of the country that holds it; the AI's difficulty events answered as you choose beforehand; recorded as a replay where the lobby's *Record a replay* is ticked | The lobby's button Observer game; no country is chosen | The windows `openhoi_lobby_observer`, `openhoi_observer_setup` and `openhoi_observer_setup_entry`; `OPENHOI_OBSERVE`, `OPENHOI_OBSERVE_...` and `OPENHOI_OBSERVER_...`; in `common/openhoi_headless.txt`, `choices`, the events asked about, and `watch`, the country first looked through, beside its `player`, `decisions` and `answers` | [`observer.md`](mechanics/observer.md) |
| **A button that opens the folder of saves** | The lobby's Saved Games tab | The window `openhoi_lobby_save_folder`; `OPENHOI_OPEN_SAVE_FOLDER`, `OPENHOI_OPEN_SAVE_FOLDER_TIP` | [`frontend.md`](mechanics/frontend.md) |
| **The saves of an earlier version of the mod**, listed below the version's own and marked, where the mod says this version loads them | The lobby's Saved Games tab; the mark's tooltip names the version | `openhoi_save_compat = "<user_dir>"` in the `.mod` file, a line for each earlier version; the window `openhoi_lobby_save_compat` with its mark `save_compat`; `OPENHOI_SAVE_COMPAT_TIP` | [`frontend.md`](mechanics/frontend.md), section 3; [`mods.md`](mechanics/mods.md), section 1 |
| **The settings of the earlier version of the mod played last**, taken over by the first start of a new one: the game options, this engine's own settings and the message settings | Nothing to do: it happens where the new version's player folder has no `settings.txt` yet | `openhoi_settings_from = "<user_dir>"` in the `.mod` file, a line for each earlier version | [`settings.md`](mechanics/settings.md), section 3; [`mods.md`](mechanics/mods.md), section 1 |
| **The battle plans saved in an earlier version of the mod**, every country's, taken over by a new one from the version played last that has any | The battle plans window's Saved tab. Nothing to do: it happens at a start where the new version's player folder has no `battle plans` folder yet | `openhoi_settings_from`, the same lines | [`battleplans.md`](mechanics/battleplans.md), section 15; [`mods.md`](mechanics/mods.md), section 1 |

### What the game keeps, for the screens above

None of these changes play. Each is kept in the save.

| What | Read by | Spec |
| --- | --- | --- |
| Every country's 72 statistics, a value a day | The mod's pages, the Wiki | [`statisticsrecord.md`](mechanics/statisticsrecord.md) |
| What happened: every unit, battle, leader, war and country's changes | The Wiki, the mod's pages | [`playthrough.md`](mechanics/playthrough.md) |
| Every finished battle: both sides, their losses, who won | The mod's pages | [`combatreports.md`](mechanics/combatreports.md) |
| The damage of the units in the land battles being fought | The battle tooltip | [`savegame.md`](mechanics/savegame.md), section 21 |
| A country's manpower, thirty days of it | The manpower tooltip | [`savegame.md`](mechanics/savegame.md), section 21 |
| The player's notes and articles | The Wiki | [`wiki.md`](mechanics/wiki.md), section 8 |

## Fixes

A fix mends a fault of the original. **Every fix is on in an enhanced game unless the mod names it under
`without`.** "Display only" means no figure of the game moves.

### Economy and production

| Name | What it does | Spec |
| --- | --- | --- |
| `minister_tech_decay` | A minister's technology `decay` counts beside the technologies'. The original throws it away. | [`research.md`](mechanics/research.md), section 6 |
| `offmap_ic` | A country-level `ic` modifier counts as off-map IC: a country's IC is its provinces' sum and that figure. The original never reads it. | [`ic.md`](mechanics/ic.md), section 3 |
| `yield_modifiers` | A province's yield of fuel is scaled by its holder's `global_fuel` and of money by `global_money`. The original has the two the wrong way round. | [`resources.md`](mechanics/resources.md), section 3 |
| `tech_repair_cost` | A technology's `repair_cost_multiplier` for a unit type is added with its other figures. The original leaves it out of the sum. It is set as the files are read, so a running game cannot switch it. | [`units.md`](mechanics/units.md), section 2 |
| `unit_figure_decimals` | A unit type's figure of more than three decimals is cut to three: 0.3375 is 0.337, where the original reads 3.375. It is set as the files are read, so a running game cannot switch it. | [`units.md`](mechanics/units.md), section 2 |
| `historical_model_choice` | A historical model that asks for a level above the one held loses to every model that does not, so a country is not shown a model it has not researched. Display only. | [`units.md`](mechanics/units.md), section 5 |
| `queued_historical_model` | A queued brigade's `historical_model` gives a level for every technology of its type, so no level lands on the technology before it. | [`buildqueue.md`](mechanics/buildqueue.md), section 5 |
| `queue_prices_current` | Every line of the production queue is priced again each day, so its cost and days follow the country's practicals, technology and ministers as they are. In the original a line keeps its price until something in the queue is finished or a law changes - for a small queue, months. | [`buildqueue.md`](mechanics/buildqueue.md), section 2 |
| `sliders_after_trade` | The production sliders your slider automation sets are weighed once every country has traded that midnight, by the supply need the screen then shows. In the original they are weighed in your own country's turn, before the later countries buy supplies of it, so a country that sells supplies makes too few. The AI's countries keep the original's order. | [`ministers.md`](mechanics/ministers.md), section 5 |

### Diplomacy and politics

| Name | What it does | Spec |
| --- | --- | --- |
| `debt_repaid` | A payment on a debt comes off the debt, so it is paid off. The original never lowers a debt and never pays one under 18.250. | [`aid.md`](mechanics/aid.md), section 1 |
| `debt_revoke_cost` | Revoking a country's leave to run a debt costs the creditor who revokes. The original charges the debtor. | [`aid.md`](mechanics/aid.md), section 1 |
| `lend_lease_partial` | A lend-lease receiver whose share is more than the giver's stockpile pays for is given what it does pay for. The original gives it nothing that day. | [`aid.md`](mechanics/aid.md), section 3 |
| `allied_objective_withdraw` | Taking back an allied objective strikes the asked country's record once no one is left in it. The original strikes it while others are still in it and keeps it, empty, once none are. | [`provinceview.md`](mechanics/provinceview.md), section 6 |
| `occupation_policy_checked` | Setting an occupation policy asks the policy's `allow`, and a policy towards a country no longer at war goes back to none. The original tests nothing, and a policy outlives the war. | [`occupation.md`](mechanics/occupation.md) |

### Leaders

| Name | What it does | Spec |
| --- | --- | --- |
| `oob_leader_ranks` | A land leader a file of units puts on a land unit of his own country takes the rank of that unit's level and is put in service. | [`leaders.md`](mechanics/leaders.md), section 5 |
| `history_leader_ranks` | A leader put in service on the day his history first gives him a rank takes the rank that line names. The original gives rank 1. | [`leaders.md`](mechanics/leaders.md), section 5 |
| `trait_dissent_impact` | A leader's `dissent_impact` scales what dissent costs his unit at sea, in the air and under bombs, as it does on land. | [`leaders.md`](mechanics/leaders.md), section 10 |
| `raid_trait_hours` | A raid on a convoy counts the hours its raider's leader banked in it towards his traits, so `seawolf` can be earned by raiding. | [`leaders.md`](mechanics/leaders.md), section 11 |
| `combined_arms_condition` | The condition `has_combined_arms` asks what is written after it, so `= no` holds where no unit has combined arms. The original reads nothing after the key. | [`leaders.md`](mechanics/leaders.md) |

### Units and combat

| Name | What it does | Spec |
| --- | --- | --- |
| `trait_fort_defence` | A leader's `fort_defence` counts for a unit defending a province with a fort. The original reaches it only for an attacker, where it does nothing. | [`landcombat.md`](mechanics/landcombat.md), section 4 |
| `tactic_aggressiveness` | Each side of a land battle picks its tactic with its own leader's aggressiveness. The original gives the attacker's pick the defender's leader's, and the defender's none. | [`landcombat.md`](mechanics/landcombat.md), section 11 |
| `redeploy_delay_once` | A strategic redeployment draws its unit's attack delay once, as the unit arrives. The original starts it afresh every hour of the way. | [`landorders.md`](mechanics/landorders.md), section 8 |
| `friendly_fire_target` | A ship that takes one of its own side for the enemy shoots at the ship its roll points to. The original always ends on the last ship of the side's last fleet. | [`navalcombat.md`](mechanics/navalcombat.md), section 4 |
| `interdiction_target` | Interdiction flies at the province of its list where the most of the enemy is on the move. The original takes the last province its country sees into, whoever is there. | [`bombing.md`](mechanics/bombing.md), section 2 |
| `air_raid_waits` | A unit raiding convoys from the air waits at its base until its next try is due. The original's flies out again at once and finds its hours not run every other time. | [`navalmissions.md`](mechanics/navalmissions.md), section 8.1 |
| `stranded_at_sea` | A land unit standing at sea with nothing carrying it, going nowhere and in no battle, is taken out of the game in the day's pass. The original leaves it on the water for good. | [`transport.md`](mechanics/transport.md), section 5 |
| `allied_access_attacks` | A land unit may attack out of the land of an ally that is not in the war, also where it has military access there. In the original the access closes that border, which is open without it. | [`movement.md`](mechanics/movement.md), section 3 |
| `plane_passenger_march` | A land unit aboard an air unit that is given a way gets off first, and is given none while its air unit is in the air. In the original it walks off while still aboard. | [`moving.md`](mechanics/moving.md), section 9.1 |

### The AI

| Name | What it does | Spec |
| --- | --- | --- |
| `unbuildable_ships_transfer` | A ship may be moved between fleets though its type is not buildable, and the AI does not split a fleet on loan. In the original the AI makes a new fleet for such a ship, the move is refused, and the empty fleet is disbanded and made again for the whole game. | [`agents.md`](mechanics/agents.md), section 11 |
| `air_regroup_agrees` | The AI joins a small air group to another only where its own split would leave the two together. With a mod's own air types the original joins and splits the same wings every hour for the whole game. | [`agents.md`](mechanics/agents.md), section 5.3 |
| `theatre_alignment_distance` | A country in no faction measures how far a neighbour's alignment is from its own by the real distance. The original squares the x difference twice and never reads the y. | [`theatres.md`](mechanics/theatres.md), section 4.4 |
| `ai_air_local_sunset` | The AI's daylight for a mission it flies till sunset is counted from its base's own hour, by how far east the base lies. The original uses the game's one clock everywhere. | [`moving.md`](mechanics/moving.md), section 17.4 |
| `ai_terrain_neighbour` | The AI's figure for a unit beside a country it may fight adds its attack and movement on that neighbour's ground. The original reads the province's own terrain a second time. | [`moving.md`](mechanics/moving.md), section 11.3 |
| `garrison_rating` | The AI rates a unit as a garrison by its brigades alone. The original rates a worn unit up to twice as high, and so holds it back from attacks. | [`moving.md`](mechanics/moving.md), section 11.3 |
| `ai_odds_fresh_defence` | The AI's odds of an attack count a unit's toughness by a defence figure made as the odds are asked. The original reads what the unit's last battle left: nought for a unit that has never fought. | [`moving.md`](mechanics/moving.md), section 11.4 |
| `ai_odds_as_battle` | The AI's odds of an attack count hits as a battle does: by the two chances to avoid a hit, and with a unit's bonuses and penalties multiplied. The original adds those up, so that good troops outweigh a fort, and takes toughness as a per cent off the damage, so with a mod's larger figures the AI sees no danger and storms fortress lines for months. | [`moving.md`](mechanics/moving.md), section 11.4 |
| `multi_role_intercepts` | The AI sends an air group of multi-role wings alone to intercept. In the original such a group flies nothing. | [`moving.md`](mechanics/moving.md), section 17.4 |
| `balance_any_distance` | A theatre short of divisions is given them from any distance. The original gives nothing from further than 1000 from the fronts, so an overseas theatre stays short for good. | [`agents.md`](mechanics/agents.md), section 10.2 |
| `rebels_answered_daily` | Once a day the AI answers every province of its own that rebels hold. The original answers a rising only at the moment it takes a province, so units busy then are never sent again. | [`moving.md`](mechanics/moving.md), section 7.7 |
| `rebels_leave_stranded_land` | Rebels are never handed land with one level of infrastructure or none for the ground they hold beside it, and what they already hold goes back once they hold none of that ground: to its owner, or to the owner's enemy where only that enemy holds ground beside it. In the original it stays theirs for good, as no unit can enter it. | [`war.md`](mechanics/war.md), section 11 |
| `sealift_liftable` | The AI's sealift ships a unit only where all the country's transports together can lift it. The original lists a unit too heavy for any transport for good, and its theatre lends its transports to no other. | [`moving.md`](mechanics/moving.md), section 15 |
| `hostile_threat` | A neighbour threatens a country, for the AI's land, by the country's own fear of it. The original reads the neighbour's fear of the country, so a country lines the border of any small neighbour that fears it. | [`agents.md`](mechanics/agents.md), sections 7.6 and 8.2 |
| `recall_spares_shipped` | The daily recall of land units left in a friend's land leaves alone a unit the AI is moving by sea. In the original the recall and the sealift send one unit two ways turn about, and it reaches neither. | [`moving.md`](mechanics/moving.md), section 13 |
| `bombers_settle` | The daily distribution of air units does not move a tactical bomber to a theatre that would give it back the next day. In the original such a unit changes base every day. | [`agents.md`](mechanics/agents.md), section 10.3 |

### Script, files and saves

| Name | What it does | Spec |
| --- | --- | --- |
| `key_without_equals` | In a province's history and a file of units, a key with no `=` takes the word after it: `manpower 0.66` is manpower 0.66. The original gives the key the value of the pair before it. It acts as a new game is made from the files. | [`clausewitz.md`](mechanics/clausewitz.md), section 2 |
| `tags_spelled_like_words` | A country's tag spelled like one of the original's own words, `PHI` and `PAN`, is the country where a script names a scope, so `PHI = { ... }` runs. In the original the block does nothing. It is set as the files are read, so a running game cannot switch it. | [`script.md`](mechanics/script.md), section 7 |
| `building_effect_floor` | A building effect never leaves a level below nought. In the original `industry = -20` on three levels leaves seventeen below nought, built and working. | [`effects.md`](mechanics/effects.md), section 5 |
| `oob_block_numbers` | Each `unit_deployment` block of a `load_oob` file takes numbers of its own, where a file writes one block many times over. Otherwise every copy holds one number, and nothing can tell the units apart. | [`units.md`](mechanics/units.md) |
| `date_line_fronts` | Weather fronts cross the date line as they cross any other border. In the original nearly all stop there, which cuts the Pacific's humidity, cloud, rain, wind and pressure in two. | [`weather.md`](mechanics/weather.md), section 3 |
| `stuck_fronts` | A low-pressure zone with its eight fronts alive retires its oldest to bear the next, so that small fronts circling near home do not hold it back for the rest of the game. In the original the Icelandic, Aleutian and North Sea zones fill with such fronts in the first months and bear no more, and western Europe loses its Atlantic weather after the first year. | [`weather.md`](mechanics/weather.md), section 3 |
| `saved_event_candidates` | A save keeps each country's candidate events, so a loaded game asks them from its first day. The original's fires none until its month turns. | [`events.md`](mechanics/events.md), section 1 |
| `saved_open_events` | A save keeps the events you have not answered yet, so their windows come up again after a load or a multiplayer sync. The original's are gone and never answered. One of a country nobody plays any more is answered by the AI. | [`events.md`](mechanics/events.md), section 7 |
| `saved_province_names` | A save keeps the name the effect `change_province_name` gave a province. In the original the old name is back after a load. | [`effects.md`](mechanics/effects.md), section 5 |

### The interface

| Name | What it does | Spec |
| --- | --- | --- |
| `fresh_screens` | Screens the original writes once and leaves are kept up to date: the province view, the technology panel, a diplomacy row, the list of trades, a fleet's cargo, the air map mode and the list of decisions. Display only. | [`enhanced.md`](enhanced.md), *Interface* |
| `menu_resumes` | Closing the in-game menu starts the clock again where the menu stopped it, whichever of its windows was opened meanwhile. | [`ingamemenu.md`](mechanics/ingamemenu.md), section 2 |
| `tooltips_on_screen` | A tooltip is kept off the left and the top of the screen too. Display only. | [`tooltips.md`](mechanics/tooltips.md), section 8 |
| `placed_text_let_go` | A battle plan's text not placed yet goes from the map when the window is closed. In the original it stays where the mouse was until the window is opened again. Display only. | [`battleplans.md`](mechanics/battleplans.md), section 13 |
| `tooltip_scroll` | A tooltip with more lines than the screen is high shows as many as fit and is moved through with Alt and the wheel or the arrow keys. Display only. | [`tooltips.md`](mechanics/tooltips.md), section 8 |
| `popups_on_screen` | A message's popup is kept on the screen, and one taller than the screen shows the lines that fit and says how many it leaves out. Display only. | [`messages.md`](mechanics/messages.md), section 4 |
| `invite_alert_puppets` | The alert that countries can be invited to your faction passes over puppets, which cannot be invited. In the original it names them, though the invitation is greyed. Display only. | [`alerts.md`](mechanics/alerts.md), section 2 |
| `shown_figures` | Figures the original shows wrongly are shown as they are: a fleet's positioning penalty, a production slider with nothing needed, a fleet's regain of organisation at sea, tribute sent to a master, a leader's experience at the last skill, a terrain's attrition in the designer, and the air's and the navy's slices of the Statistics' pies. Display only. | [`enhanced.md`](enhanced.md), *Interface* |
| `unit_ordinals` | A new unit's number takes the ending of its last two digits: 111th, 112th, 113th, where the original writes 111st, 112nd, 113rd. Changes the names of units made from then on. | [`builders.md`](mechanics/builders.md), section 8 |
| `air_orders_for_all` | With several air units selected, the orders window offers the missions every one of them may fly. The original offers the first unit's and gives them to all. | [`selection.md`](mechanics/selection.md), section 6 |
| `map_text_by_time` | A message's text on the map lives by the second and not by the frame, so it is as long on every machine. Display only. | [`messages.md`](mechanics/messages.md), section 6 |
| `building_contributions` | A tooltip that lists what makes up a province's figure lists its buildings too, and the resource figure's ends with what its modifiers come to. Display only. | [`provinceview.md`](mechanics/provinceview.md), section 7 |

## Choices

A choice changes a rule where nothing of the original's is wrong. **Every choice is off in an enhanced game unless
the mod names it under `with`.**

### Combat and weather

| Name | What it does | Spec |
| --- | --- | --- |
| `sub_surprise_per_ship` | Each attacking submarine rolls the surprise of a battle at sea for itself, and only those that win have the bonus. The original rolls once a fleet for the whole side. | [`navalcombat.md`](mechanics/navalcombat.md), section 3 |
| `sea_terrain_combat` | The sea a battle is fought on counts for each ship: the terrain's `attack` and `defence` and the ship's own for that terrain. The original asks the terrain in a land battle alone. | [`navalcombat.md`](mechanics/navalcombat.md), section 3 |
| `sea_defence_counts` | A ship's `sea_defence` is how many shots it can meet in an hour, each avoided at a chance, as a unit's defence counts on land. The original reads the figure nowhere. | [`navalcombat.md`](mechanics/navalcombat.md), section 5 |
| `air_defence_counts` | A wing's `air_defence` is how many shots it can meet in an hour, each avoided at a chance. The original works the defence out and reads it nowhere. | [`aircombat.md`](mechanics/aircombat.md), section 8 |
| `amphibious_defence` | A ship type's `extra_amphibious_defence` counts for a landing. The original asks a table that is always empty. | [`transport.md`](mechanics/transport.md), section 9 |
| `land_cold_from_threshold` | The cold in a land battle starts at nought at `LANDLOWTEMPERATURETHRESHOLD` and grows by a twentieth a degree below it. The original's starts with a step, and is a bonus where the threshold is above nought. | [`landcombat.md`](mechanics/landcombat.md), section 4 |
| `land_heat_by_degrees` | The heat in a land battle grows by a twentieth a degree above `LANDHIGHTEMPERATURETHRESHOLD`. The original takes the define whole at any temperature above it. | [`landcombat.md`](mechanics/landcombat.md), section 4 |
| `trait_surprise_chance` | A leader's `surprise_chance` is his side's chance, where it picks its tactic second, of taking the one that counters the other's outright. The original reads the trait and throws it away. | [`landcombat.md`](mechanics/landcombat.md), section 11 |
| `southern_seasons` | The south has seasons: a province's latitude is how far it lies from the map's middle either way. In the original it is nought everywhere south of it. | [`weather.md`](mechanics/weather.md), section 1 |
| `smooth_seasons` | The seasons turn along a curve instead of the original's five steps: a province's temperature goes from its summer's to its winter's, warmest on 15 July and coldest on 15 January, eased at both ends, and the night's fall from two degrees to five with it. The original's base and the cold of its high latitudes stay. A province with no season in the original, at a latitude of 250 or less, still has none. | [`weather.md`](mechanics/weather.md), section 1a |
| `air_reserve_rebase` | An air reserve that moves its unit to another airfield costs the unit half its wings' organisation on arrival, as a change of base does. The original's moves it for nothing. | [`fleetsandair.md`](mechanics/fleetsandair.md), section 5.1 |

### A country

| Name | What it does | Spec |
| --- | --- | --- |
| `lone_brigade_takes_no_place` | A division of exactly one brigade takes no place under its commander, whose units an enhanced game's defines limit (*Figures and keys*, below). | [`attaching.md`](mechanics/attaching.md), section 8 |
| `no_exhaustion_to_neutrality` | A month of peace hands none of a country's war exhaustion to its neutrality; the figure goes back to nought all the same. | [`warexhaustion.md`](mechanics/warexhaustion.md), section 2 |
| `radar_efficiency` | A country's `radar_efficiency` lengthens the reach of its radar stations. The original reads it nowhere. | [`intelligence.md`](mechanics/intelligence.md), section 4 |
| `minister_intel` | `offmap_political_intel` and `peace_offmap_intel` add to how well a country knows another. The original reads neither. | [`intelligence.md`](mechanics/intelligence.md), section 1 |
| `place_unresearched_building` | A finished building waiting to be placed may go in a province whether or not the country has researched it. | [`buildinglines.md`](mechanics/buildinglines.md), section 6 |
| `no_rebel_independence` | A rising never frees a country of itself. In the original a rebel faction that holds its land long enough is made a country, with a war on each owner. | [`rebels.md`](mechanics/rebels.md), section 12 |
| `stranded_land_blocks` | Land in no supply area that is cut off from its side is looked at once a week and handed whole to the enemy around it. The original can keep such land for good, where no army can take it. | [`war.md`](mechanics/war.md), section 11 |
| `own_convoys` | A supply or resource convoy can be marked as the country's own, which the player reads as *Manual*. The automatic upkeep never ends, moves or replaces it, and it comes first when transports are shared out. The original marks nothing as made by hand, and undoes it while automatic is on. **It changes every automatic supply and resource convoy as well**: none loads more than lies in its harbour, where the original's with ships to spare does and leaves the harbour owing it. | [`ownconvoys.md`](mechanics/ownconvoys.md), section 2 |
| `convoy_sea_marks` | A country can mark a sea province as one its convoys avoid, going there only where there is no other way, or never enter. Ways are looked for again as a mark changes and as a war begins or ends. The original looks again only for a way that is broken or after a ship is lost. | [`ownconvoys.md`](mechanics/ownconvoys.md), sections 3 and 4 |

### The AI

| Name | What it does | Spec |
| --- | --- | --- |
| `ai_lends_no_units` | One country's AI gives no expeditionary force to another's, and still gives a loaned one back. | [`agents.md`](mechanics/agents.md), section 10.5 |
| `sealift_line_need` | The AI ships a division to a position it cannot walk to, where the area can be reached by sea. In the original an area cut off by land stays short. | [`moving.md`](mechanics/moving.md), sections 7.3 and 15 |
| `garrisons_by_sea` | A block of land short of garrisons takes spare divisions from another block by sea. In the original the garrisons a vanished front leaves on an island stay there for good. | [`moving.md`](mechanics/moving.md), section 7.2 |
| `front_sectors` | The AI gives each army group, army and corps a stretch of the front, and sends a division to a place near its corps' before one far from it; divisions far from their corps change places with each other. No two corps share a province of the front while there are enough for all, and the last division beside an enemy's land stays until another has come. One that is to be shipped elsewhere joins a corps that goes there, or a new one. One that stands in another corps' stretch joins that corps if it is short of divisions, where it cannot walk to its own or, at peace, its own has enough. Its headquarters stand behind their stretch: a corps' one or two provinces back, an army's three or four, an army group's five or six; one with no stretch stands in the middle of its divisions. At war a corps marches into its own stretch where others hold it, and those leave once it has come. How many divisions a province gets is as before. A corps keeps its divisions, and a theatre gives another whole corps before single divisions. In the original the AI never asks which corps a division is of when it places it, takes one from a corps out of radio range or over five, and gives division by division. | [`sectors.md`](mechanics/sectors.md) |
| `convoy_ai` | The AI's countries use `own_convoys` and `convoy_sea_marks`, whichever of the two is on, by what they may know and nothing else. Each looks once a week, and as a war of its begins or ends. What a player marked or made his own it leaves alone. | [`ownconvoys.md`](mechanics/ownconvoys.md), section 9 |

### The interface and the music

| Name | What it does | Spec |
| --- | --- | --- |
| `ctrl_unassign_selected` | With Ctrl held, the leader window's "remove all" takes the leaders off the selected units alone. | [`leaders.md`](mechanics/leaders.md), section 12 |
| `simplified_terrain_sea` | The Simplified Terrain map mode colours the sea by its terrain, as it colours the land. Display only. | [`mapmodes.md`](mechanics/mapmodes.md), section 6 |
| `strength_lists_all` | A fleet's or an air unit's strength tooltip lists every ship or wing, those at full strength too, under the mod's `OPENHOI_UW_FOLLOWING_UNITS`. The original lists only the damaged. Display only. | [`unitpanel.md`](mechanics/unitpanel.md), section 10 |
| `outliner_hierarchy` | The outliner's fleets and air units stand in the order of battle, as its land units do, under those top-level units alone that have one. The original lists each by itself. Display only. | [`outliner.md`](mechanics/outliner.md), section 2.1 |
| `battle_sound_stops` | The sound of a battle stops as its window is closed. The original plays the one begun to its end. Heard only. | [`sound.md`](mechanics/sound.md), section 8 |
| `quick_mission_dates` | In the orders windows an arrow of a date moves it by 5 with Alt held, 10 with Ctrl and 100 with Shift; the mouse wheel over a date turns the figure under the pointer, with the same keys; and in the air window moving either date clears "continuous". In the original an arrow moves by one, and does nothing until "continuous" is cleared by hand. | [`fleetsandair.md`](mechanics/fleetsandair.md), section 4 |
| `refinery_capacity` | The crude oil a country can refine in a day is what the modifier `refinery_capacity` comes to, from its refineries and whatever else gives it. In the original it is half the country's IC, whatever it has built. The modifier's name on screen: `OPENHOI_MODIFIER_REFINERY_CAPACITY` | [`ic.md`](mechanics/ic.md), section 4.2 |
| `coloured_plan_texts` | A text sign on a battle plan takes the colour chosen in the window, as arrows and icons do, and the colours tool recolours a selected one. Labels on arrows stay as they are. In the original every text is black. Display only. | [`battleplans.md`](mechanics/battleplans.md), section 12 |
| `weighted_songs` | The next song is drawn among those that may play, each as likely as its chance. In the original a song of twice the chance beats every other outright. | [`music.md`](mechanics/music.md), section 2.2 |

## Figures and keys

A rule that is a figure is a define or a key in the file that already holds its subject. Every key in a file the
original also reads is one line, `key = value`, which the original steps over.

| What | Where the mod writes it | Spec |
| --- | --- | --- |
| How many units a corps, an army and an army group may hold. Five where none is given, the original's rule | `OPENHOI_CORPS_UNIT_LIMIT`, `OPENHOI_ARMY_UNIT_LIMIT` and `OPENHOI_ARMY_GROUP_UNIT_LIMIT` in `common/defines.lua` | [`attaching.md`](mechanics/attaching.md), section 8 |
| What raises or lowers that limit for a country | The modifiers `corps_unit_limit`, `army_unit_limit` and `army_group_unit_limit`, from a technology or any source of a modifier. Their names on screen: `OPENHOI_MODIFIER_CORPS_UNIT_LIMIT`, `OPENHOI_MODIFIER_ARMY_UNIT_LIMIT`, `OPENHOI_MODIFIER_ARMY_GROUP_UNIT_LIMIT`, and in a technology's tooltip `OPENHOI_CORPS_UNIT_LIMIT_TECH`, `OPENHOI_ARMY_UNIT_LIMIT_TECH`, `OPENHOI_ARMY_GROUP_UNIT_LIMIT_TECH` | [`attaching.md`](mechanics/attaching.md), section 8 |
| How firmly `front_sectors` keeps a division with its corps: how far from it a division has to be to leave, in the game's kilometres (400 where none is given); how near another corps, as a share of that distance (0.25; nought is never); and the share of its need under which a theatre is given single divisions out of a corps (0.5) | `OPENHOI_CORPS_STICKY_DISTANCE`, `OPENHOI_CORPS_STICKY_SHARE` and `OPENHOI_CORPS_SPLIT_NEED` in `common/defines.lua` | [`sectors.md`](mechanics/sectors.md), section 6 |
| How dangerous a country knows a sea to be for its convoys under `convoy_sea_marks`, in thousandths: for each ship sunk there (100), for an enemy fleet seen there, each day (20), and for an enemy's harbour on it (300); and how many thousandths of it fade each day (30); and how many provinces out a harbour's reaches, falling to nothing (2) | `OPENHOI_CONVOY_DANGER_SUNK`, `OPENHOI_CONVOY_DANGER_SEEN`, `OPENHOI_CONVOY_DANGER_PORT`, `OPENHOI_CONVOY_DANGER_FADE` and `OPENHOI_CONVOY_DANGER_REACH` in `common/defines.lua` | [`ownconvoys.md`](mechanics/ownconvoys.md), section 4 |
| How dangerous a sea has to be for the map to call its danger high (300); from half of it the danger is "some" | `OPENHOI_CONVOY_AI_AVOID` in `common/defines.lua` | [`ownconvoys.md`](mechanics/ownconvoys.md), section 7 |
| How the AI cares for its convoys under `convoy_ai`: the danger from which a sea is gone round (300), and the one down to which it stays so (30); how many transports it sends more for each it reckons to spare (0.5); and the ships lost in a sea from which a run for resources is given up (10) | `OPENHOI_CONVOY_AI_AVOID`, `OPENHOI_CONVOY_AI_KEEP`, `OPENHOI_CONVOY_AI_RISK` and `OPENHOI_CONVOY_AI_GIVE_UP` in `common/defines.lua` | [`ownconvoys.md`](mechanics/ownconvoys.md), section 9 |
| How many days a division `front_sectors` has given to another theatre stays there (30) | `OPENHOI_THEATRE_STAY_DAYS` in `common/defines.lua` | [`sectors.md`](mechanics/sectors.md), section 6.2 |
| When `front_sectors` shares the front out again among the commands: how far the shares may be out of proportion (0.25), and how many days a sharing stands at least (7) | `OPENHOI_SECTOR_MISFIT` and `OPENHOI_SECTOR_RECUT_DAYS` in `common/defines.lua` | [`sectors.md`](mechanics/sectors.md), section 4 |
| Two divisions changing places under `front_sectors`: how much nearer their corps they have to come together, in the game's kilometres (100), and how near its corps' front one of them has to end, and how much further each may march for it at war (400) | `OPENHOI_SECTOR_RELIEF_GAIN` and `OPENHOI_SECTOR_RELIEF_DISTANCE` in `common/defines.lua` | [`sectors.md`](mechanics/sectors.md), section 5.4 |
| The chance a shot is avoided under `sea_defence_counts` and `air_defence_counts`. The land battle's `BASE_CHANCE_TO_AVOID_HIT` where none is given | `OPENHOI_SEA_CHANCE_TO_AVOID_HIT` and `OPENHOI_AIR_CHANCE_TO_AVOID_HIT` in `common/defines.lua` | [`navalcombat.md`](mechanics/navalcombat.md), section 5; [`aircombat.md`](mechanics/aircombat.md), section 8 |
| What a unit type of the mod's own is to the AI: the named type it counts as, its worth as a garrison and for an invasion, which wants of a plan it may fill, which type stands for a named one, and a brigade that only rides along | In the unit's own file: `openhoi_counts_as`, `openhoi_garrison_rating`, `openhoi_invasion_rating`, `openhoi_ai_<want>`, `openhoi_standard`, `openhoi_attachment` | [`units.md`](mechanics/units.md), sections 10.1 and 10.2 |
| Stretches of front the AI does not attack into while a condition holds - a "Phony War" - with a number of defenders under which it does, and the most divisions it lines up there, the rest in reserve | `common/openhoi_quiet_fronts.txt`: a block an entry, with `no_attack_into`, `trigger`, `unless_defenders_below` and `max_divisions` | [`moving.md`](mechanics/moving.md), section 11.7 |
| Fronts the AI prepares - a border it lines up along before a war with at least so many divisions, or counts for no more than so many in what its theatres ask for. With a least the country faced is kept clear of land units, so that war can be declared on it; the least is let go while an enemy holds a province of the country's own at home that it has a core on | `common/openhoi_prepared_fronts.txt`: a block an entry, with `facing` (a region, a province or a country's tag), `from_allies` to line up in its faction members' land on its own continent too, whether they are at war or not, `count_allies` for the divisions of those at war to fill places there as its own do, `trigger`, `min_divisions` and `max_divisions` | [`moving.md`](mechanics/moving.md), section 11.8 |
| The army a country starts with when it is released, as a puppet or by an event or rebels: which divisions, from its templates or brigade by brigade, how many at least and at most, how strong, with how many officers and with what technology. In the original it is three infantry brigades in every released province with industry | `common/openhoi_released_armies.txt`: a block an entry, with `trigger`, `cause = rebels`, `division` (`template` or `brigade`, and `weight`), `min_divisions`, `max_divisions`, `strength`, `officers` and `technology` | [`rebels.md`](mechanics/rebels.md), section 12.1 |
| What each country calls the corps, armies, army groups, fleets and air units the game names by counting - `III. A.K.`, `First Army` - and its theatres, divisions, brigades and ships where its own lists run out. The original has one text for all countries | `localisation/openhoi/`: `OPENHOI_UNITNAME_<KIND>_<TAG>` the pattern, with `$NUM$`, `$ROMAN$`, `$ORDER$` and `$TYPE$`; `OPENHOI_UNITNAME_<KIND>_<TAG>_<NUMBER>` the name for one number; `OPENHOI_UNITNAME_<KIND>_<TAG>_RESERVED` the numbers left to units the mod's events bring. The family is `OPENHOI_UNITNAME_...` | [`builders.md`](mechanics/builders.md), section 13 |
| How fast a country, or one province, repairs its damaged buildings | The modifiers `repair_rate` from any source - the original takes it from a technology alone - and `local_repair_speed_modifier` for a province. Their names on screen: `OPENHOI_MODIFIER_REPAIR_RATE`, `OPENHOI_MODIFIER_LOCAL_REPAIR_SPEED` | [`bombing.md`](mechanics/bombing.md), section 11 |
| A fixed price for a unit or a building already on the build queue: its IC a day and its days in all, whatever the country's laws and practicals are. The production tooltip says so with `OPENHOI_PRODUCTION_COST_FIXED` | In the line's own block of an order of battle file: `fixed_build_cost`, `fixed_build_time` | [`buildqueue.md`](mechanics/buildqueue.md), section 2.1 |
| Events for a province cut off, on its first day and every seven days after: encircled, on no supply depot and with no port in its pocket; sieged, surrounded by land, a port or a capital too | `common/openhoi_on_actions.txt`, with `openhoi_on_province_encircled` and `openhoi_on_province_sieged`, each a list of events as in `on_actions.txt` | [`events.md`](mechanics/events.md), section 8.2 |
| For how many days a province has been so, as a condition | `openhoi_days_encircled = N` and `openhoi_days_sieged = N` in any trigger, at least N days. Their lines in a tooltip: `OPENHOI_DAYS_ENCIRCLED_MORE`, `OPENHOI_DAYS_ENCIRCLED_LESS`, `OPENHOI_DAYS_SIEGED_MORE`, `OPENHOI_DAYS_SIEGED_LESS` | [`events.md`](mechanics/events.md), section 8.2 |
| Units an event brings that come to another province than their file names, when that one is cut off or whatever else a trigger asks | The effect `load_oob_openhoi`, a block with the `file` and any number of `relocate`, each with `from`, `trigger` and `to`. It makes the event's file unreadable to the original | [`units.md`](mechanics/units.md), *load_oob_openhoi* |
| The group a decision is listed under | In the decision's own block: `openhoi_category` | [`events.md`](mechanics/events.md), section 12 |
| A climate's own summer and winter, by day and by night: the temperature of its day and of its night at the warmest and the coldest of the year for each palette index of `climate.bmp`. A province painted with one is drawn along the year's curve between them, in place of the original's base, terrain temperature, seasons and night fall; an index the file does not name keeps the original's rule | `map/openhoi_climates.txt`, a block a climate: `name = { index = 22 summer_day = 17.0 summer_night = 11.5 winter_day = -16.5 winter_night = -19.0 }`, or one figure a season, `summer = 14.5`, with the original's night fall either side; a day's and a night's for mid-spring and mid-autumn, `autumn_day = 27 autumn_night = 16`, and for the middle of any month, `oct_day = 29 nov_night = 14`, so that a coast the sea keeps warm is warmer in October than in April - in a climate or a weather region | [`weather.md`](mechanics/weather.md), section 1a |
| How fast a province of the mod's climates follows its target: a share of the way each hour, so that it reaches the night's low and the afternoon's high in a few hours in any season. The original's step where none is given - 0.15 degrees an hour within 5 degrees outside summer under BlackICE's speed, too slow to show a night | `OPENHOI_CLIMATE_CATCH_UP` in the `weather` block of `common/defines.lua`, a share from 0 to 1 | [`weather.md`](mechanics/weather.md), section 1a |
| A sea that stays overcast without raining more: how fast the sky over a climate's or a region's sea zones clears in dry air, and how much of the moisture their rain takes, each a share of the original's | `map/openhoi_climates.txt` or `map/openhoi_weather_regions.txt`: `sea_clearing = 0.25` for a sky that clears four times as slowly, `sea_rain_drying = 3` for rain that dries the air three times as fast, for the year or by season and month as the other weather figures are | [`weather.md`](mechanics/weather.md), section 1a |
| How hard it rains on a climate's or a region's land, beside how often: hard rain makes mud, drizzle does not, and the hours of rain and cloud stay the same | `map/openhoi_climates.txt` or `map/openhoi_weather_regions.txt`: `rain_strength = 1.5` for half again as much, for the year or by season and month as the other weather figures are | [`weather.md`](mechanics/weather.md), section 1a |
| A climate's own weather: how fast its land gathers humidity and how readily its air gathers cloud, in the place of the terrain's `humidity` and `precipitation`, and the wind it settles back to away from a front in place of the original's calm, its sea zones' apart if it likes, with the winter's wind chill counting only the wind above it - each for the year or by summer and winter, along the year's curve | `map/openhoi_climates.txt`, beside a climate's temperatures: `humidity = 0.3`, `precipitation = -10`, `wind = 12`, `sea_wind = 25`, `sea_precipitation = 20` (how readily its sea zones' air gathers cloud), `front_wind = 0.4` (the share of a passing front's wind its provinces take), `front_humidity = 0.3` (the share of a passing front's moisture its land takes), `sea_rain_bar = 0.95` (the cloud its sea zones hold before it rains), `rain_bar = 1.25` (the same for its land away from a front), or `summer_humidity = 0.3 winter_humidity = 0.1` and the like, with `spring_humidity` and `autumn_humidity` for a mid-spring and a mid-autumn wetter or drier than both, and `may_humidity` and the like, `jan_` to `dec_`, for the middle of any month, the year then drawn straight from month to month | [`weather.md`](mechanics/weather.md), section 1a |
| Cloud that stays without raining: the cloud a land province holds away from a front before any of it rains, where the original rains all of it at once and so is overcast only while it rains | `OPENHOI_LAND_RAIN_BAR` in the `weather` block of `common/defines.lua`, a share of cover from 0 to 1 | [`weather.md`](mechanics/weather.md), section 1a |
| Frozen land that still gathers moisture: the least warmth land's humidity gathers by, where the original's gathers none at nought degrees or below, so that its winter land never clouds, rains or snows | `OPENHOI_LAND_LEAST_WARMTH` in the `weather` block of `common/defines.lua`, in degrees | [`weather.md`](mechanics/weather.md), section 1a |
| Climates that meet in a slope, not a step: each province of the mod's climates pulled toward a blend of the climates' temperatures about it, weighed by distance, worked out from the map at load | `OPENHOI_CLIMATE_BLEND` in the `weather` block of `common/defines.lua`, the reach in pixels of the map | [`weather.md`](mechanics/weather.md), section 1a |
| Thaw mud only when it thaws: frozen land gathers mud only above this temperature, where the original's gathers it every hour from -5, so a mild winter's night frosts make mud of dry ground | `OPENHOI_THAW_MUD_ABOVE` in the `weather` block of `common/defines.lua`, in degrees | [`weather.md`](mechanics/weather.md), section 1a |
| Rain that soaks, not floods: the most mud an hour of heavy rain makes, where the original's makes up to 0.05 on land without roads, so a mild, wet winter stays muddy for months; thawing ground is not capped | `OPENHOI_MUD_RAIN_GAIN_CAP` in the `weather` block of `common/defines.lua`, mud per hour | [`weather.md`](mechanics/weather.md), section 1a |
| Cool ground that dries: the mud land dries by each dry hour above nought and up to 15 degrees, on top of the original's 0.002 or so | `OPENHOI_MUD_DRYING_COOL` in the `weather` block of `common/defines.lua`, mud per hour | [`weather.md`](mechanics/weather.md), section 1a |
| Warm ground that stays muddy: the mud land loses each hour over 15 degrees, in the place of the original's 0.005, so that the monsoon's mud lasts as long as its rains | `OPENHOI_MUD_DRYING_WARM` in the `weather` block of `common/defines.lua`, mud per hour | [`weather.md`](mechanics/weather.md), section 1a |
| Fronts that dry over land: a front hands each land province it crosses only this share of its moisture, where the original's carries an ocean's moisture unchanged across a continent, so deserts and plateaus far inland rain as often as the coast | `OPENHOI_FRONT_LAND_HUMIDITY` in the `weather` block of `common/defines.lua`, a share from 0 to 1 | [`weather.md`](mechanics/weather.md), section 1a |
| Fronts that dry over arid land: the share of a front's moisture handed to land whose climate's humidity is below nought that season, so a front that reaches a desert or a dry plateau brings it little rain | `OPENHOI_FRONT_ARID_HUMIDITY` in the `weather` block of `common/defines.lua`, a share from 0 to 1 | [`weather.md`](mechanics/weather.md), section 1a |
| Frost that holds through a mild afternoon: frozen land thaws only above this temperature, where the original's thaws in any hour above nought | `OPENHOI_THAW_ABOVE` in the `weather` block of `common/defines.lua`, in degrees | [`weather.md`](mechanics/weather.md), section 1a |
| Thaw by the warmth: the frost frozen land loses each hour for each degree above its thaw temperature, where the original's loses the same whatever the warmth | `OPENHOI_THAW_PER_DEGREE` in the `weather` block of `common/defines.lua`, frost per hour per degree | [`weather.md`](mechanics/weather.md), section 1a |
| Dry cold that freezes: the frost land gains each hour for each degree below nought with no snow falling, up to all of it, where the original's creeps to a quarter or a half | `OPENHOI_DRY_FROST_PER_DEGREE` in the `weather` block of `common/defines.lua`, frost per hour per degree | [`weather.md`](mechanics/weather.md), section 1a |
| Years that differ: a year runs up to this many degrees warmer or colder than its climate, region by region and changing over the year, drawn from the game's seed so that every game has its own hard and mild winters | `OPENHOI_YEAR_WARMTH` in the `weather` block of `common/defines.lua`, in degrees | [`weather.md`](mechanics/weather.md), section 1a |
| Wet and dry years: a year's land runs up to this share wetter or drier than its climate's humidity, region by region | `OPENHOI_YEAR_WETNESS` in the `weather` block of `common/defines.lua`, a share of the climate's humidity figure | [`weather.md`](mechanics/weather.md), section 1a |
| Spells that differ: a stretch of weeks runs warmer or colder, and wetter or drier, than its year, drawn again every so many days over the same regions, so that a hard month may come in a mild year | `OPENHOI_SPELL_WARMTH` (degrees) and `OPENHOI_SPELL_WETNESS` (a share, as the year's) in the `weather` block of `common/defines.lua`, and `OPENHOI_SPELL_DAYS`, the days of each spell | [`weather.md`](mechanics/weather.md), section 1a |
| A climate's own swing: a climate or region swings from year to year and spell to spell this many times the defines' warmth and wetness, so that a place whose real years differ much can differ much, and a steady one stay steady | `swing = 2.5` in a climate of `map/openhoi_climates.txt` or a region of `map/openhoi_weather_regions.txt`, for the year or by season or month | [`weather.md`](mechanics/weather.md), section 1a |
| Warmth that swings apart from rain: a climate's or region's temperature differs from year to year and spell to spell this many times the defines' warmth, in the place of its `swing`, so that a coast's rain may differ much and its warmth little | `warmth_swing = 0.9` in a climate of `map/openhoi_climates.txt` or a region of `map/openhoi_weather_regions.txt`, for the year or by season or month | [`weather.md`](mechanics/weather.md), section 1a |
| Hard winters: a day this many degrees colder than its climate's summer swings twice as far with its year and spell, and in proportion between, so that winters differ from year to year more than summers and continents more than the tropics | `OPENHOI_WINTER_WARMTH` in the `weather` block of `common/defines.lua`, in degrees | [`weather.md`](mechanics/weather.md), section 1a |
| Winters and summers of the century: each winter and each summer has this chance of being far colder or far hotter than usual over a land the size of Europe, all season long, the long-run averages kept by the other years | `OPENHOI_EXTREME_SEASON_CHANCE` (a share, 0.2 for one in five), `OPENHOI_HARD_WINTER` and `OPENHOI_HOT_SUMMER` (degrees) and `OPENHOI_EXTREME_SEASON_CELL` (pixels of the map across), in the `weather` block of `common/defines.lua` | [`weather.md`](mechanics/weather.md), section 1a |
| Wet years cloud over: a wet year or spell lowers its land's bar for cloud by up to this much of the climate's precipitation figure, and hands its land more of a front's moisture; a dry one the opposite | `OPENHOI_WETNESS_CLOUD` in the `weather` block of `common/defines.lua` | [`weather.md`](mechanics/weather.md), section 1a |
| Weather regions: a group of provinces, land or sea, with its own rain, cloud and wind in the place of its climate's, and its own temperatures if it likes, so that the map's rain is grouped apart from its temperatures and the climate bitmap's 256 colours do not run out. The map editor paints a mod's climates by name, shows its regions, and keeps them right as provinces are split and merged ([`mapeditor.md`](mapeditor.md), section 2) | `map/openhoi_weather_regions.txt`: `name = { provinces = { 241 242 } summer_humidity = 0.3 winter_humidity = 1 precipitation = 0 }`, with any of a climate's weather figures and `winter_day`, `winter_night`, `summer_day`, `summer_night` | [`weather.md`](mechanics/weather.md), section 1a |
| The equator's row: under `southern_seasons`, the row of the map where the south's year begins, in place of the map's middle | `OPENHOI_EQUATOR` in the `weather` block of `common/defines.lua`, in pixels from the bottom of the map | [`weather.md`](mechanics/weather.md), section 1 |
| Cloud over the sea that stays without raining: the cloud a sea zone holds before any rains, in place of the original's half | `OPENHOI_SEA_RAIN_BAR` in the `weather` block of `common/defines.lua` | [`weather.md`](mechanics/weather.md), section 1a |
| Light snow in cold air: what falls halves for each so many degrees under nought, so a cold sky stays overcast for days with little snow, as cold air holds little water | `OPENHOI_COLD_PRECIPITATION_HALF` in the `weather` block of `common/defines.lua`, the degrees of each halving | [`weather.md`](mechanics/weather.md), section 1a |
| The size of a year's regions: the cells, in pixels of the map, a year's warmth and wetness are drawn for | `OPENHOI_YEAR_CELL` in the `weather` block of `common/defines.lua`, in pixels | [`weather.md`](mechanics/weather.md), section 1a |
| Frozen mud shown as none: on ground frozen enough that its mud counts for nothing, the weather map mode's tooltip and its mud shading show no mud, where the original shows ground both 100% muddy and frozen | nothing to supply; it follows `OPENHOI_FROZEN_GROUND_AT` | [`weather.md`](mechanics/weather.md), section 6 |
| Roads that soften mud, not stop it: above this infrastructure, roads no longer make less mud or dry it faster - the province's mud follows its weather as on roads of this level - and take their share off mud's toll on a march and on a load of supplies instead, none at the define and all of it at ten levels, damaged roads counting as they stand; at or under it, mud forms and tolls as in the original, where roads of ten levels keep a province free of rain's mud | `OPENHOI_MUD_ROADS_FROM` in the `weather` block of `common/defines.lua`, infrastructure from 0 to under 1 | [`weather.md`](mechanics/weather.md), section 1a |
| Mud that lasts through light frost: mud slows and taxes what crosses it until the ground is frozen to this share, where the original's stops at the first trace of frost, so a night's frost ends an autumn's mud; the province's ground icon follows it | `OPENHOI_FROZEN_GROUND_AT` in the `weather` block of `common/defines.lua`, a share of frost from 0 to 1 | [`weather.md`](mechanics/weather.md), section 1a |

### Effects of the mode's own

For events and decisions, beside the original's. The original does not know them and misreads the rest of a file
that uses one, so such a file works on this engine alone. Every one is in [`effects.md`](mechanics/effects.md), section 10. Each says in a tooltip what the mod words
for it, under the keys `OPENHOI_EFFECT_...` ([`scripttext.md`](mechanics/scripttext.md), section 4).

| Effect | What it does |
| --- | --- |
| `if = { limit = { ... } ... else = { ... } }` | Does its effects where the limit holds, those of `else` where not |
| `country_event = { id = N days = D }`, `province_event` too | The event comes D days later, its trigger asked on that day |
| `set_variable`, `change_variable`, `multiply_variable`, `cap_variable` | Reckon with a variable by a number or by another variable, `FROM.name` and `THIS.name` being another country's |
| `count_buildings` | Counts a building's levels in the provinces a country controls into a variable |
| `damage_building`, `damage_units` | Damage a province's buildings, which are repaired, and the units in it |
| `damage_stockpile` | Takes a share of a country's stockpile of one good or all |
| `remove_unit` | Takes a unit out of the game by its name |
| `convert_brigade`, `upgrade_brigade` | Make a brigade another type, at once and for nothing or by the upgrade's way with part of the work done; either may rename it, and a conversion may set its strength and organisation |
| `set_technology` | Puts a technology at a level, from a number or a variable |
| `add_leader_trait`, `remove_leader_trait`, `change_leader_skill` | Change a leader in service, or with `leader = all` every one; with `include_inactive = yes` those not in service too |
| `change_law`, `add_nukes`, `add_convoys` | Put a law in force, give nuclear bombs, transports and escorts |

### Conditions, decisions and modifiers of the mode's own

| What | How it is written | Spec |
| --- | --- | --- |
| A variable asked for a range, a most, or against another variable. Its line in a tooltip: `OPENHOI_CONDITION_VARIABLE_RANGE`, `OPENHOI_CONDITION_VARIABLE_MOST`, and each with `_NOT` | `check_variable = { which = x min = 5 max = 10 }`; each figure a number or a variable, `FROM.name` and `THIS.name` being another country's | [`triggers.md`](mechanics/triggers.md), section 9 |
| Which type of minister holds a post | `minister_of_security = prince_of_terror`, for any post, in any condition; a number is still a minister's id | [`triggers.md`](mechanics/triggers.md), section 9 |
| One decision offered against each country a condition holds for, a row of the list for each | `target = { limit = { ... } }` in the decision; the target is FROM in `allow`, the effects and the texts. In the AI's Lua, `scope:GetTarget()` | [`events.md`](mechanics/events.md), section 9.1 |
| A triggered modifier whose values go with a variable, in place of a ladder of them | `scale_by = x` and `research_efficiency = { 1 = 0.02 10 = 0.2 }` in `common/triggered_modifiers.txt` | [`modifiers.md`](mechanics/modifiers.md), section 5.1 |
| Events for a unit lost, a province captured and a month begun, every one whose trigger holds | `on_unit_lost`, `on_province_captured` and `on_monthly` in `common/on_actions.txt`; the condition `lost_unit = "name"`, worded by `OPENHOI_CONDITION_LOST_UNIT` and with `_NOT` | [`events.md`](mechanics/events.md), section 8.1 |

**Four defines are read no more.** `OPENHOI_AI_LENDS_UNITS`, `OPENHOI_LONE_BRIGADE_TAKES_NO_PLACE`,
`OPENHOI_WAR_EXHAUSTION_TO_NEUTRALITY` and `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP` were made choices.
A game made from files that still give one is told the choice that took its place.

## What a mod builds with

| What | Where | Spec |
| --- | --- | --- |
| Three folders of the mod's read in an enhanced game alone, which the original never opens | `interface/openhoi/`, `localisation/openhoi/`, `script/openhoi/` | [`gameoptions.md`](mechanics/gameoptions.md), section 5 |
| Windows of the mod's own, each page a Lua file drawn with Dear ImGui, reading the game and ordering by commands | `script/openhoi/windows/` | [`modwindows.md`](mechanics/modwindows.md) |
| Pages that fill a window of the game's own interface | A page that names a window, a screen and an opener | [`nativepages.md`](mechanics/nativepages.md) |
| A page's window declared by the mod and docked in a screen's or the top bar's, handed what the page gathered and asking the page to act; a key opening a country screen or a page's window | A page's `dock` and `Act`; `host = "hud"`; `act`, `open_screen`, `toggle_screen`, `toggle_page` in a key's `press` | [`nativepages.md`](mechanics/nativepages.md), section 7; [`uilanguage.md`](mechanics/uilanguage.md), sections 13.5 and 17.1 |
| A docked page shown the country the open screen is about; a mod's own screen opened and shut by a key of its own | the fact `chosen_country`; a screen page's `shortcut` (F9, F10, F13 to F24) | [`nativepages.md`](mechanics/nativepages.md), sections 7 and 8 |
| Interface elements the engine paints, with no texture | `built_in = { ... }` on an icon or a button; styles in `interface/openhoi/builtin_styles.txt` | [`builtin.md`](mechanics/builtin.md) |
| Articles in the Wiki and additions to its pages | `script/openhoi/wiki/` | [`wiki.md`](mechanics/wiki.md), section 6 |
| What Lua may read and order: the rules, the statistics, the playthrough record, the Wiki, the interface on screen, the map's camera, the program's memory | The global `OpenHOI3` | [`modwindows.md`](mechanics/modwindows.md), section 6 |
| A page of the program's memory, its most numerous and its largest objects, with a button that writes a memory report | `OpenHOI3.Memory.Read()`, `OpenHOI3.Memory.Objects()` and `OpenHOI3.Memory.Report()`, called as a page draws; BlackICE's page is Memory, under its Debug tab | [`modwindows.md`](mechanics/modwindows.md), section 6.11 |
| The sound effects: each one's volume read and set, a sound tried and stopped | `OpenHOI3.Sounds.List()`, `Volume(name)`, `SetVolume(name, percent)`, `Play(name)`, `Stop(name)`, `Playing(name)`, called as a page draws; kept as `sound_volumes` in the player's `openhoi_settings.txt` | [`modwindows.md`](mechanics/modwindows.md), section 6.12 |
| A condition only an enhanced game answers true | `has_global_flag = openhoi_enhanced` | [`effects.md`](mechanics/effects.md), section 3.1 |
| Windows declared in the interface language, window by window - the engine's own elements laid out and their faces drawn from the mod's themes, densities, styles and templates; the in-game interface on one plane that leans with the map's camera; materials written in its shading language; checked by the developer's `--uicheck`, read again as saved with `--uiwatch`, looked into with Ctrl+Shift+U | `interface/openhoi/ui/**/*.ui`; `plane` in `interface/openhoi/hud.txt`; shaders `interface/openhoi/ui/shaders/**/*.shade` | [`uilanguage.md`](mechanics/uilanguage.md) |
| A loading slideshow that keeps pictures of one group apart, and one that goes on where the last loading screen stopped | `groups` and `carry_on` in `loading_slideshow`, `interface/openhoi/frontend.txt` | [`frontendlook.md`](mechanics/frontendlook.md), section 2 |
| The loading screen drawn from the mod's declaration in the interface language, over its slideshow | `window = { name = "openhoi_loading" ... }` in `interface/openhoi/ui/**/*.ui` | [`uilanguage.md`](mechanics/uilanguage.md), section 11.9; [`frontendlook.md`](mechanics/frontendlook.md), section 2 |
| What stands on the map drawn from the mod's declaration in the interface language, for each thing marked: a battle's marker in the `combat_status` billboard's place | `marker = { name = openhoi_battle_marker ... }` in `interface/openhoi/ui/**/*.ui` | [`uilanguage.md`](mechanics/uilanguage.md), section 11.7; [`combatview.md`](mechanics/combatview.md), section 8 |
| How small the interface is drawn in a small window: under it the canvas has less room instead; and a density had by itself on a canvas narrower than it says, whatever the player chose | `canvas = { least_scale = 0.75 }`; `density = { ... below = 1900 offered = no }`, in `interface/openhoi/ui/**/*.ui` | [`uilanguage.md`](mechanics/uilanguage.md), sections 8.3 and 18 |
| A declaration for a window inside a named window alone, where the files give two screens' windows one name - a list's rows by the window they are made for too | `window = { name = "parent/window" ... }` | [`uilanguage.md`](mechanics/uilanguage.md), section 11.2 |
| A save chosen in the lobby read on a thread of its own, the lobby drawing on; told to the mod's declared lobby | the facts `save_loading` and `save_name` | [`frontend.md`](mechanics/frontend.md), section 3 |
| The lobby going as Play is pressed, its declared window told and the map taken down to black, before the loading screen; the main menu going the same as Continue is pressed | `leave` in `game_start`; the fact `leaving` | [`frontendlook.md`](mechanics/frontendlook.md), section 3 |
| An event fired for the player once a new game has opened, the camera come down | `opening_event` in `game_start` | [`frontendlook.md`](mechanics/frontendlook.md), section 3 |
| The main menu's declared panel dimmed rather than hidden under what opens over the menu | the fact `dimmed` | [`uilanguagenotes.md`](mechanics/uilanguagenotes.md) |
| The Wiki's window coming in and going as a mod's `window_motion` says (its `time`, `slide` and `fade`) | `window_motion` for the window `openhoi_wiki` | [`frontendlook.md`](mechanics/frontendlook.md), section 8 |
| A diplomatic offer's declared icon told the offer is running out, where the original blinks it | the state `urgent` | [`uilanguage.md`](mechanics/uilanguage.md), section 9.3 |
| The statistics' pages in a mod's declared window: its table without the columns that say nothing, its pies, an index of the pages and their groups as tabs, each a window of the mod's own; the pages' names, and what a column, a row or a press of a head means, in the mod's words | the table `openhoi_ledger_table`, the places `openhoi_ledger_pages`, `openhoi_ledger_tabs` and `openhoi_ledger_pies`, the windows `openhoi_ledger_page`, `openhoi_ledger_group`, `openhoi_ledger_tab`, `openhoi_ledger_pie`, `openhoi_ledger_slice`; `OPENHOI_LED_PAGE_<number>`, `OPENHOI_LED_TIP_<key>`, `OPENHOI_LED_SORT_TIP` | [`statistics.md`](mechanics/statistics.md), section 4 |
| The camera's lean swayed by its motion; the names and the counters faded in and out as the camera crosses the heights that show them; what lies under a country screen blurred in place of its picture, the minimap and outliner kept up | `tilt_sway`, `layer_fade`, `screens_blur`, `screens_dark` in the map look | [`mapdraw.md`](mechanics/mapdraw.md), section 9; [`countryviews.md`](mechanics/countryviews.md), section 6 |
| Another look for the map under each theme of the declared interface, taken at once as the theme is switched: its colours for the countries, figures for its effect files, the screen's grade and vignette, the names' colour, the minimap's, what lies behind a country screen | A further `map_look = { theme = <name> ... }` in `interface/openhoi/maplook.txt`, laid over the first; `effect_figures`, `grade_shadows`, `grade_lights`, `vignette_from`, `name_colour`, `name_colour_lit`, `province_name_colour`, `province_name_colour_sea`, `province_name_edge_sea`, `minimap` | [`mapdraw.md`](mechanics/mapdraw.md), section 9 |
| Mouse cursors of its own for each theme of the declared interface, or the game's own in place of the mod's, changed at once as the theme is switched | `cursors` in the `theme`: a folder with the original's thirteen names, or `original` | [`cursors.md`](mechanics/cursors.md), section 5 |
| A lamp over the political map: the player's own land in the light, his allies' nearly, the rest in the dusk, the light running out softly over the borders; in the lobby on the chosen country | `lamp = { allies seen spread time nobody }` in the map look; `OpenhoiLight`, `OpenhoiLightOf` and `OpenhoiLightShare` in a land or water effect | [`mapdraw.md`](mechanics/mapdraw.md), section 9 |
| The unit counters travelling to where they come to stand instead of being there at once: from province to province, to a new order's side, as a stack makes room; their pointers turning, coming out and going in; a counter fading as it comes or goes and answering as it is selected; the arrows, the hierarchy's lines and the battle markers with them. The player's box switches it off | `openhoi_counter_motion = { move turn fade appear touch way }`; `appear`, a counter new to the map fading in by the wall's clock whatever the game's speed in the map look; the box `openhoi_unit_motion_checkbox` in `openhoi_controls_options`; `unit_motion` in `openhoi_settings.txt` | [`mapunits.md`](mechanics/mapunits.md), section 13 |
| The arrow of a selected unit's way filling evenly from hour to hour, on the leg the unit walks, in one motion with its counter, instead of a step an hour | With `openhoi_counter_motion` and the player's box; the parameter `OpenhoiFill` in the mod's `gfx/FX/arrow.fx` for an end between two cuts | [`mapunits.md`](mechanics/mapunits.md), section 14 |
| The player's battles, and his allies' where he sees the province, shown on the ground between the counters, telling no more of the enemy than the rest of the interface does: tracers and shells to and fro, the winner's more and closer, smoke, burning vehicles; two lines of ships at sea; formations of bombers and the stick of their bombs, fighters turning about each other; by day and by night, dying away as the battle ends, holding its breath while the game is paused. The player's box switches it off | `openhoi_battle_effects = { most light_day light_night smoke paused fire glow own_tracer enemy_tracer smoke_colour dust water }` in the map look, a theme's too; the box `openhoi_battle_effects_checkbox` in `openhoi_controls_options`; `battle_effects` in `openhoi_settings.txt` | [`mapbattles.md`](mechanics/mapbattles.md) |
| A second, small view of a battle's marker from far off, opened and closed as the camera crosses a height or the pointer comes onto it | `views = { opens closes size grip as wait }` in a `marker`; `far = { at size opacity }` and `seen_from` on its parts | [`uilanguage.md`](mechanics/uilanguage.md), section 11.7; [`combatview.md`](mechanics/combatview.md), section 8 |
| A marker for the land battles of the player's allies, in provinces he sees: a kind of its own under his own battles' markers, with no more of the enemy than the counters show him, a tooltip saying whose battle it is, and no press. The player's box switches it off, the battles' effects for them with it | the `marker` `openhoi_allied_battle_marker` with `most` and `fades`; `OPENHOI_ALLIED_BATTLE_TIP`, `OPENHOI_ALLIED_BATTLE_TIP_SHARE`, `OPENHOI_ALLIED_BATTLE_TIP_UNKNOWN`; the box `openhoi_allied_battles_checkbox` in `openhoi_controls_options`; `allied_battles` in `openhoi_settings.txt` | [`combatview.md`](mechanics/combatview.md), section 8 |
| The game's own sounds played the mod's way: at a pitch of its own, and heard once where several things start one together (several event windows coming up at once) | `interface/openhoi/sounds.txt`: `sound = { name = ... pitch = ... once = yes volume = ... length = ... muffle = ... }` | [`frontendlook.md`](mechanics/frontendlook.md), section 8.5 |
| The battle plans' option keys put where a mod's declared window has a place for them | the place `openhoi_option_keys` | [`battleplans.md`](mechanics/battleplans.md), section 9; [`uilanguage.md`](mechanics/uilanguage.md), section 11.4 |
| An element a declared window draws the face of itself, and all it holds, drawing nothing | `draw = face`; the engine's own meta `openhoi_bare` on what it builds so | [`uilanguage.md`](mechanics/uilanguage.md), section 10.3 |
| The main menu's scene of drifting layers, its continue and credits sections, windows of their own, and the words of its credits key while the credits roll | `scene` in `main_menu`, `interface/openhoi/frontend.txt`, which a window stands by as `window:openhoi_menu_scene`; `openhoi_menu_continue`, `openhoi_menu_credits`; `OPENHOI_MENU_HIDE_CREDITS` | [`frontendlook.md`](mechanics/frontendlook.md), section 4 |
| Text kept on one line, drawn smaller where it would not fit | `openhoi_one_line` | [`interface.md`](mechanics/interface.md), section 9 |
| The top bar's window of the mod's own | `openhoi_topbar` | [`topbar.md`](mechanics/topbar.md), section 15 |
| The technology screen in pages and branches, its folders' trees drawn by the mod, its search, what a technology needs and does | the window `openhoi_tech_tabs` with the keys of the two pages, `openhoi_tech_page_tree` and `openhoi_tech_page_skills`, and one a branch, `openhoi_tech_tab_<branch>`; `openhoi_tech_branch_<branch>`; `openhoi_techtree_<folder>`, with the place `openhoi_tech_others` for a technology it names no place for, in the skills for a theory or practical; `openhoi_tech_other_folders` with its key `openhoi_tech_other_folder`, for a folder a submod adds; `openhoi_tech_search`, `openhoi_tech_found` and its line `openhoi_tech_found_entry`; the place `openhoi_tech_needs` with its line `openhoi_tech_need_entry`; `openhoi_tech_effect_entry` | [`technologyscreen.md`](mechanics/technologyscreen.md), sections 7 and 8 |
| A tick "Auto renew" by the research queue: off, the next level of a technology does not stay on the queue as a level is finished | `openhoi_tech_renew` with `auto_renew_checkbox`; `auto_renew_research` in `openhoi_settings.txt` | [`technologyscreen.md`](mechanics/technologyscreen.md), section 6.1 |
| The technology screen's home, its folders' tiles and its way back | `openhoi_tech_home`, `openhoi_tech_bar`, `openhoi_tech_back`, `openhoi_tech_folder`, `openhoi_techhome_<folder>`, `openhoi_techfolder_<folder>` | [`technologyscreen.md`](mechanics/technologyscreen.md), section 8 |
| What a theatre asks for in a window of its own, each kind of unit a line in words, with one key to order it all; the key on the theatre's line opens it in place of ordering at once | `openhoi_theatre_needs` (`title`, `needs`, `build`, `close`), its line `openhoi_theatre_need` (`counter_type`, `name`, `count`) | [`productionscreen.md`](mechanics/productionscreen.md), section 10 |
| The theatre screen's forces as a list of rows | `openhoi_theatre_forces`, `openhoi_theatre_force_entry` | [`theatresscreen.md`](mechanics/theatresscreen.md) |
| The province view's buildings apart: in the view those that stand there or are on their way, and by a key at its side the rest, what may be built now first | `openhoi_province_add_key` (`open`), `openhoi_province_add` (`list`, `close`) | [`provinceview.md`](mechanics/provinceview.md), section 4 |
| The ship of the statistics' ships sunk whose sinker the game has forgotten, said to be not known | the text `OPENHOI_LED_NOT_KNOWN` | [`statistics.md`](mechanics/statistics.md), *Ours* |
| What is being placed from the deploy menu by its name, and a key back to all that wait | `openhoi_deploy_placing` (`placing_name`, `back`) | [`mapunits.md`](mechanics/mapunits.md), section 6 |
| All the land, air or sea units waiting in the deploy menu placed in one province by one press and one click | `openhoi_deploy_all` (`land`, `air`, `sea`, `stayed`); its words `OPENHOI_DEP_...` | [`mapunits.md`](mechanics/mapunits.md), section 6 |
| A battle's signs saying whom each helps and hinders, in a declared battle window | the texts `OPENHOI_BT_HELPS_ATTACKER`, `OPENHOI_BT_HINDERS_DEFENDER`... - `OPENHOI_BT_...` | [`combatview.md`](mechanics/combatview.md), section 12 |
| The Order of Battle's line from a unit to its commander | `openhoi_branch` | [`oobbrowser.md`](mechanics/oobbrowser.md) |
| The battle plan editor's pen and its tooltip | `openhoi_plan_pen`; `OPENHOI_BP_TOOLTIP_TOOL_PEN` | [`battleplans.md`](mechanics/battleplans.md), section 9 |
| What the colours of an election's ring are, a line for each party with votes | `openhoi_election_parties` (`list`), its line `openhoi_election_party` (`legend_color`, `title`) | [`messages.md`](mechanics/messages.md), section 4.2 |
| Another country's offer as a popup in a pile, all but the top bar blurred behind it, Enter and Escape answering the one on top | `openhoi_offer` (the elements of `DefaultDialog`; its two buttons' shortcuts are the keys; the fact `from`) | [`agreements.md`](mechanics/agreements.md), section 10 |

What a file meant for both engines may hold is in [`enhanced.md`](enhanced.md), *The shape*.

## What an enhanced save holds

A faithful game's save is the original's, key for key. An enhanced game's has keys of this engine's beside them
([`savegame.md`](mechanics/savegame.md), sections 21 to 38).

| Key | What it holds |
| --- | --- |
| `openhoi_rules`, `openhoi_rules_form` | The game's rules in one line - the fixes gone without and the choices taken - and the form that line is written in |
| `openhoi_engine` | The version of the engine that wrote the save |
| `openhoi_replay` | The save's place in the recording kept beside it |
| `openhoi_observer` | That the game is watched and played by nobody, the country standing in for a person and its events' answers |
| `openhoi_wiki_intel` | Whether the Wiki's fog of war is on |
| `openhoi_statistics` | The statistics record |
| `openhoi_playthrough` | The playthrough record |
| `openhoi_notes` | The player's notes and articles in the Wiki |
| `openhoi_combat_reports` | The record of finished battles. `openhoi_combat_report` is the older form, still read |
| `openhoi_size` | A battle's side by unit type, only the types it has |
| `openhoi_battle_damage` | The damage of the units in the land battles being fought |
| `openhoi_manpower_record` | A country's manpower over thirty days |
| `openhoi_event_candidates` | A country's candidate events (the fix `saved_event_candidates`) |
| `openhoi_open_events` | The events waiting for a player's answer (the fix `saved_open_events`) |
| `openhoi_text_colors` | In a battle plan, the colour of each text sign (the choice `coloured_plan_texts`); in a saved `.pln` file too |
| `openhoi_automation` | What a player other than the host has handed to the AI, in a multiplayer game; in any game, not the mode's alone |
| `openhoi_delayed_events` | The events an effect ordered for a later day |
| `openhoi_units_to_go` | The units on their way out of the game and why, until the hour ends |
| `openhoi_hour_events` | The units lost and provinces taken that `on_unit_lost` and `on_province_captured` have not told yet, until the hour ends |
| `openhoi_traits_taken` | The traits an effect took from a leader |
| `openhoi_inactive_leaders` | The leaders not in service whom an effect changed |
| `openhoi_fixed_build_cost`, `openhoi_fixed_build_time` | The price a file fixed for a line of the build queue |
| `openhoi_division_names`, `openhoi_name_scheme` | A player's own division names: each template's text and each text's count; and the text a line of the build queue is named by |
| `openhoi_quiet_decisions` | The decisions a country has taken out of its alert |
| `openhoi_own` | In a convoy's block: it is the country's own; 1 where a player made it so, 0 where the AI did |
| `openhoi_sea_avoid`, `openhoi_sea_never`, `openhoi_sea_by_hand` | The seas a country's convoys avoid and never enter, and those of them a player marked |
| `openhoi_convoy_danger`, `openhoi_last_war_change` | How dangerous a country knows each sea to be for its convoys; and the hour a war of its last began or ended, for a day |
| `name` in a province's block | The name `change_province_name` gave it (the fix `saved_province_names`). The original's loader knows the key, its save never has it |
| `openhoi_sectors` | Each corps' stretch of the front, and the day a division was last given to another theatre (the choice `front_sectors`) |
| `openhoi_reserve_rebase` | What an air reserve still owes for a change of base (the choice `air_reserve_rebase`) |
| `openhoi_days_encircled`, `openhoi_days_sieged` | How many days a province has been cut off |
| `openhoi_energy_conversion`, `openhoi_crude_oil_conversion` | A country's own conversions |

## In every game, not the mode's

These carry the engine's prefix and are there in a faithful game too.

| What | Where | Spec |
| --- | --- | --- |
| The player's settings of this engine's own | `openhoi_settings.txt`, beside the original's `settings.txt` | [`settings.md`](mechanics/settings.md) |
| The multiplayer port, on the options' Game tab | `openhoi_port_label` and `openhoi_port_value` in the mod's `openhoi_game_options` | [`gameoptions.md`](mechanics/gameoptions.md), section 3 |
| Compressed saves. On by default in an enhanced game, off in a faithful one | `openhoi_compress_saves_checkbox` and `openhoi_compress_saves_label` in `openhoi_game_options`; `OPENHOI_OPT_COMPRESS_SAVES_TIP` | [`savegame.md`](mechanics/savegame.md), section 30 |
| The options' Accessibility tab: a fifth tab, where a mod gathers what helps somebody who sees or hears badly or cannot bear motion. Any of the engine's own rows may stand in it instead of on the tab named below - the interface's scale, its density, the cursors, *Legacy map*, how things move - and one of its own: how fast the interface moves, or that it does not, a slider in force as it is let go | The mod's windows `openhoi_accessibility_options` and `openhoi_accessibility_tab`, the second with the key `openhoi_settings_tab_accessibility`; `openhoi_interface_speed_label`, `openhoi_interface_speed_slider` and `openhoi_interface_speed_value`; `interface_animation_speed` in `openhoi_settings.txt`. Text `OPENHOI_OPT_OFF` | [`gameoptions.md`](mechanics/gameoptions.md), section 3; [`uilanguage.md`](mechanics/uilanguage.md), sections 14.2 and 14.3 |
| A part of the options' Audio tab: how loud each sound of the game is, in the mod's groups, each opened to its sounds; heard as a slider moves, put back where the options are left without Apply | The mod's window `openhoi_sound_options`, with `openhoi_sounds_list` and `openhoi_sounds_reset_all`; its rows `openhoi_sound_group_entry` and `openhoi_sound_entry`; `sound_group` in `interface/openhoi/sounds.txt`; `sound_volumes` in `openhoi_settings.txt`. Texts `OPENHOI_WIN_SOUND_...`, by a sound's name | [`gameoptions.md`](mechanics/gameoptions.md), section 3; [`sound.md`](mechanics/sound.md), section 9 |
| Rows on the options' Video tab: the display the game is on, the interface's scale, the game's cursors or the system's | The mod's window `openhoi_video_options`, with `openhoi_adapter_label`, `openhoi_adapter_value`, `decrease_openhoi_adapter_button` and `increase_openhoi_adapter_button`; `openhoi_ui_scale_label`, `openhoi_ui_scale_slider` and `openhoi_ui_scale_value`; `openhoi_cursors_checkbox` and `openhoi_cursors_label`. Texts `OPENHOI_OPT_ADAPTER_PRIMARY`, `OPENHOI_OPT_ADAPTER_OTHER` | [`gameoptions.md`](mechanics/gameoptions.md), section 3 |
| Rows on the options' Video tab for a declared interface's theme and density, in force as an arrow is pressed | The mod's window `openhoi_interface_options`, with `openhoi_theme_label`, `openhoi_theme_value`, `openhoi_theme_prev`, `openhoi_theme_next`, `openhoi_density_label`, `openhoi_density_value`, `openhoi_density_prev` and `openhoi_density_next`; `ui_theme` and `ui_density` in `openhoi_settings.txt`. Texts `OPENHOI_DENSITY_DEFAULT`, and each theme's and density's own `title` | [`uilanguage.md`](mechanics/uilanguage.md), section 18 |
| Rows on the options' Controls tab: how much a mod's interface sways with the camera, how much the camera itself sways, whether the right button held drags the map, whether the unit counters travel, whether the battles show on the map, whether the allies' battles do | The mod's window `openhoi_controls_options`, with `openhoi_interface_sway_label`, `openhoi_interface_sway_slider` and `openhoi_interface_sway_value`; `openhoi_camera_sway_label`, `openhoi_camera_sway_slider` and `openhoi_camera_sway_value`; `openhoi_right_drag_checkbox`; `openhoi_unit_motion_checkbox`; `openhoi_battle_effects_checkbox`; `openhoi_allied_battles_checkbox`; `interface_sway`, `camera_sway`, `right_drag`, `unit_motion`, `battle_effects` and `allied_battles` in `openhoi_settings.txt`; `turn_sway` in the map look | [`gameoptions.md`](mechanics/gameoptions.md), section 3; [`mapdraw.md`](mechanics/mapdraw.md), section 9; [`map.md`](mechanics/map.md), section 8 |
| The window mode's words | `OPENHOI_WINDOW_MODE` and `OPENHOI_WINDOW_MODE_...`, where a mod gives them | [`gameoptions.md`](mechanics/gameoptions.md), section 3 |
| Elements that keep their size when the interface is scaled | `openhoi_unscaled = { ... }` in a mod's interface files | [`interface.md`](mechanics/interface.md), section 9 |
| How a mod sets up a game nobody plays | `common/openhoi_headless.txt` | [`headless.md`](mechanics/headless.md) |
| The machine, the graphics card and the program's memory in the log, and a memory report written by itself where the memory reaches 12 GB | `openhoi3.log` and `memory-<time>.log` in the player's folder's `logs` | [`logs.md`](mechanics/logs.md), sections 6 and 7 |
| The map inspector and editor, for mapmakers | From the launcher; `openhoi_mapeditor.txt` in the player's folder, `map/openhoi/mapcheck.txt` in the mod | [`mapinspector.md`](mapinspector.md); [`mapeditor.md`](mapeditor.md) |

What the engine does differently from the original in every game is [`compatibility.md`](compatibility.md).

## Keeping this page

`tests/OpenHOI3.Tests/Docs/EnhancedFeaturesTests.cs` reads this page beside the sources and fails where:

- a fix or a choice has no row under *Fixes* or *Choices*, or a row there names something that is neither;
- a fix a running game cannot switch does not say "set as the files are read", or another fix says it;
- a name beginning `openhoi_` that the sources spell out in a string is nowhere on this page;
- a key beginning `OPENHOI_` in the sources is not here, by itself or in a family written with three dots after its
  last underscore, or a family written here is one the sources no longer have;
- a link leads to no file.

So a feature for an enhanced game gets its row here in the session it is built. A name the engine uses only inside
itself goes into the test's short list instead, with what it is.

# BlackICE on the enhanced engine: the plan

How the enhanced mode (`enhanced.md`) reaches BlackICE and its players. **Planned with the user on 2026-11-21**; each
step says whether it is built. The next release of BlackICE, version 16, plays on both engines - the original with its
injected DLL, and this one in the enhanced mode. Releases after it are made for this engine alone.

The shape of the mode is `enhanced.md`, *The shape*; the launcher and how a mod names its engine are `launcher.md`.
This file is the order of work across the two repositories and what was decided for it.

## Decided, 2026-11-21

- **BlackICE on the normal engine is far enough to build on.** Playing it (`mechanics/mods.md`, section 7) no longer
  waits. **Stage 2 there is finished** by the user's word the same day, and BlackICE's working copy holds
  `common/openhoi_enhanced.txt` from then on: every game made from it is an enhanced one, and the faithful saves are
  no reference for it - "If we need more references we will make them again."
- **The engine is a core part of the mod's release**, not a part of the installer a player may leave out.
- **The launcher is shipped with it, and plays the base game too. Both are installed with each version of the mod**,
  in its own folder - the engine in `tfh/mod/<mod>/engine/`, the launcher in `tfh/mod/<mod>/launcher/` - so that a new
  version of the mod brings a new launcher and none has to stay compatible with an older one. The launcher takes the
  engine beside it as its own (`launcher.md`, section 2), so the one copy plays Their Finest Hour, BlackICE and every
  mod that names no engine. The installer's shortcut to
  `hoi3_tfh.exe -mod=...` has never been released, version 16 being its first, so the shortcuts are free to be made
  anew: one to the launcher, one to the original with the mod.
- **An enhanced game's saves have a folder of their own**, `save games/openhoi` in the player's folder: they hold keys
  the original does not know, and kept apart nobody loads one there.
- **Whatever a mod holds for this engine is in a subfolder of its own or carries a prefix**, so that it is plain what
  is the new engine's and nothing of it is mistaken for the original's:

  | what | where |
  | --- | --- |
  | the file that turns the mode on | `common/openhoi_enhanced.txt` |
  | other data files of ours | `common/openhoi_*.txt` |
  | Lua for this engine | `script/openhoi/`, required with a slash: `require('openhoi/x')` |
  | elements of the mod's inside the game's own windows | `interface/openhoi/` |
  | windows of the mod's own, a page a file | `script/openhoi/windows/` and the folders below it |
  | their texts | `localisation/openhoi/` |
  | an enhanced game's saves | `save games/openhoi/` |
  | an engine a mod ships | `tfh/mod/<mod>/engine/` (`launcher.md`, section 2) |
  | a launcher a mod ships | `tfh/mod/<mod>/launcher/` |

  A scalar key inside a file the original reads - `engine = "..."` in the descriptor, a define - is the one thing that
  has neither, being a key and not a file.
- **The first pages of BlackICE's utility to be made native**: one that only reads (a country's modifiers or its
  flags) and one that posts commands (the conversion of resources), so that the interface for a mod's windows is
  proven both ways before the rest follow.

## The steps

1. **The mode's skeleton, in this repository. Built 2026-11-21** (`enhanced.md`, *The shape*):
   `common/openhoi_enhanced.txt` and its `without` list (`CRulesReader`) - and since 2026-12-14 its `with` list, the
   mod's choices; the rules a game carries (`CRules` on
   `CGameState.Rules`), in the state's hash as its last part and in the play checksum; an enhanced save's two keys,
   `openhoi_rules` and `openhoi_engine`, and its folder; `OpenHOI3.Enhanced` and `OpenHOI3.Fixes` for a mod's Lua; and
   one fix behind it as proof, a minister's technology decay. 18 tests.
2. **Releases of the engine. Built 2026-11-21, and none made yet** (`launcher.md`, sections 2 and 7): a version of
   its own in `engine.txt`, the one program serving both modes - `openhoi3-<x>` on a clean tree tagged `v<x>`, the
   date and commit for a build between two (`tools/engine_version.ps1`); `tools/build_release.ps1`, which packs the
   engine, the launcher and the two together as archives with their SHA-256 and the release's notes, and prints the
   commands that publish them on the repository's releases - the tag's page being the link to the source the GPL asks
   a mod's release to carry (`launcher.md`, section 10); and a launcher taking the engine beside its folder as its
   own. **The first tag and its publishing are the user's to do.**
3. **The engine into BlackICE's repository. Written 2026-11-21, in that repository's working copy; tried by the user
   the same day against the releases he built, v0.1.1 and v0.1.2, the mod naming `openhoi3-0.1.2`.** The version the mod is made for is one
   line, `ENGINE_VERSION` in its `releaseCommon.py`, and never the binary (`launcher.md`, section 9);
   `installer/fetchEngine.py` fetches that release's two archives, checks them against its `SHA256SUMS.txt`, refuses
   an engine whose `engine.txt` names another version, and unpacks them - or takes them from this repository's
   `export/release` with `--from`; `engine = "..."` is stamped into the descriptor as a release is made. **The
   working copy's descriptor names no engine**, so that a developer plays it on whatever engine he has built, the
   launcher's own; nothing links an export into the working copy, and the mover of files, which clears only the
   mod's own folders, needed nothing.
4. **The installer. Written the same day, and installed and played by the user: "Install test2 works great."** The
   engine and the launcher into the mod's own `engine` and `launcher` folders, with each version of the
   mod, as part of the mod and not a component of their own; two shortcuts, "(OpenHOI3)" to the launcher with
   `--install=` and `--mod=` naming the install and this version (`launcher.md`, section 6), and "(original game)"
   to `hoi3_tfh.exe`; on a 32-bit Windows the engine, the launcher and their shortcuts are left out and the system
   check page says so; an uninstall and the removal of an older version take the mod's folder whole, the engine
   with it; `--no-engine` builds for the original alone; the fetch is a step of the release workflow. About 100 MB
   more in an installer of about 900 MB, under its limit.
5. **What a file for both engines may hold. Written 2026-11-21**, as `docs/openhoi/README.md` in the mod's
   repository - scalar keys only, new files under `common/`, nothing new in history (`enhanced.md`, *The shape*), the
   naming above, and how to try a change on both - with the third switch in the mod's Lua: `script/autoexec.lua` sets
   `G_OPENHOI` and `G_OPENHOI_ENHANCED` from the global this engine gives. **The gate for a new condition is built
   since 2026-11-30**: script that leans on a condition the original does not know stands it beside
   `has_global_flag = openhoi_enhanced`, which the original answers false and the enhanced mode true without the flag
   being set (`mechanics/effects.md`, section 3.1); the mod's document says so in its rule 6, where it forbade such
   conditions until then.
6. **The first features.** Both are built, the first on 2026-11-21 and the second from 2026-11-22.
   - *More game options*. **Built 2026-11-21** (`mechanics/gameoptions.md`, section 5): two more rotating autosaves,
     scrolling at the screen's edge and where an event's window comes up, as four rows on the game options' **Game
     tab** - not a tab of their own, by the user's choice: the window's four tabs fill its width, and a fifth in
     `settings.gui` the original would draw. **The mod declares the rows' elements itself**, in
     `interface/openhoi/gameoptions.gui`, which this engine reads in an enhanced game after the other `.gui` files -
     the first use of that folder, and the way the utility's windows are to come - and **every word is the mod's
     localisation**, `localisation/openhoi/options.csv`: the engine words nothing (both the user's, 2026-11-21). Kept
     in `openhoi_settings.txt` beside `settings.txt`. A tab of their own can come with the release made for this
     engine alone.
   - *The utility as windows of its own*, with the two pages above first. **Built 2026-11-22 as far as a page that
     reads** (`mechanics/modwindows.md`): **drawn with Dear ImGui by the page's own Lua** - the user's decision of that
     day, on seeing the first shape, pages laid out in the original's `.gui` elements, which he did not like the look
     of and which is gone. One window on Insert - a tab for each group of pages, the tab's pages down its left, the page chosen beside them (the user's, the same day); a page for each file of `script/openhoi/windows/`, its
     `Collect` reading the game now and then and its `Draw` drawing every frame with `OpenHOI3.ImGui`, given no game
     to ask; and the first pages, BlackICE's Active Flags and Global Flags. **And the first page that changes the
     game**, the same day: the conversion of resources, a setting of a country's own with its command
     (`mechanics/ic.md`, section 4.1), read and ordered by BlackICE's Resource Conversion page - a page gives an
     order as it draws and the screen posts it (`mechanics/modwindows.md`, section 6.1). **And eight more pages**, the
     same day: the Inspector's Active Variables and Active Event Modifiers, and Game Info whole - Traits, Generals,
     Modifiers, Techs, Units, Unit Models - on BlackICE's own data functions, which run here as they are
     (`mechanics/modwindows.md`, section 6.3). **And Country Info whole**, the same day: Country Modifiers,
     IC Days, Puppets, Strategic Res., Strategic Trades, Global Market, National Focus, Minister Buildings and the
     three AI forms, their setters posting the original's `CSetVariableCommand` as the page gathers, which goes the
     way of a player's order (section 6.1). **And Setup**, the same day, with nothing asked
     of the engine: Country - the country every page reports on, the mod's Lua global `G_PlayerCountry` as on the
     original - and Misc. Its Special page, which moves the original's 3D unit sprites aside for the sake of a
     32-bit address space, is left out: this engine loads none, and a page writes nothing into an install.
     **And Stats**, the same day: Setup, which switches the mod's collection of statistics and edits its list of
     countries, and Statistics, which reads the run's files and draws a line a series (`PlotLines`). Not carried
     over: all series in one plot, the dates under the mouse, the mod's external plotting tool. **The collection
     itself, the mod's Lua from the ministers' ticks, does not work on this engine** (the user's, having tried
     it) and is set aside: **since 2026-11-24 the page reads a record of the engine's own** - every country's
     figures a day, kept in the game and its save, the collection a rule of the lobby, and the Setup page gone
     (`mechanics/statisticsrecord.md`, section 9) - and the sliders' and trade AI's pages are in the game's own
     screens since the same day (`mechanics/nativepages.md`).
     **And Options and Help**, the same day. Help's three pages - Misc, Ministers + Buildings, National Focus -
     are the mod's text and data drawn. Options is one page, Utility Options, on the window's own settings, which
     the engine holds and a page reaches through `OpenHOI3.Window` (`mechanics/modwindows.md`, section 6.4): the
     key that shows it, its look, its text size, its layout. The overlay's Game Settings and Custom Auto-Saves
     pages are no pages here - they are the game options' rows (step 6, above) - and its crash reports and debug
     console are BiceLib's own.
     **And three of the Inspector's larger pages**, the same day: Province Buildings, on the mod's own data and
     a read of a province's figures in BiceLib's shape; OOB Browser and OOB Report, on a read of a country's whole
     order of battle, the tree and the counts made in the mod's Lua (`mechanics/modwindows.md`, section 6). The
     browser's "Move to" is not there: a page has no way to move the map.
     **The Inspector's last three**, by the user's word of that day (`enhanced.md`, *Interface*): the Unit
     Inspector and the Custom Mapmode are **not to be pages** - the first goes into the game's own unit panel, on
     new kinds of element, the second into the engine as a list a right click on a map mode's button opens - and
     Combat Reports stays a page, on a record of finished battles the engine is to keep.
     **Combat Reports is built**, the same day: the engine keeps a report for every battle that ends, in the game
     and in an enhanced save (`mechanics/combatreports.md`), and BlackICE's page counts a country's over a period
     and lists its last sixteen - with none of the DLL's files, campaign numbers and sessions, a save loaded having
     its own record with it.
     **The other two are built since**, in the engine's own interface: the unit inspector on 2026-11-22, as the card of
     a whole unit opened from the ribbon over its brigades in an enhanced game (`mechanics/brigadecard.md`, section 7),
     and the custom map mode on 2026-11-24, a list a right click on the Infrastructure, Resources or Supply button
     opens (`mechanics/custommapmodes.md`) - both tried with `--click` and not reviewed in play. **The two reads Country Modifiers asked of BiceLib are built** the
     same day, `OpenHOI3.OffmapIc` and `OpenHOI3.Trickleback`, the first with the fix `offmap_ic` it reads. The setting's effect for script is not wanted for now (`enhanced.md`, *Rules*). Agreed, 2026-11-22: **no single file that registers the pages** - one a submod would have to
     overwrite - but a file a page, found by listing a folder over every layer; and the widgets a page may ask for
     grow as pages need them ("lets not limit ourselves"). What a mod declares in `.gui` files stays for what stands
     inside the game's own windows, as the game options' rows do.
   - **The fact base's reading is done, 2026-11-22** (`reversing/findings/FINDINGS-guifolders.md`): the original
     never opens a subfolder of `interface`, `localisation` or `script` - its listing takes one folder and drops
     directories, and `script` is not listed at all, a file there opened only by a `require` that names it, with a
     slash and not a dot; a top-level window no code asks for is an unused type; an extra child of a window the
     original makes is built, shown and drawn; and an unknown kind inside a `.gfx` type block is a null write as it
     loads, so no new kind goes into a `.gfx` file the original reads. So everything of this engine's in the three
     folders is in their `openhoi` subfolder, the localisation tables with it since that day.
7. **The fixes and the rules** of `enhanced.md`, *BiceLib's features, each one's place*, one at a time, each with its
   name in `CFixes` or its define, a test for each arm, and where the DLL needs it for the original a second
   declaration in the mod.

## A game nobody plays: the mod's set-up (2026-12-03)

BlackICE sets itself up by a decision only a person may take, `Black_ICE` (`decisions/Specials.txt`, `ai = no` in its
`potential`): the difficulty event 48957, the global flags `blackICE`, `BICE_36` and the level's (`BINormalAI`), the
AI's modifiers on every other country by 50163-50181, and the great powers' unlocks - the United States' Sherman,
Garand, Mustang, Fletcher and Independence and its heavy industry, the Soviet T-34, the German Tiger and the rest. **A
headless game, with nobody playing, never took it**: every BlackICE headless game until this date played without the
mod's set-up - no AI modifier anywhere, no unlock.

**A headless game is now played as a country when one is named** (`mechanics/headless.md`, section 6): the AI plays it
in a person's place, and the script's `ai = no` holds for it; and the game is **set up as a person sets it up**: the
decisions the country takes at the start, in order, and the options its events are answered with, listed in a file of
ours the original never opens, `common/openhoi_headless.txt`. **For BlackICE that country is Bolivia**, a far minor:
it takes `Black_ICE` before the first hour, answers 48957 "Normal" and every per-side follow-up "Normal", takes the
harmless `NORMAL_PLAYER` itself, and every other country gets its AI modifier and its unlocks. The file BlackICE would
ship - **a suggestion for its maintainer, not yet in its repository**, which this one does not commit to:

    player = BOL
    decisions = { Black_ICE }
    answers = {
        48957 = "Normal"
        50163 = "Normal Soviets"
        50165 = "Normal Allies"
        50166 = "Normal Germany"
        50168 = "Normal Italy"
        50169 = "Normal Japan"
        50178 = "Normal China"
        50179 = "Normal"
        50180 = "Normal"
        50181 = "Normal"
    }

Until it is, a headless BlackICE game is given the same file by `setup=FILE`, which reads it from anywhere in place of
the mod's own (or `player=BOL` and the answers by `answer=`; `player=GER` for a game "as Germany"). BiceValidator's
`openhoi` switch will want to know the file as it knows `common/openhoi_enhanced.txt`. `Black_ICE` was taken by its
`ai_will_do` without the list, at 15h on the first day; listed, it is certain, and taken at 0h. On 2026-12-03 three
days with that file: every decision and answer as listed, the save of the start holding `blackICE`, `BINormalAI`,
`NORMAL_PLAYER` on Bolivia and the `NORMAL_*` modifiers on the others, no `HARD_AI` anywhere (`savecheck.md`,
`headless`).

**Why not `OMG`**, the mod's landless manager, the first choice: its foreign minister takes the mod's background
decisions every hour, and in a person's chair it stops taking the ones meant for an AI `OMG`. What changes for `OMG` in
its chair, over its 1936 (the decisions by name, the hourly ones the same): it takes
`Black_ICE`, `Black_ICE_game_start_events`, `SCW_difficulty_player_choice` (event 1377 answered by its `ai_chance`,
"Nationalist boost! (big)"), `Leader_Backstory` and its end, `mixed_support_decision` in place of
`mixed_support_decision_AI`, and `prepare_for_war`; and no longer the AI's own `AI_*` decisions, `OMG_Transports` and
`mixed_support_decision_AI` - each of which acts on the taker alone, but `OMG_Transports`, which the other countries
nobody plays take too. The follow-ups' choices, unlisted, are the mod's own `ai_chance`: Normal for the minors, Hard
for the Allies, Germany, Italy, Japan and China, Very Easy or Easy for the Soviet Union by the roll.

## Open

- ~~**A save of the original's, loaded in an enhanced game.** An enhanced game lists only its own folder, so a campaign
  begun on the original cannot be carried on here. Listing the original's folder too would allow it; a save made with
  the DLL holds what this engine does not.~~ **Out of scope**, the user's word of 2026-11-30: "Players need to choose
  between using the new engine or not, from the beginning."
- ~~**A save whose rules are not the folders'.** A loaded save's rules stand (step 1), but the mod's Lua is told the
  folders' - `OpenHOI3.Enhanced` is set as the scripts are loaded, before any save is.~~ **Built 2026-11-30**: the
  scripts are told the game's rules from the first call that hands them a game, and again after a fix is switched
  (`enhanced.md`, *What is built*).
- ~~**Whether new defines carry the prefix.** Proposed: yes, `openhoi_` in front, though a define is a key.~~ Built
  so with the first of them, 2026-11-26: `OPENHOI_CORPS_UNIT_LIMIT` and its like, in the section of their subject.
  A kind of modifier carries none - `corps_unit_limit` - being a key among the original's own.
- ~~**An OpenHOI3 switch for the mod's validator** - for later, 2026-11-26. BiceValidator checks a file against what the
  original reads, so a key of this engine's in a file both read is a warning there: the twelve `unit_limit_...`
  entries of `common/triggered_modifiers.txt` give twelve BV308, "`corps_unit_limit` is not a key of ...", true of
  the original and meant. Wanted: a switch that makes the validator check for OpenHOI3 as well - this engine's kinds
  of modifier, defines and files known, and told apart from a typo. Until then the twelve stand as warnings; they
  are not put in its baseline.~~ **Built 2026-11-30, in the mod's repository**: `"openhoi": true` in the validator's
  `validator.json`, on in BlackICE's checkout, makes the three modifier kinds, `built_in` and `openhoi_unscaled` under
  `interface/openhoi/`, and `common/openhoi_enhanced.txt` known; switched off, each is reported as the original sees
  it with a hint that it is this engine's. The 158 findings they gave - the twelve, and 146 of `interface/openhoi/`'s
  files - are gone. The defines needed nothing, the validator not checking `defines.lua`'s entries
  (`tools/BiceValidator/README.md`, *OpenHOI3*, there).
- **The lobby's Wiki behaviour** (2026-12-12; `mechanics/wiki.md`, section 10). One button of three values - Normal,
  No fog of war, Disabled - that sets the rule to keep the record and the Wiki's fog of war together. A patch for the
  mod's maintainer, one commit on its branch `openhoi-wiki-behavior` from its `master`, not pushed: in
  `interface/openhoi/lobbyrules.gui` the `statistics` row replaced, in its place and the window's size unchanged, by
  `wiki_behavior_label` (left, 82 wide), `wiki_behavior` (a built-in `button` of 94 by 20, the value's word written on
  it by the engine) and `wiki_behavior_help`; in `localisation/openhoi/windows.csv` the keys `OPENHOI_RULE_WIKI_BEHAVIOR`,
  its `_NORMAL`, `_NO_FOG`, `_DISABLED` and `_TIP` in place of `OPENHOI_RULE_STATISTICS` and its `_TIP`, the tooltip
  the statistics one's with the three values said, and `OPENHOI_WIN_STATS_OFF` naming the setting. Laid over the
  checkout's other unmerged patch, the compressed saves' box, so the installed mod has both. Until the mod takes it in,
  a BlackICE of its `master` has the `statistics` tick and the fog on with no control of it but `--wiki-intel=`.
  Its window parses with every element found (a scratch test against the engine's `.gui` reader); not yet looked at
  in the window. **Handed to the mod's maintainer as a patch file and laid on the mod's working copy on 12 December
  2026**, its two files changed there and not yet committed; the copy of the mod an install plays has it once the
  maintainer moves the files across.

# The front end: the main menu and the lobby

What the player sees before a game and after one: the original's main menu, and its lobby as far as one start needs - a
new game and a country chosen, or a save loaded. Read out of the original
(`reversing/findings/FINDINGS-frontend.md`, A the main menu and B the lobby) and built by the decision
"Pared-down lobby": the lobby of `lobby.gui` with the start and the saved games, where `CLAUDE.md` had said it was
not coming back. `confirmed` unless marked. **[exe]** a rule the executable holds, **[mod: ...]** what a file may change.

## 1. When it comes up

1. **The program starts on it** - the main menu - unless a developer switch says what game to play: `--country=`,
   `--load=` or `--replay=` start that game straight away, as before.
2. **A game left by Resign comes back to the main menu** [exe: never the lobby], through the end-of-game screen (`endgame.md`).
3. Every visit is a new front end, its panels made anew (A.1, A.6).

## 2. The main menu

**A mod may give the main menu a scene of its own**, an enhanced game's - pictures in layers that drift and are lit by lightning in
the backdrop's place, an entrance, elements hidden and no Quick Start (`frontendlook.md`, sections 4 and 5). What
follows is the original's, and what a mod that declares none gets.

`temp_frontend.gui`'s `country_selection_panel` [mod] - the tiled `Background`, the opaque `frontend_backdrop` over the
whole of the map, the engine's logo and `version_label` - with `mainmenu_panel` shown on it.

| button | does here |
| --- | --- |
| `single_player_button` | the lobby (section 3) |
| `settings_button` | `settings.gui`'s `menu_settings`, the game options window's four tabs (`gameoptions.md`) |
| `exit_button` | ends the program at once - no question, nothing saved [exe] |
| `nudge_button` | hidden, as the original always hides it [exe] |
| `multi_player_button` | the multiplayer menu (section 8) |
| `credits_button` | the credits (section 10) |
| `tutorial_button` | greyed: not built |
| `gg_micro_button` "Buy Bonus Items" | greyed, its tooltip ours: no store is opened (*Ours*) |
| the four link buttons | hidden (*Ours*) |
| `toggle_quick_normal` | the Quick Start panel in the main menu's place, `simple` kept in step (`bookmarks.md`, section 4) |

No button has a tooltip [exe]. A click on the map does nothing here; the map is under the backdrop and not seen (A.3).

## 3. The lobby

`lobby.gui`'s `lobby` [mod], the front end's own window hidden so the map shows behind it. **On opening** [exe]: the world
made at the start date, the start selected, and the Historical Start tab shown; nothing in the save list ticked and
nothing loaded (B.1). The camera over the map's (2900, 1600), its rows counted from the bottom [exe] (A.2), at a zoom of
ours, 1.43, which frames Europe from Ireland to Turkey as a screenshot of the original does (*measured*).
**That zoom is fixed**: the wheel does nothing on the lobby's map, by decision. **The map moves as a
game's does otherwise**: the arrows, and the pointer at the screen's edge - by the enhanced game's option where the
folders make one, never in a run a script drives (`map.md`, section 8; held with the wheel at first, the
user's report). The pointer at the edge moves it only while the lobby is open: behind the main menu a pointer
resting at an edge scrolled the hidden map until it met the map's end, each step a stall of the menu's frames, some
100 ms every 1.3 s (the user's report). A chosen country is
user's report). A chosen country is
lit whole, every province it owns taking the lift a selected province takes, in place of the one clicked (decided on
the amount of the lift is the in-game selection's, set beside no screenshot of the lobby).

**The chat log** `chatlog` [exe] (B.1, B.2): a row of `temp_frontend.gui`'s `lobby_chat_text` a line, a paragraph cut
where it is wider than the row - CONNECTED "Connected." as the lobby opens, the start's name in yellow and its
description each time it is chosen, then PLR_CONNECT "Player $NAME$ joined the game." with the player's name. Its edit
box is hidden in a game of one.

**The players' box** `multiplayer`, shown in a game of one too: FE_NUM_PLAYERS "Number of Players: 1", `checksum` the
version label, `OpenHOI3` and the original's four letters (`checksum.md`, section 5) - **never the mod's name**, which
only the main menu's label carries [exe] (corrected: it was given the main menu's whole label, which under
BlackICE ran past the box's 180 pixels, wrapped and lay over the count) - and a row of `multiplayer_entry` for the player -
`player_shield` the chosen country's, **REB's flag, the skull, until one is chosen** [exe: the original gives the shield
no country, which its draw takes as the first of the flags; `CLobbyText.UnchosenShield`], `name` the
player's name, which is `settings.txt`'s `lastplayer` (*inferred*: the original makes its human from the application's
name, and a screenshot of the original and a reference file both say "Player").

**The tabs**: `newgame_tab` shows `bookmarks`, `savedgame_tab` `save_games`; a pressed tab takes frame 2 and the other
frame 1. `scenario_tab` and `cgm_tab` are hidden (*Ours*).

**A save chosen is read on a thread of its own** (*Ours*; the user: "when clicking on a big saved game the
game just freezes. There is no feedback"): the save and the countries it is loaded on are read off the main thread - the
lobby goes on drawing - and the world made the lobby's, shown on the map and its options laid on the main thread after.
While it reads, every save's row, the map's countries, the bookmarks, the two tabs, Back and Play wait - a world built
meanwhile would be built on the Lua the read is using - and a lobby a mod declares is told by the
facts `save_loading` and `save_name` (`uilanguagenotes.md`). A read that ends after the lobby has shown another world
or been left is let go, its record's file with it, not shown (`CFrontEnd.LoadSaveAsync`, counting the worlds shown);
a front end gone while it reads lets its Lua go once the read is done. A save of BlackICE's in 1960 read in 37.6 s and was shown in
0.1 s.

**The bookmarks** (B.2; `bookmarks.md`, sections 1 and 2): a row of `temp_frontend.gui`'s `bookmark_entry` for each
historical bookmark of `common/bookmarks.txt` [mod], in its order - its `icon` the button's sprite, its localised `name`
as `title`, its date as ` 0:00, 1 January, 1936` (B.2) as `date`, frame 2 while it is chosen. The lobby opens with the
first chosen. Choosing one: the world at its date held to the defines' range (a loaded save thrown away), and **a
`shield` for each of the bookmark's `country` entries** [mod: lobby.gui]:
each unturned shield's corner `shield_offset` from the last, the row centred on `shield_position` from the bottom middle,
and each turned a quarter about its middle by its type's `rotation`, so that the flags stand upright and apart (the
middle one's middle at x 960 and all at y 845, as on a screenshot of the original - *measured*; placed again whenever
the screen's size changes - at first once, by the size the lobby opened at, and a window made full screen after
left the row off the middle, reported by the user); each with SHORTCUT_SHIELD
and choosing its country, the map going to its capital. With no bookmark read the list is one row of the defines'
start date alone, and no shields (*Ours*).

**The saved games** (B.3): the player's `save games` folder and the install's, newest first, made afresh as the tab is
pressed - as the save dialog lists them (`savegame.md`, section 11). A row is `savegameentry`: checkbox `save_game`,
`shield` the save's `player` read off the head of the file - the date first, `player` second, or third after `scenario` -
`title` the file name before `.hoi3`, `date` the head's date as a bookmark's. **Choosing a row loads the save at once**
[exe] - the row ticked and the others not, the start unchosen and the shields gone - and the save's world is on the map,
**its `player` chosen and the map centred on that country's capital** [exe], **at the lobby's fixed zoom**: the original
keeps one camera for the front end, so a save loaded moves it and does not zoom it. Choosing another loads that. *Ours:*
each world gets a map view of its own, and the new one takes the old one's camera before it is centred; at first
it did not, and a save loaded came up over the whole map, centred there on the capital at that zoom - reported in
testing.

**The button that opens the folder of saves** (*Ours*, at the user's request): the original has none. A mod
declares the window `openhoi_lobby_save_folder` with the button `open_save_folder` (BlackICE's
`interface/openhoi/lobbysavefolder.gui`, a built-in button beside `savedgame_tab`); with none declared there is no
button. The window is shown while the Saved Games tab is and hidden with the start's tab. The button's text is the
mod's OPENHOI_OPEN_SAVE_FOLDER, its tooltip OPENHOI_OPEN_SAVE_FOLDER_TIP with `$FOLDER$` the folder, each with words of
ours where the mod's tables have none (`CLobbyText`). Pressed, it opens **the player's own folder** of the list - the
mod's user folder's `save games`, an enhanced game's subfolder where the mod is enhanced (`CFrontEnd.SaveFolder`), not
the install's - in the system's file browser, making it first where no save has yet. Checked with `--click` on
BlackICE's working copy: shown on Saved Games with its tooltip, the press made the folder and opened it, hidden again
on Historical Start.

**The saves of an earlier version** (*Ours*, an enhanced game's, at the user's request): a mod's `.mod` file may name
earlier versions of it whose saves this one loads, by their `user_dir`s (`openhoi_save_compat`, `mods.md`, section 1).
Below the list's own rows come those versions' saves, version by version in the file's order and newest first in each,
from each one's enhanced folder of saves (`CSaveCompat`). A name both lists hold is listed twice, a row each, as the
saves are two. A mod declares the window `openhoi_lobby_save_compat`, laid in each such row by its own position and
orientation - BlackICE's `interface/openhoi/lobbysavecompat.gui` puts the original's own green arrow in a box,
`GFX_tech_prio_up`, at the right end of the card - and its element `save_compat`, an icon or a button, carries the
tooltip OPENHOI_SAVE_COMPAT_TIP with `$VERSION$` the earlier version's `user_dir`, with words of ours where the mod's
tables have none (`CLobbyText`); a button pressed chooses the row's save, as the row does. With no window declared the
rows are listed unmarked. Chosen, such a save loads as any other; saved again, the game goes to this version's folder, so
a campaign moves across with its first save. Neither the in-game save dialog nor a replay takes them: a save is written
to the game's own folder, and a replay plays only on the rules it was recorded with.
**A box to search the saves by** (*Ours*, the user's word): where that window has an edit box `search_text`, the
list keeps the saves whose name holds what is typed in it, capitals and accents aside. A declared lobby is told by the fact
`saves` whether its list holds `some`, `none` for there being none, or `none_found`. **The rows are made as they come near
view**, each reading its save's header then: a folder of hundreds of saves was read through before the list came up. The save
chosen stays ticked through a search.

**Choosing a country** (B.4): a click on the map chooses **the owner of the province** - not its holder - where it has
one [exe]; a save's country may be changed so, its own player then left to the AI. A shield of the start chooses too.

**The panel** `singleplayer` (B.5), hidden with no country chosen: `player_shield` its shield; `selected_nation_label` its
name; `selected_fog` **the government's name**; `icon_factions` with its faction's frame where it is in one, hidden
otherwise; `head_of_state` the name in the head of state's post, `photo_head_of_state` that minister's portrait; `wars_label` **ATWAR
"At War." where it is at war with anyone, else ATPEACE "At Peace."** [exe]; `year_label` WORLD_YEAR, the start's name or
SAVED_GAMES "Saved Game" and the world's date. No tooltip on any of it [exe]. `victoryconditions_button`: greyed (not
built).

**Play** (B.6) may be pressed where a country is chosen that owns a province, and on the saved games' tab a save is
loaded, or on the start's tab none is; its tooltip gives the first that fails - NOT_SELECT "All players must select a
country.", NOT_EXIST "$TAG$ does not exist at this time.", CANT_START_REASON_SELECT_SAVE_GAME, or
CANT_START_REASON_SELECT_BOOKMARK. Pressed: a new game is set up from the world as the lobby holds it - the two days and
the rest (`tick.md`, section 6) - with the chosen country played; a save goes on as loaded, the chosen country played.
**Back**: the main menu, the world put back to the start and a loaded save thrown away [exe].

## 4. The options

Read (`reversing/findings/FINDINGS-frontend.md`, C the panel and D what it does in play) and built the same day.

### 4.1 The panel

`options.gui`'s `option_window` [mod: only the base game's `interface/` has it], **a window of its own beside the lobby**,
where its file puts it, at the upper right. Shown as the lobby opens and after each save loaded, its boxes then written from
the world's choices - a loaded save's come back into it; hidden by Back and Play [exe]. No tooltip [exe]. Seven rows of the
original's, five with a box:

| row | label | values, in order [exe] |
| --- | --- | --- |
| `difficulty` | FE_DIFFICULTY | DIFF_VERY_EASY, DIFF_EASY, DIFF_NORMAL, DIFF_HARD, DIFF_VERY_HARD - 0 to 4, a new game's Normal |
| `arcade` | FE_ARCADE | STANDARD_MODE, ARCADE_MODE - 0 and 1, a new game's Normal; with two values both arrows turn the one into the other |
| `diplomacy`, `production`, `politics`, `intel` | FE_SETTING_* | OPT_PLAYER_CONTROL, OPT_AICONTROL - the area's flag, 0 or 1 |
| `technology` | FE_SETTING_TECHNOLOGY | OPT_PLAYER_CONTROL, OPT_AICONTROL, TECH_AUTOMATED, LEADERSHIP_AUTOMATED - the Technology setting, 0 to 3, **its flag left alone** [exe] |

The Armies row and a seventh, automatic deployment, are the original's too and have no box or arrows anywhere - a mod
cannot show them [exe]. **Each arrow wraps** both ways [exe], and each press writes OPTION_CHANGED "$FROM$ has changed
to: $TO$" in the lobby's chat, **the label's colon kept**: "Difficulty: has changed to: Hard" [exe]. A loaded save's
difficulty and game mode may be changed [exe]. `CLobbyOptions` in `src/FrontEnd`, `CLobbyOptionsText` in
`Interface/Screens`.

### 4.2 Where each is kept

**Difficulty and game mode** are the game's (`CGamePlaySettings`), saved as `gameplaysettings = { setgameplayoptions = {
difficulty mode } }`. **The rest is the player's record** (`CPlayerAutomation`), saved at the top level after `player`:
`ai = { ... }` the seven flags in the order diplomacy, production, technology, politics, intelligence, Armies, deployment -
each 0 the player's or 1 the AI's, but the sixth, which holds the Armies level, 7 Player Control, 3 Corps, 2 Armies, 1
Army Groups, 0 Theatres - then `automate_trade`, `automate_sliders` 0 to 3 and `automate_tech_sliders`, the Technology
setting, 0 to 3 [exe]. A fresh record is all nought with the Armies level 7 (*inferred* in the reading). A loaded flag
other than 0 or 1 is refused [exe]. Every played country goes by the one record [exe: the local player's, asked for every
human's country]; **here, between machines, by its own player's** (`multiplayer.md`, section 16; `compatibility.md`, entry 60) (`savegame.md`, section 17).

### 4.3 What they do in play

**The difficulty does two things and nothing else** [exe]: (1) a static modifier each country gets with the day's rebuild
(`modifiers.md`; `CCountryModifiers`), a played country's level's `_player` block and every other's `_ai` -
`very_easy`, `easy`, `hard`, `very_hard`, Normal none - which block goes with which level [exe] and what is in them [mod:
common/static_modifiers.txt]; (2) `BM_DIFFICULTY`, a combat modifier on every unit of a played country, nobody else's, on
land, at sea, in the air and on both sides of a bombing, attacking and defending: +2, +1, 0, -1, -2 for levels 0 to 4
[exe] times `COMBAT_DIFFICULTY_IMPACT` [mod: common/defines.lua, military, 0.2] - and the AI's odds of an attack weigh it
the same way. **"Played" is any played country**, not the local player alone [exe]. `CDifficulty` in `Sim/Settings`.

**The game mode is supply alone** [exe]: Arcade draws every unit's supplies from its country's stockpile and leaves the
network out - no pass, no supply convoys, the Supply map mode's button greyed. Built; `supply.md`, section 19, has every
place that asks it. Chosen before Play, a new game's two days are run in it.

**An area handed to the AI gives the played country that area's minister**, working as any other country's
(`CAutomation.AiRuns`) [exe]:

| area | what runs for the played country |
| --- | --- |
| diplomacy | the foreign minister (`foreignminister.md`), and the install's Lua trading for it each hour (`trade.md`); the offers made to it answered as an AI's, shown to nobody and dropped after 96 hours (`agreements.md`, section 11) [exe] |
| production | the production minister (`ministers.md`); **and the AI strategy's walk of its missions and victory conditions runs for a played country only while this is the AI's** (`aistrategy.md`) [exe] |
| technology | the tech minister by the Technology setting: 1 the leadership sliders and research, 2 research, 3 the sliders [exe] |
| politics | the politics minister (`politics.md`, section 12) |
| intelligence | the intelligence minister (`espionage.md`, section 15) |
| Armies | nothing [exe] |
| deployment | a played country's finished units placed by the AI **every hour**, where an AI country's are placed daily [exe] |

A minister is made for the area as the player hands it over and dropped as he takes it back (`CAutomation.SetMinisters`):
made with a new minister's draw on the game's generator - its first work one to three hours on, the intelligence
minister's one to ten, a foreign minister's first work skipped, as at the start - in the order foreign, production,
intelligence, technology, politics (*inferred*: the order of the record's fields). **Events are not answered for the
player** whatever is handed over [exe].

**The slider automation** (`automate_sliders`) sets the player's own sliders **at the end of each day**, while production
is his and the level is above nought, by the script's `BalanceProductionSliders` with his level - 1 Prioritize Production,
2 Prioritize Upgrades, 3 Prioritize Reinforcement - and **his lend-lease share as it stands** where the AI's call is handed
nought [exe] (`ministers.md`, section 5). With production handed over the AI's call is made instead, at level 0.

### 4.4 In play: the screens' arrows

Read (`FINDINGS-frontend.md`, C.4). Each country screen's header has `automation_setting` between
`mode_arrow_left` and `mode_arrow_right` [mod: `country_*.gui`] - **the same record as the lobby's**: diplomacy,
production, politics and intelligence their flags, the text OPT_NORMAL "Normal" (where the lobby says "Player Control")
or OPT_AICONTROL; the technology screen the Technology setting, Normal, Ai Control, Research AI, Slider AI, **and its flag
set to whether the setting is above nought, which the lobby never does** [exe]. **The left arrow steps up and the right
one down, each wrapping** [exe]. Each press hands the area over or takes it back at once, its minister made or dropped
(`CSetAutomationCommand`). The arrows and the close button stay usable whatever the setting [exe].

**What the AI running a screen takes from the player** [exe]. In the original these controls **stop taking the mouse
and look exactly as before** - a click on them passes through; nothing is greyed. **Here they are also greyed**, the
sliders' bars and knobs among them, by a choice made here (`docs/compatibility.md`, entry 19):

| screen | taken |
| --- | --- |
| politics | the whole window |
| production | the whole window but `auto_deployment_checkbox` and `theatres_assign_button` |
| diplomacy | `decisions_listbox` and `diploaction_list` alone; the country list stays usable |
| intelligence | `own_priority`, `country_info`, `own_country_info` and every row's `priority` - but inside `country_info` the production queue and `country_info_sections`, whose Production and Ministers buttons switch what the panel shows, stay usable |
| technology | by the setting: **Ai Control** the screen and the leadership sliders, **Research AI** the screen, **Slider AI** the sliders; where the screen is greyed its folder buttons, the tree, the skills and the queue stay usable |

The theatre screen has no line. **The production screen's second selector**, `slider_automation_setting` between
`slider_arrow_left` and `slider_arrow_right`, is the slider automation: AUTOMATE_MANUAL "Manual Control",
AUTOMATE_PRODUCTION, AUTOMATE_UPGRADES, AUTOMATE_REINFORCEMENT - the left arrow up, the right down, wrapping, a level above
nought setting the sliders by it (`CSetSliderAutomationCommand`) [exe]; **while it is above Manual Control the sliders
are greyed** and cannot be moved, and **handing production to the AI puts it back to Manual Control** - both ours, the
original's sliders staying as they are and its level kept (`docs/compatibility.md`, entry 19). **A mod may have controls of its own in
the arrows' place** - *ours* -: its declared window leaves the three elements out, and a page of its reads and sets the level
(`OpenHOI3.SliderAutomation`, `SetSliderAutomation`, `modwindows.md`, section 6), BlackICE's Manual and Auto (`nativepages.md`, section
6); where nothing declares one the arrows stand as they are. Its
**`auto_deployment_checkbox`** is the
seventh flag, the finished units placed every hour while it is ticked [exe]. **The sliders are not sent** while the AI runs
production, nor the technology screen's under Ai Control or Slider AI [exe]. `CAutomationText` in `Interface/Screens`
says the lines.

## 8. The multiplayer menu

Built from `reversing/findings/FINDINGS-multiplayermenu.md`, which read the original's view whole; tried
with `--click`, not looked at in play. `CMultiplayerMenu` in `src/FrontEnd`. What the network under it does is
`docs/multiplayer.md`, and where that differs from the original's is `docs/compatibility.md`, entry 31.

**Three windows** [mod: `temp_frontend.gui`]. `multiplayer_menu` and `multiplayer_connect_menu` are panels of
`country_selection_panel`, so the backdrop, the logo and the version label stay behind them as behind the main menu.
`naming_window` is a window of its own, made with the menu and hidden; hiding the menu leaves it alone [exe].

**In and out** [exe]. `multi_player_button` hides `mainmenu_panel` and shows `multiplayer_menu`, the connect log
hidden. `Back` (asked for as `back`) stops a scan, clears the settings' `simple`, hides both panels and shows the main
menu.

| `multiplayer_menu` | |
| --- | --- |
| `playername` | an edit box. Filled from settings.txt's `lastplayer` as the menu is shown, **only where that is not empty**; else the file's text, FE_PLAYER. Read as it stands when it is needed - never trimmed, never tested, an empty name allowed. **Written to `lastplayer` only once a lobby or a game is reached**, with `lasthost` |
| `games` | the found games, a row `local_game_entry` each, its checkbox `game` the game's name. **With none, one row saying FE_NONE_FOUND**, from the first frame |
| `host` | opens `naming_window` for the game's name. Needs nothing |
| `join` | joins the game selected in `games`; **greyed while none is selected**, the None row counting as none |
| `join_direct` | opens `naming_window` for an address |
| `scan` | a toggle: its text **SCAN** as the menu is made - the file's FE_SCAN is never seen - and **STOP_SCAN** while scanning. Starting empties `games` |
| `metaserver` | the metaserver's view |
| `bg_multiplayer_menu`, `name_label` | named by no code |

**`naming_window` is one window used twice** [exe] - its file's comment, "used for both player and game name", is not
what it does:

| | on `host` | on `join_direct` |
| --- | --- | --- |
| `Title` | HOST_TITLE | JOIN_IP_TITLE |
| `ok_host_button`'s text, the file's FE_HOST never seen | HOST_BUTTON | JOIN_BUTTON |
| `edit` | **left as it is**: the file's FE_MY_GAME the first time, then whatever it last held - an address among it | set to settings.txt's `lasthost`, empty or not |
| `ok_host_button` pressed | the text exactly as typed is the game's name, empty allowed; the window hidden; **the lobby**, as from Single Player, this machine the host | the text with the white space off its ends is the address, nothing else tested; the window hidden; `lasthost` set in memory; the connect log |
| `back_button` | the window hidden, the menu shown, the text kept | the same |

Each opening asks the keyboard for `edit`, shows the window and hides the menu. **Enter does nothing**: the box has
no listener and the buttons no shortcut.

**The connect log**, `multiplayer_connect_menu` [exe]: shown in the menu's place as a connection is begun. Up to
three attempts are made first; **then** a row CONNECTING is added to `info_list`, and one more by how it went:
GAME_NOT_FOUND where no attempt came through, BAD_VERSION for a host of another version, BANNED, CONNECTION_FAILED;
later NAME_TAKEN where a player of that name is in the game, or HOTJOIN_ACCEPTED / HOTJOIN_DECLINED. A row is a
`connection_log_text` whose `text` is the line. **Nothing clears the list**, so the lines of earlier tries stay.
*Ours*: a text too wide for the row's box - BAD_VERSION's "The host has another version of the game!" is,
at 200 wide - **takes a row for each of its lines** (`CMultiplayerMenu.Log`), where a row of one line's height let
its second line run into the row under it; seen once a line of ours followed it, the files that differ
(`docs/multiplayer.md`, section 15).
`back` shows the menu again and drops a connection under way.

**Built so, with these of ours** (entry 31): no scan finds anything, so `join` stays greyed and `scan` only changes
its text and makes the None row again; `metaserver` is greyed; BAD_VERSION is said where the play checksums differ,
HOTJOIN_ACCEPTED when the host has let this machine in, HOTJOIN_DECLINED where it has no country for it; BANNED and
NAME_TAKEN are never said. **Host's lobby is the lobby of a game of one**, and the game its Play makes is hosted from
its first frame; a machine that joins while the host is in its lobby comes into that lobby, and one that joins the running game is given a country
(`docs/multiplayer.md`, sections 6 and 7).

## 9. The lobby with several players

From `reversing/findings/FINDINGS-multiplayerlobby.md`, which read the original's lobby as a host's and as a
client's, most of it from a filtered listing. Built as far as marked; tried with `--click` and two
processes, not looked at in play. How the choices travel here is `docs/multiplayer.md`, section 7.

**The players' box**, `multiplayer` [mod: `lobby.gui`, `temp_frontend.gui`] - part of the lobby of a game of one
too, with one row:

| | |
| --- | --- |
| `num_players` | FE_NUM_PLAYERS with the number of rows |
| a row | `multiplayer_entry`; **on the host, for every player but itself, `multiplayer_entry_server`**, which has `button_kick` and `button_ban` [exe] |
| `name` | the player's name, then **name, a space and the country's name in brackets** once one is chosen |
| `player_shield` | the country chosen; REB's flag before one is (section 3). A click centres the map on its capital - **not built** |
| `save_progress` | empty; SAVE_PROG while a save is sent - **not written on the rows here**: the figure is said in the chat, at each quarter (`docs/multiplayer.md`, section 13) |
| `button_kick`, `button_ban` | at once, with no question; tooltips TIP_KICK and TIP_BAN. Every machine's chat says PLAYER_KICKED or PLAYER_BANNED, and PLR_DISC. **A banned machine's address is kept out for as long as the host's program runs** (`docs/multiplayer.md`, section 13) |

**Choosing a country** [exe]: a map click is the same on the host and on a client. **No country another player has
is refused - players may share one**, and the first to have chosen it is its primary, who alone is shown its
events (`docs/multiplayer.md`, section 8; built so, a country having had one player for some
hours before). There is no un-choosing, and no chat line for a choice.
Only the chooser's own panel shows its country; the others see the row.

**What is the host's alone** [exe]: on a client the tabs are greyed, the bookmark rows take no click, Play is
greyed, and of the options the four difficulty and game-mode arrows are greyed while the five areas' are the
player's own. **Here the panel shows the host's choices on a client and every arrow is faint and does nothing, the five areas'
too** (`docs/multiplayer.md`, section 13) - ours, the areas being the game's one record and a client's
choice not surviving the game's sending (`docs/compatibility.md`, entry 31). The original leaves the victory conditions button to a
client whose country leads a faction, though only the host's choice counts; **here it is not shown on a client**
(asked for).

**Play** [exe]: enabled on the host where every player has a country that owns land and the tab's own condition
holds; **the number of players is not counted**. Its tooltip gives the first of MP_FEW_PLAYERS, NOT_SELECT,
NOT_EXIST and the tab's reason. **MP_FEW_PLAYERS is said between machines while the lobby has fewer than two
players, though Play works all the same** - a host alone may start the game, told it needs more than one player;
built so (`CLobbyText.FewPlayers`), the player count the one in the players' box. A game of one
never says it. **NOT_SELECT and NOT_EXIST come of one pass over the players in turn**, the first with no country
giving the one and the first whose country owns no province the other, whichever player comes first (in
`CLobbyText.WhyNotPlayers`, over the players' box, the host's row first; the order of the original's
list of players was not read). **No choice is refused** - a click is handed to the lobby only for a province with an
owner - so a country of no land is one a player keeps when the host chooses another bookmark, and it holds Play
until that player chooses again.

**The chat** [exe]: `lobby_chat_edit` is hidden in a game of one and shown between machines. Enter takes the white
space off both ends, does nothing with an empty line, sends the line and empties the box. **A player's line is the
name in yellow, the colour put back, a colon, a space and the text**, and comes to every machine - the typist's own
when it comes back. The lobby's own lines, on every machine: PLR_CONNECT as a player joins, PLR_DISC as one goes,
PLAYER_KICKED, PLAYER_BANNED. **Not said here**: LOST_PLR for a dropped connection, which the original says beside
PLR_DISC; OPTION_CHANGED on any machine but the one that pressed, as the original's. **A host's chat also names its
port**, a line of ours.

**A save's lines** [exe]: the save is sent to every player even in a game of one, so **the chat of a game of one
says TRANSERING_SAVE "Savegame transfer started...", SAVE_TRANSFER_DONE "Savegame transfer done." and SAVE_LOADED
"Save Game Loaded..." as a save is chosen**. Between machines the host's chat says TRANSERING_SAVE
as the save is chosen, whoever is in the lobby, and again for each machine that joins after; and SAVE_TRANSFER_DONE
and SAVE_LOADED once every machine in the lobby holds it - at once with nobody there - and not again for a later
joiner, the original's host loading the save once. A client says TRANSERING_SAVE, SAVE_PROG at each quarter and
SAVE_TRANSFER_DONE, or LOADING_LOCAL_SAVE where it loads its own copy (`docs/multiplayer.md`, section 14), and
never SAVE_LOADED. *Ours*: the host has loaded the save as it was chosen, where the original's waits for every
client before loading it (above, *A save chosen by the host*), so its SAVE_LOADED says when the clients have it and
not when its own load ends.

**Leaving** [exe]: Back, on the host and on a client, goes to the main menu and not to the multiplayer menu. **The
host gone, a client's chat says SERVER_LOST once and nothing else happens**: it sits in the dead lobby until its
Back. Thrown out, it says YOUKICKED, and banned, BANNED - the original also raises a dialog whose button is Back,
**not built**, and writes YOUKICKED in a banned machine's chat with BANNED in that dialog.

**A save chosen by the host** [exe] is sent to every machine the moment its row is ticked, a client with a file of
the same name and checksum loading its own, and the host loads it only when every client has it. **Built
as far as the sending** (`docs/multiplayer.md`, section 11): the save goes to every machine in the lobby
as it is chosen and is shown there; the host does not wait for them, and how far the save has come is said in
the chat and not on the rows' `save_progress` (section 13 there). A client that holds the save
among its own loads that and is sent nothing, and one that was sent it keeps it (section 14 there).

## 10. The credits

[exe; `reversing/findings/FINDINGS-frontend.md`, "The credits screen".] Built (`CCreditsText`,
`CCreditsScroll` in `Interface/Screens`, `CCreditsScreen` in `src/FrontEnd`), tried with `--click` and looked at
once; not set beside the original.

- **The view** is made anew at every press of `credits_button`: `credits.gui`'s `CreditsWindow`, which holds
  nothing but `back_button`, and thirty-five text boxes of its top-level `CreditsText` and `CreditsTextBold`, no
  part of the window. The main menu's panel is hidden and its backdrop stays; the screen has no picture of its own
  - the file's `CreditsBar` is never made. Where everything stands, the fonts, the box's 500 by 32 and its centred
  format are the file's [mod].
- **The text** is `interface/credits.txt` as the layers give it, read as bytes: a line ends at a line feed and at
  the file's last byte, whatever that byte is, which is no part of the line; **a line whose first byte is the
  section sign is bold** and loses it; there is no other markup, and an empty line is a row.
- **The roll** [all the executable's own]: box *i* starts 260 + 20 *i* below the screen's middle and every box
  moves up 20 a second by the clock; a box is shown from 220 down to -86 and hidden outside, whole - nothing is cut;
  one that passes -86 is let go, and a new box with the next line comes in 700 lower, one row under the lowest. A
  box is put at its place cut to a whole number towards nought. **With no line left nothing loops and nothing
  closes**: each box stops at -186, hidden, and the Back button is all there is.
- **Only Back leaves**, to the main menu and never to Quick Start. The music plays on.

- **Ours: a theme of the declared interface may write them in its own letters** (`uilanguage.md`, section 8): with a style `credits_head` its
  headings, with `credits_line` its lines are in that style's typeface, size and colour, in the boxes' places; with neither they are in the boxes' fonts. A style whose `align` is `centre` has each line's middle where the
  files begin it, which is the screen's middle.

**What looks wrong and is built so**: the lines are never emptied, so **a second visit plays the credits twice
over**, a third three times; and a file not ending in a line feed loses its last character (`docs/enhanced.md`).

*Ours*: with no file, or an empty one, the window and its Back are still made, where the original makes nothing and
leaves the player in a view nothing leaves; with fewer lines than boxes the rest are empty, where the original reads
past its lines; a line's carriage return is dropped, where the original leaves it in the text (how it draws it was
not read); and where the boxes' text stands across is the runtime's rule for a box measured from the centre
(`interface.md`, section 6), a line ending at the box's middle - not seen on the original's credits.

## Ours

- ~~**The Quick Start panel is not offered**~~ - offered, `simple` picking the first panel
  (`bookmarks.md`, section 4).
- ~~**Only the start's bookmark is offered**~~ - every historical bookmark now (`bookmarks.md`); **the Scenarios
  and Custom Games tabs are greyed**, each with a tooltip of ours saying why (`docs/compatibility.md`, entries 1 and 17).
- **With no bookmark read, the list is one row of the defines' start date**, where the original's would offer nothing to
  press.
- **The GamersGate store's button, "Buy Bonus Items", is greyed** with a tooltip of ours saying no store is opened (by decision), **and the four links to the publisher's pages are hidden.**
- **`version_label`** says `OpenHOI3` where the original writes its version name, then in brackets the four letters of its
  file checksum, the original's for the same files - `OpenHOI3 (GSKH)` for Their Finest Hour (`checksum.md`). An
  engine with an `engine.txt` beside it - an export, not a run from the sources - has its version after the name, without
  the `openhoi3-` the file writes before it: `OpenHOI3 2026.12.18-4c60c2ad+ (GSKH)` (`launcher.md`). The lobby's
  `checksum`, which has no room for it, keeps the name and the letters alone. **The label ends where the name and the
  letters alone would**: the file's box starts at a fixed place with room for little more, and runs to the right, so
  what comes after them - the version, the play checksum (`checksum.md`, section 8), a mod's name - moves it left rather
  than off the screen. A box a mod gives `format = right` ends its text at its own right edge and stays where its file has it.
- ~~**The seed of a new game is the game's own**, where the original takes one from the clock at Play~~ - a
  new game takes **its seed from the clock as Play is pressed**, as the original does, and prints it; **`--seed=N`** makes
  the game with that seed instead, the same game again. A replay takes its recording's seed, and a save, which carries it,
  its own - so a game is still replayable from its seed and its commands (entry 11's reasoning) and a client is given the
  host's with the game. The savegame tool's games keep seed 1, which its checks' figures are pinned to.
- ~~**The chat log has no lines of a save's transfer**, the original's "Savegame transfer started..." and the rest.~~
  Said now, with SAVE_LOADED and a game of one's lines (section 9).
- **Choosing a save holds the frame while it loads** - two or three seconds - where the original's transfer runs over a
  few frames with a line in the chat.
- **The options are the front end's until Play**, which gives them to the game, where the original's press writes the game's
  and the player's record at once; nothing reads them before Play, so it comes to the same. **The chat's line is written at
  every press**, where the original's is *inferred* to be written for each choice then differing from the game's.
- ~~**Arcade cannot be chosen**: its arrows are greyed, its supply from the capital not being built~~ - built
  (`supply.md`, section 19; `docs/compatibility.md`, entry 18, struck).
- **A save's Armies level is kept at Play**, where the original's lobby is *inferred* to write it from the sixth flag and so
  lose it; nothing reads it in play.
- **A loaded save played as another country**, or with other options, has its ministers made or dropped by who now does
  each country's work, and its modifiers made again, at Play.
  The headquarters its AI ran stay the AI's until the player takes each back, as in the original (the user's word).
- **A loaded save's rule to collect statistics** (the mod's `openhoi_lobby_rules` window, `statisticsrecord.md`, section
  6) **takes the Wiki's record with it at Play**: turned off, the save's playthrough record is dropped and
  the game has no Wiki; turned on for a save with none, the record begins then (`CPlaythrough.FollowRule`;
  `playthrough.md`, section 1). A save holding a record shows the rule on in the panel whatever its `collect` says. The
  rule's label and tooltip are the mod's, unchanged.
- **The screens' arrows and the deployment box post a command**, where the original writes the player's record directly -
  every change to the game here is a command (`CLAUDE.md`). It runs as soon as it is drained, which a paused game does too.
- ~~**A slider automation raised above nought sets the sliders at the next hour**, where the original's arrow sets them at
  once: the script is the AI's to call, and it is called in the hour's production step so that a replay plays it back in
  its place (`docs/replay.md`).~~ **At once now**, found in play: the arrow's command calls the script
  itself, as a decision of the AI's the game's own pass calls, which a replay keeps and plays back in its place
  (`CProductionAi.BalancePlayers`; `docs/replay.md`, section 3). The shares the script posts run at the next drain of
  the queue - the frame after - so the sliders move with the clock stopped too. Every press that leaves the level
  above nought sets them by that level; Manual Control sets nothing.
- **What the AI holds is greyed** (`docs/compatibility.md`, entry 19), where the original's controls only stop taking the
  mouse. Greying is the element's own setting or, failing one, the nearest above it (`interface.md`, section 7), where the
  original hands its flag down to every element at the moment it is set - so a row made later in a greyed list is greyed
  here and an element a screen enables each frame stays greyed under a greyed window.

## Not built

The tutorial list and the title theme. The victory conditions window and the end-of-game screen are built
(`endgame.md`), and F11's screenshot (`screenshots.md`).

# Where this departs from the original on purpose

The goal is to run the original's content and its mods as they are written. This is the
list of the places where that is **deliberately not so**: a file that is valid in the
original and means something there, and that here means something else, or nothing,
because somebody decided it should. A mod's author should be able to read this page and
know what of theirs will not carry over, and why.

Started when the second such decision in a day was
made in passing and there was nowhere it belonged.

**What goes here.** A decision, with when it was made, what the original does, what
this does instead, what a mod loses by it, and what would undo it. One entry a decision.

**What does not.**

- *Things not built yet.* A screen that does not exist is not a decision. Those are in
  `docs/worklist.md`, *Loose ends*.
- *Things nobody has read.* Where a spec says **Ours** because the original's behaviour
  is not known, that is a guess waiting for a reading, not a departure. Each spec in
  `docs/mechanics/` ends with what is not established.
- *The technology.* Fixed-point numbers, commands, our own engine: none of that is in
  the content's language, so none of it is the content's business.

When a decision is reversed its entry stays, struck through with the date, so that the
next person to wonder finds that it was wondered before.

---

## 1. The campaign alone: no scenarios, no custom games ~~, no bookmarks~~

**Decided** 2026-10-07, with the plan, as one start. **Amended 2026-11-15**: "put the bookmark support
on the loose end. Scenarios should still be considered out of scope." So the bookmarks are no longer part of this
decision: they are planned work, in the worklist's *Loose ends* - until they are built the lobby offers the defines'
`start_date` alone (entry 17), which is a thing not built and not a departure. The scenarios, and the custom games,
which the amendment did not touch, stay out. **Bookmarks are built** (`docs/mechanics/bookmarks.md`):
the lobby offers every historical bookmark and the Quick Start panel its four starts.

| | |
| --- | --- |
| the original | offers ~~eight bookmarked dates,~~ nine self-contained scenarios, a custom game assembled from settings, and the campaign - from any of eight bookmarked dates |
| here | the campaign, ~~one start: the campaign's first date~~ ~~its first date until bookmarks are built~~ from any of the bookmarked dates and the Quick Start panel's four |
| not read | everything under `scenarios/` |
| a mod loses | its own scenarios and its custom game settings. Its history files are read as before |
| why | a scenario has its own dates, map extent and victory conditions, apart from the campaign - a second simulation to keep beside the first; a custom game is a start assembled from settings, a second set of starting conditions to balance |
| to undo | read `scenarios/` and build each scenario's map extent and victory conditions, or the custom game's settings screen |

`docs/worklist.md`, under *Loose ends*, has the reasoning at length; the front end is `docs/mechanics/frontend.md`, the
bookmarks `docs/mechanics/bookmarks.md`.

## 2. The interface is scaled as a whole

**Decided** 2026-10-07.

| | |
| --- | --- |
| the original | draws an interface file's pixel as one pixel of the screen, so everything is smaller the denser the screen |
| here | an interface file's pixel is one unit of a canvas 1920 by 1080, and the canvas is scaled to the screen |
| a mod loses | nothing of its layout: positions, sizes and anchors mean what they did. What differs is that on a screen larger than the canvas there is no more room than before, only larger things |
| why | a dozen pixels of text on a 4K screen is unreadable, and that is what the files would give |
| to undo | a setting for the canvas's scale, down to one unit a pixel. ~~None exists yet~~ |
| the player's own | the game options' Video tab has that setting where a mod declares its slider, the interface's scale (entry 37; `mechanics/gameoptions.md`, section 3): 50% to 150% of the canvas above, so on a screen 2160 high 50% is the original's one pixel a pixel, on one 1440 high 75%. With nothing chosen the canvas is as this entry has it; with no slider declared the key `ui_scale` of `openhoi_settings.txt` may be written by hand |

## 3. A ~~font's~~ small font's glyph texture is not drawn

**Decided** 2026-10-08, on seeing the top bar scaled: the old font system is
replaced with a better one.
**Narrowed** 2026-11-18, on seeing a test of distance fields made from the
glyph textures and the sizes of every font of the base game and BlackICE: "large fonts (at
least 38) get upscaled, and the other ones use a fallback". So a font whose capital H stands
38 pixels or more - the map's faction and province names, and BlackICE's display faces - is
drawn from its own glyphs again, as distance fields; only the smaller ones are not.

| | |
| --- | --- |
| the original | draws text from a texture of glyphs, `gfx/fonts/<name>.tga`, cut up by the descriptor `<name>.fnt` beside it |
| here | ~~the texture is not drawn.~~ **a small font's** texture is not drawn. The descriptor is still read - for the typeface it says the glyphs were made from, how wide they came out and how high a line is - and that typeface is drawn as outlines, at the size that reproduces those widths. **A large font's** glyphs are cut out of its texture by the descriptor and drawn as distance fields, sharp at any size, in the descriptor's own layout |
| a mod loses | **for a small font, glyphs it painted itself.** A font whose texture is hand-drawn, or made from a typeface this project does not ship, comes out in a stand-in. A font's colour baked into its texture is kept, as one colour: the average of the texture - a large one's too |
| a mod can | put a `.ttf` or `.otf` of the font's name beside the descriptor. The original ignores it; this draws it, ahead of a large font's own glyphs |
| why | glyphs a dozen pixels high cannot be enlarged into anything readable (entry 2); glyphs of 38 and more can, and a display face has no stand-in |
| to undo | drawing the textures again at one unit to one pixel. Not planned: `CLAUDE.md` says not to bring a small font's back. The line is `CDistanceFieldAtlas.LeastCapHeight` |

`docs/mechanics/interface.md`, section 6.

## 4. No typeface is taken from the machine

**Decided** 2026-10-08: the game must not depend on what is installed on the
machine it runs on.

| | |
| --- | --- |
| the original | has no such question: its glyphs are in its textures |
| here | every typeface drawn is a file in `fonts/` or in a mod's own `gfx/fonts`. No installed font is looked up, and a character a typeface lacks is left out rather than borrowed |
| a mod loses | nothing it had. But a small font whose descriptor names a typeface this project has no stand-in for is drawn in Liberation Sans, and says so in the log - a large one is drawn from its own glyphs (entry 3); and the Axis names' Fraktur, whose licence forbids passing the file on, is drawn only where whoever builds the game has downloaded it (`fonts/readme.md`) - which no font of the base game or BlackICE asks for any more, their `old_english` being large |
| why | the same text on every machine; and the original's typefaces are commercial and cannot be passed on, so open ones stand for them |
| to undo | nothing to undo; a mod that wants a face supplies it (entry 3) |

`fonts/readme.md` has which typeface stands for which.

## 5. ~~The colours of coloured text are fixed~~

**Reversed 2026-11-19** ("Yes, lets implement the colours now."): the colours are the files', read as the original reads
them - each font's `color_override`, then one table every font's `colorcodes` fills, the first value per letter standing,
the `.gfx` files in the listing's order - and a letter neither has changes nothing (`docs/mechanics/interface.md`,
section 6). What follows is kept as it was decided, for the record.

**Decided** 2026-10-08, twice: first of the red, green and yellow as
they looked ("Good guess. They can stay that way."), and again the same day once it was
known that the original's are in its files ("For now it can stay the way it is."). **For
now** is the decision's own word: this one is expected to be looked at again.

| | |
| --- | --- |
| the original | takes an escape letter's colour from the font's own **`color_override`** block, else from **one table every font's `colorcodes` fills** - the first value given for a letter winning in each, the `.gfx` files in their listing's order - else changes nothing (corrected from `reversing/findings/FINDINGS-fontterrain.md`, section 1; this row said until then that `colorcodes` was each font's own). So in Their Finest Hour `chatfonts.gfx`, listed before `core.gfx`, would give the shared table its green (0 159 3) and a `P`, and BlackICE's edits to `core.gfx`'s `colorcodes` would change nothing but where `chatfonts.gfx` has no letter - inferred, the listing's order not read |
| here | seven letters have a colour fixed in the code, the same for every font: `R`, `G`, `Y`, `B`, `W`, `b`, `g`. Neither block is read |
| the difference today | the base game's red is the same to a point, and its white, black and grey the same; its green differs (0 159 3 shared and 0 255 0 on the `_black` fonts, against ours, about 26 204 26), its yellow deeper (255 189 0 against 255 217 0) and its blue pure (0 0 255 against about 64 128 255); it also has a dark red, `r`, and a `P`, which are not among our seven and so change nothing |
| a mod loses | any colour it changed in a `color_override` - BlackICE's five fonts' - any letter it added, and a shared colour where its file is parsed first |
| why | the colours were chosen by eye before anyone knew where the original kept them, and they look right |
| to undo | read `colorcodes` into one shared table and `color_override` into each font, the first value per letter winning, the `.gfx` files in their listing's order - `reversing/findings/FINDINGS-fontterrain.md`, section 1 |

`docs/mechanics/interface.md`, section 6.

## 6. ~~The player's country starts on its history's laws~~

**Reversed 2026-11-02** ("Ok, then lets delete the entry"): the player's country starts as the
original's does, its laws and technology brought forward with every other country's. The reading of that day found that
part of what moves the player's laws before the first screen is **the engine's own**, not the AI's: as a new game is
entered the original moves every country's laws to the latest each group allows and buys every country a head start in
technology (`docs/mechanics/politics.md`, section 13; `research.md`, section 9; `reversing/findings/FINDINGS-starttech.md`).
The Lua's look at the laws now runs for the player's country too (`politics.md`, section 12). What follows is kept as it
was decided, for the record.

**Decided** 2026-10-08, the original having been checked in play: a fresh
1936 game as Germany shows `two_year_draft` on the first screen with nothing touched,
where Germany's history says `volunteer_army`. "So this looks like a bug, because the game
AI should not have touched it." Asked whether this project should leave the player's
country alone: "Yes it should leave the players history laws."

| | |
| --- | --- |
| the original | by the first screen something has moved the laws of every country, the player's included: Germany is two laws up in conscription and two in the economy, which is the shape of the AI script's own rule, "the next law up, if it is allowed". Its units are then made under the changed conscription law |
| here | the country the player plays starts on the laws its history files give it, and its units are made under those. An AI, once there is one, chooses laws only for the countries it runs |
| the difference today | as Germany: `volunteer_army` and `basic_mobilisation` where the original shows `two_year_draft` and `war_economy`; reserves at a quarter of their strength, not half; reserves nobody gave an experience at 3.75, not 7.5; 469 manpower, not 882 |
| a mod loses | nothing of its files: a history file's laws now mean what they say for the player. A mod balanced around the player getting the AI's opening choices for nothing - which is what the original gives - will find the player's start weaker than it was tuned for |
| why | the files say what the country starts with, and nothing a player did changed it. It was taken for a bug in the original rather than a rule |
| to undo | let the AI's opening pass run for the player's country as well, before the units are made |

Two things this does not settle. **Ministers**: the original's AI script changes those
before the first hour too, and the question was asked about laws. And **the countries the
AI does run**: whether their units are made before or after its opening choices is for
when the AI is built - in the original it is after, for conscription.

Nothing has to be built for this today: there is no AI, so every country starts on its
history's laws. The entry is here so that the AI, when it comes, is not given the
player's country on the first day.

**What moves them was read** (`reversing/findings/FINDINGS-luahost.md`, section 3):
entering a new game, the original calls the install's Lua `Laws(country)` for every country -
not guarded by who plays it - just after asking `AI_GenerateNonHistoricalRelation`, and
`ai_politics_minister.lua`'s `Laws` posts a change of law for each group it wants moved. So the
"something" is a script call, and this entry is that one call not made for the player's country.
`docs/mechanics/lua.md`, section 5, has it; for the countries the AI runs it waits for the AI.

**The AI's politics was built** (`docs/mechanics/politics.md`, section 12), and keeps to this entry:
a new game's `Laws(country)` and the politics minister after it are for the countries nobody plays, so the player's
ministers are left alone too, which was not raised for a decision. The question left open above is answered as the
original does it: the countries the AI runs have their units made first and then the laws changed, the change cutting
each brigade to its new ceiling. As Germany, the original's AI countries' brigades now start as the save has them for
3435 of 3534, where the history's laws gave 3041.

`docs/mechanics/units.md`, section 8; `reversing/findings/FINDINGS-unitstart.md`, section 9.

## ~~7. A counter always carries its unit's name~~

**Ended 2026-11-12**: the settings are built, so by its own terms this decision is over, and it was put back
among the worklist's *Loose ends* as work to do - the counter to follow `show_unit_names` as the original's does.
**Undone 2026-11-14**: it does - on, the unit's name; off, its leader's, or nothing - so nothing of this entry stands
(`docs/mechanics/mapunits.md`, section 2). The table below is as it was when the entry ended.

**Decided** 2026-10-09, on learning that the original writes the unit's name
on a counter only with a setting on: it can stay that
way until the settings are implemented. **Until then** is the decision's own word: this one ends when the settings are built.

| | |
| --- | --- |
| the original | reads `show_unit_names` from the player's `settings.txt`. On, a near counter carries its unit's name, cut to eight letters; off - which is what it is until the file says otherwise - the name of the unit's leader, and nothing for a unit with none |
| here | the unit's name, always. `settings.txt` is not read. Units have leaders (`docs/mechanics/leaders.md`); the counter still carries the unit's name, as decided |
| the difference today | a player who had the setting off sees unit names where the original showed leaders' |
| a mod loses | nothing: it is the player's setting and not a mod's file |
| why | the reference games are played with it on, and without leaders, when this was decided, the other way would have left every counter bare |
| to undo | read the setting, and with it off write the leader's name. The rule is `reversing/findings/FINDINGS-counters.md`, section 4 |

`docs/mechanics/mapunits.md`, section 2.

## 8. Opening a battle's window does not move the map

**Decided** 2026-10-09, on trying the window: "Please dont center on the
province when opening the battle screen." It was not known at the time that the original's
row does; that was raised for a decision afterwards.

| | |
| --- | --- |
| the original | a click on a battle's row in a unit's panel selects the battle and puts the province fought over in the middle of the map. What a click on the battle's marker does was not read |
| here | the row and the marker both bring the window up, and the map stays where it is |
| the difference today | a player who used the row to find a battle far away has to go there himself |
| a mod loses | nothing: no file says it |
| why | the jump was found unwanted; a battle opened by its marker is on screen already |
| to undo | one line, where the session opens the window - and it could be the row alone |

`docs/mechanics/combatview.md`, section 1; `reversing/findings/FINDINGS-combatview.md`.

## 9. A released puppet is in its master's supply network at once

**Decided** 2026-10-09, the original's delay having been watched in play that
day and read as an accident of ordering and not a rule, a reading agreed to.

| | |
| --- | --- |
| the original | groups its areas for supply when land changes hands, which on a release is before the new country is anybody's puppet; so for some days each released country draws on its own capital, and only when something else has the groups made again does it join its master's network |
| here | the network is made whole whenever it is asked for, so a puppet is in its master's group, on the group's depot, from the hour it is one |
| the difference today | a country released or made a puppet during a game - by the politics screen's puppet or liberation, an event's `release` or `release_vassal`, or a rebels' independence - is on its master's depot the hour it is one, where the original's moves some days later: Manchukuo and a released North Korea go to Pusan the same day |
| a mod loses | nothing of its files. An event chain timed around those days of a puppet standing on its own supplies would find them missing |
| why | the delay is what is left over from the order two things happen in, it is not written anywhere a mod could read or set, and keeping it would mean keeping the network up to date piece by piece as the original does only to be late in the same places |
| to undo | make the groups again only when a province changes hands and on whatever else the original does it on - which was not read (`docs/mechanics/supply.md`, *Not established*) |

`docs/mechanics/supply.md`, section 9; `reversing/findings/FINDINGS-supplynetwork.md`,
section 10.

## 10. A requirement tooltip is indented as BiceLib corrects it

**Decided** 2026-10-12, when the technology screen's tooltips were taken up:
BlackICE's BiceLib.dll already has a hook that fixes the indentation of those tooltips, and its
fixed logic is the one to use.

**Extended** the same day to every block of conditions written as words - a decision's `allow` on
its info icon (`docs/mechanics/scripttext.md`, section 3) - since the DLL corrects the one renderer
all of them go through. Not raised for a decision separately; `CConditionText` is where it is done,
and where a country scope's conditions now have their asterisks. Effects have no correction and keep
the original's indent.

**And one step past the DLL's**, the same day: a block inside a `not`, below the top, is given no
asterisk of its own, the `not`'s standing for it. The corrected sums give it one beside the `not`'s,
and on seeing "(*)(*)Germany do NOT control Paris" in a decision's tooltip: "Something
is wrong with the asterisk for the negation. It is rendered twice." Whether the DLL draws two as
well was not looked at.

| | |
| --- | --- |
| the original | writes an `allow` block's conditions with three spaces a level, but gets the depth wrong inside an "all of" and a "one of": a block's header indents a line its parent placed, its conditions sit level with the header, a block inside a block starts again at one level, a block inside a scope has no asterisk, a country scope's conditions none either, and a "none of" indents its condition into the middle of its parent's line |
| here | the same lines, words and order, with the corrected arithmetic the mod's DLL patches in: no header indents itself, each condition of a block one level deeper than the block, a block in a block at its real depth, a block's asterisk drawn, and a "none of" on its parent's line |
| the difference today | only the spaces before a line and an asterisk on a block inside a scope or a country scope. No base game technology nests deeper than three levels; a decision's `allow` and a technology's take every condition, country scopes among them, so a mod's deeper blocks show it most |
| a mod loses | nothing of its files; a mod that worked round the original's indentation in its texts would see its own spaces added to correct ones |
| why | the original's is a bug that makes a nested block unreadable, and the mod already plays with it mended |
| to undo | put the three sums in `CConditionText` back to the original's (`reversing/findings/FINDINGS-techtext.md`, section 2 has them). That one class draws a technology's `allow` as well as a decision's, `CRequirementText` having been folded into it |

`docs/mechanics/technologyscreen.md`, section 9; `reversing/findings/FINDINGS-techtext.md`,
sections 2 and 4.

## 11. The AI's choice of an event's option is drawn on the game's own generator

**Decided** 2026-10-12, on the question of how the AI should draw it: the game's own
generator, over the original's wall clock and over the event scope's state of chance.

| | |
| --- | --- |
| the original | weighs each option by its `ai_chance`, cuts each share of a hundred to a whole number, and takes the first option a roll of 0 to 99 does not pass - the roll from a **fresh generator seeded with the time of day**, so the choice is reproducible from neither a save nor a seed |
| here | the same weights, the same shares, the same test and the same fall to the first option - the roll from **the game's own generator**, seeded once from the game's seed |
| the difference today | which option an AI country takes, run against run: here a game played the same way chooses the same; in the original it differs every time |
| a mod loses | nothing; no file can tell the two apart |
| why | a game here is replayable from its seed and its commands, and the tests depend on it; a choice by the clock would make every AI event a different game |
| to undo | seed a fresh MT19937 from the clock for each choice, as `reversing/findings/FINDINGS-eventfire.md` section 1.2 has it |

`docs/mechanics/events.md`; `reversing/findings/FINDINGS-eventfire.md`, section 1.2.

## 12. The map always shows counters: `alwaysCounters=no` is not supported

**Decided** 2026-10-15, on its being shown that the weather map's pictures follow the setting: "'no' means to use
sprites, but no one uses them and they are also not easily moddable. So they are more or less a dead feature."

| | |
| --- | --- |
| the original | `mapRenderingOptions`' `alwaysCounters` in the player's `settings.txt`: `yes` draws counters at every zoom and the weather map mode's plain `_simple` icons; `no` draws the units as figures close in and the weather as clouds with rain and snow falling under them |
| here | always as `yes`: counters, and the `_simple` weather icons; a `settings.txt` saying `no` is reported and read as `yes` |
| the difference today | the units' figures and the full weather art of `interface/mapitems.gfx` - `weather_rain`, `weather_snow` and the rest without `_simple` - are never drawn; nor is `selection_projection`, the mark the original lays under a selected unit only without counters (`docs/mechanics/movement.md`, section 7) |
| a mod loses | what it gives those types and its unit figures; its `_simple` types and its counters are drawn as before |
| why | nobody plays with them, and the figures are not easily modded: a dead feature |
| to undo | read `alwaysCounters` and draw the figures and the full weather pictures - the layer that drew the clouds, the falling rain and snow and the lightning was built and taken out the same day (`docs/mechanics/weather.md`, section 6) |

`docs/mechanics/weather.md`, section 6; `docs/mechanics/settings.md`. The game options' box for the setting is put
greyed, with a tooltip saying so, or put away where a mod declares the interface's scale in its place (entry 37).

## 13. The player's settings are the original's `settings.txt`

**Decided** 2026-10-15: for now the existing settings.txt is read - the one in the
Documents folder, not the one next to the exe.

| | |
| --- | --- |
| the original | writes and reads `settings.txt` in `Documents\Paradox Interactive\Hearts of Iron III`, and ships one beside the executable |
| here | reads the one in the Documents folder ~~, and never writes it~~; the one beside the executable is not read |
| the difference today | ~~a setting changed here is not kept; nothing here changes one yet~~ none: the game options window writes it (`mechanics/gameoptions.md`), and a session writes it as it ends |
| amended | **2026-11-04**, on the question whether the game options window's Apply should write that same file as the original does: "Write the original's file". So it is written there, in the original's format, and a change made here is the original's next time too - as the message settings' `messagetypes_custom.txt` already is (`mechanics/ingamemenu.md`, section 5) |
| a mod loses | nothing; a mod has no `settings.txt` of its own |
| with a mod | **2026-11-16**, the mod layer (`mechanics/mods.md`): the file is the mod's player folder's, `Documents\...\Hearts of Iron III\<user_dir>\settings.txt`, as the original writes it. Where that folder has none, the original reads `settings.txt` over its search path - the mod's folder, then `tfh/`, then the install's root, which ships one - and never the plain Documents folder's (`reversing/findings/FINDINGS-modlayer.md`); this reads the player's folder alone and takes the defaults, by the decision above, given again for a mod: "User folder only". Without a mod the original falls through the same way when the Documents folder has none; this does not |
| why | the player's settings are where the original keeps them, and one file serves both |
| to undo | settings of our own, in our own file |

`docs/mechanics/settings.md`.

## 14. The right-click menu and the five side menus are not built

**Decided** 2026-11-04, on the leftovers wave's reading: "Yeah dont build them."

| | |
| --- | --- |
| the original | makes `interface/rightclickmenu.gui`'s menu and `sidebar.gui`'s provinces, army, naval, air and combat menus, and shows none of them to a player: the menu's in-game rows are never filled, and the side menus' top-bar handlers are never attached to a button. Its one live piece is a developer's: Shift and the right button over an element in the main menu, `Reload: <file>` and `Close` (*inferred* to show) |
| here | neither file is read; `sidebar.gui`'s deploy menu is, as before |
| the difference today | none a player sees; a developer has no Shift-and-right-click reload of one `.gui` file in the main menu |
| a mod loses | nothing reachable: a `topbar.gui` that restores the `button_view*` buttons gets buttons that do nothing in the original too |
| why | nothing in the original reaches them; building them would mean inventing a way in |
| to undo | build them from `reversing/findings/FINDINGS-leftovermenus.md`, which has every row, click and figure |

## 15. A loaded save goes on with its own generator

**Decided** 2026-11-04, on the question whether a load should restore the save's `seed` and `count`: "Yes".

| | |
| --- | --- |
| the original | writes its generator's `seed` and the number of draws, `count`, into every save, and **throws both away on a load** - `CGameState::LoadKey` takes neither - so a loaded game draws on whatever the generator holds (`reversing/findings/FINDINGS-savegame.md`, section A.3) |
| here | a load seeds the game's generator with the save's `seed` and draws `count` times, so a loaded game goes on with the draws the saved game would have made. **`count` is written whole** (the user's word): where the original's is a 32-bit figure, ours goes past 2,147,483,647, which a late BlackICE game reaches in 1943 - cut to 32 bits it came back negative and a load drew nothing (`performance.md`, section 9); the original, taking no `count`, loads such a save as any other. **The AI's own generator** (`mechanics/landcombat.md`, section 8) is not in a save, as in the original, and a load seeds it from the save's `seed` at its first draw - decided 2026-11-12, to keep the save's keys the original's; writing it is in `enhanced.md` |
| the difference today | the rolls after a load: here a save loaded twice plays the same; in the original it need not |
| a mod loses | nothing; no file can tell the two apart |
| why | a game here is replayable from its seed and its commands (entry 11), and a load should not end that |
| to undo | leave the generator as it stands and take neither key, as the original does |

## 16. An autosave holds the turn of the day, whatever the speed

**Decided** 2026-11-05, on its being shown that the reference autosaves hold the first hour of the day: on a slow speed it
lands on 0, and that is to be fixed in OpenHOI3.

| | |
| --- | --- |
| the original | decides on an autosave as the day begins and writes it a frame later (`reversing/findings/FINDINGS-autosave.md`), so what it holds hangs on the speed: at a slow speed the turn of the day, `1941.7.1.0`; at a fast one an hour later, `1941.7.1.1`, as every reference autosave |
| here | the autosave is decided on as the day begins, the hour that turned it run whole, and made a frame later with no hour started in between - the frame the notice `AUTOSAVING` is drawn in (`mechanics/loadingscreen.md`, section 6); at first it was written as it was decided. It is now made beside the frames that follow, the game held for it, rather than on the frame's thread (`mechanics/savegame.md`, section 11) - the same game, so the same file. Always the turn of the day |
| the difference today | an autosave made at speed holds the hour before the original's would |
| a mod loses | nothing; no file can tell the two apart |
| why | a save should not hang on how fast the game was running when it was made |
| to undo | let the hours start while an autosave is held (`CSession.StartHours`) |

## 17. The front end greys the scenarios and the custom games ~~, and offers one bookmark~~

**Decided** 2026-11-06, choosing a "Pared-down lobby" - the original's main menu and its lobby "as far
as one start needs" - which follows from entry 1. Read in `reversing/findings/FINDINGS-frontend.md`; the screens are
`docs/mechanics/frontend.md`. **Amended 2026-11-15** with entry 1: the other bookmarks and the Quick Start panel, whose
four buttons start bookmarks, are no longer part of this decision but planned work (the worklist's *Loose ends*); until
they are built the lobby offers the defines' `start_date` alone and `toggle_quick_normal` stays greyed. The Scenarios and
Custom Games tabs stay greyed as decided. **Built** (`docs/mechanics/bookmarks.md`): the lobby offers every
historical bookmark, `simple` picks the first panel and the Quick Start panel's four buttons start their games, so what is
left of this entry is the two tabs.

| | |
| --- | --- |
| the original | opens on the Quick Start panel where `settings.txt` says `simple=yes` - four buttons starting Germany in 1939, the United States in 1936, Japan in 1941 and the Soviet Union in 1941 - and on the main menu where `simple=no`; its lobby offers every bookmark of `common/bookmarks.txt`, the scenarios and the custom games |
| here | ~~the main menu always comes first and `simple` is not read for it; `toggle_quick_normal` is greyed; the lobby offers only the bookmark of the defines' `start_date`, and~~ its Scenarios and Custom Games tabs are greyed - each ~~of the three~~ with a tooltip of ours saying why (decided: "add them but grey them out with a tooltip that explains it") |
| the difference today | ~~a player whose `settings.txt` says `simple=yes` sees the main menu where the original shows Quick Start; a player cannot start at a later bookmark or~~ a player cannot open a scenario or custom game |
| a mod loses | its scenarios and custom games; ~~its other bookmarks and the Quick Start panel's buttons - until bookmarks are built, those too~~ |
| why | entry 1: the campaign is the one way into a game. ~~The bookmarks wait only on being built~~ |
| to undo | ~~for the bookmarks, build them (the worklist's *Loose ends*) and take the greying off `toggle_quick_normal`;~~ for the two tabs, entry 1 first |

## ~~18. Arcade cannot be chosen~~

**Undone 2026-12-21**, on the user's word ("we currently don't support the Arcade mode. Please implement it"): Arcade's
supply is built, every place of D.2's, the row's arrows turn Normal into Arcade and back, and a save or a
`gameplaysettings` saying Arcade plays in Arcade - so nothing of this entry stands (`docs/mechanics/supply.md`, section
19). The table below is as it was when the entry ended.

**Decided** 2026-11-06 in building the lobby's options, and not raised for a decision: Arcade's supply is not built, so
offering it would offer the normal mode under another name. Read in `reversing/findings/FINDINGS-frontend.md`, D.2; the
panel is `docs/mechanics/frontend.md`, section 4.

| | |
| --- | --- |
| the original | the lobby's Game Mode row offers Normal and Arcade; Arcade draws every unit's supplies and fuel from its capital, with no network, no supply convoys and the Supply map mode greyed |
| here | the row's arrows are greyed and the mode stays Normal; a save or a `gameplaysettings` saying Arcade is read and kept, and plays as Normal |
| the difference today | Arcade is not offered, and a game in Arcade plays with the network |
| a mod loses | nothing of its files; a player loses the mode |
| why | it is not built |
| to undo | build Arcade's supply (D.2's sixteen places) and take the greying out of `CLobbyOptions` |

## 19. A screen the AI runs is greyed

**Decided** 2026-11-06, on seeing the screens greyed under Ai Control: the original greys out
nothing when switching to AI control, but greying it out is better and is kept - with the
sliders greyed too, and the intelligence screen's Production and Ministers buttons left usable. A list's own scrollbar is
neither greyed nor stopped, as in the original, whose list never hands the setting to its bar
(`interface.md`, section 2). Read in
`reversing/findings/FINDINGS-frontend.md`, C.4; the screens are `docs/mechanics/frontend.md`, section 4.4.

| | |
| --- | --- |
| the original | under the AI each screen's controls - the same ones as here - stop taking the mouse: a click on them passes through, and **they look exactly as before** |
| here | the same controls are greyed - drawn as a disabled button is, the sliders' bars and knobs as well - and take no click; and **the production screen's sliders are greyed while its slider automation is above Manual Control**, the script setting them each day, where the original leaves them to be moved (decided: "make the slider ai mode of the production screen grey out the slider"); and **handing production to the AI puts the slider automation back to Manual Control**, where the original keeps the level - decided the same day: otherwise "it looks confusing if the player has the sliders on prioritize production, but the bigger AI actually prioritizes upgrades". A save made after it writes `automate_sliders=0` |
| the difference today | the player sees what the AI holds; the original shows nothing and ignores the click |
| a mod loses | nothing: no file says how a screen under the AI looks |
| why | a preference: it shows which controls are the AI's |
| to undo | have `CGuiObject.Greying` keep the element's look and only refuse the mouse |

## 20. An edited river bitmap is traced from its own sources

**Decided** 2026-11-06, on learning that the rivers' sources are kept in `map.bin`, which the original
tests by date against nine map files and not `rivers.bmp`: "switch to the map.bin way, but also fix the fault". Read in
`reversing/findings/FINDINGS-mapdraw.md`, C.6; the rivers are `docs/mechanics/mapdraw.md`, section 4.

| | |
| --- | --- |
| the original | `map.bin` holds the rivers' sources - every index-0 pixel of `rivers.bmp` - and is built again only when one of positions, provinces.bmp, terrain.bmp, definition.csv, adjacencies, terrain.txt, continent, region or coastlines is missing or newer than it; **an edited `rivers.bmp` alone is traced from the old sources** over the new pixels, so rivers break off or are lost until something else rebuilds the file |
| here | the sources are read from `map.bin` as the original reads them, and the file is tested against `rivers.bmp` too: where the bitmap - or any of the nine - is missing or newer, or there is no `map.bin`, the sources are those its builder would write, taken from the bitmap, and the log says so (`CMapBin`) |
| the difference today | only after `rivers.bmp` is edited with no other map file: the original draws the old sources' rivers, this the new |
| a mod loses | nothing: a mod's rivers are what its bitmap says |
| why | as decided: the original's test is a fault |
| to undo | take `rivers` out of `CMapBin`'s list of sources |

## 21. The fog of war turned off is the player's alone

**Decided** 2026-11-08, on the debug menu's `debug fow` switch being built as the original's: "Could you make
it not affect the AI?" Read in `reversing/findings/FINDINGS-espionage.md` (the daily rebuild) and
`reversing/findings/FINDINGS-navaldetection.md` (the sea battle's roll); the rule is `docs/mechanics/intelligence.md`,
section 3.

| | |
| --- | --- |
| the original | its console's `debug fow` off fills every country's knowledge of every province with 9 at each day's rebuild - the AI's too - and any fleet finds an enemy's without the roll |
| here | the countries played alone know every province at 9, given at the end of the rebuild, and only their fleets skip the roll; every other country knows what it would with the fog of war on |
| the difference today | with the switch off the AI plays as it would with it on: it does not see through the fog because the player turned it off |
| a mod loses | nothing: no file sets it |
| why | as decided: a debugging aid for the player should not change how the AI plays |
| to undo | fill every country's bytes with 9 at the start of `CProvinceIntel.Rebuild` where `FogOfWar` is off, and drop the played test in `CNavalSpotting.ShouldStart` |

## 22. The map cache is the Documents folder's alone

**Decided** 2026-11-08, on learning that the game was drawing from the install's shipped cache: "Please dont use that mapcache. Only use the one from documents". The rule is `docs/mechanics/mapcache.md`, section 11.

| | |
| --- | --- |
| the original | looks in the player's folder and then the install, so Their Finest Hour's shipped `tfh/map/cache` serves until something newer is built |
| here | the game asks `Documents\Paradox Interactive\Hearts of Iron III\map\cache` and nothing else, and builds the cache there where it is not the map's |
| the difference today | the first start after that folder is emptied takes about 2.3 seconds longer and writes about 220 MB to it; what it draws is the same, every file being the shipped one byte for byte |
| a mod loses | nothing: a cache is derived data |
| with a mod | **2026-11-16**: the folder is the mod's player folder's `map\cache`, the original's write folder with a mod, and nothing else - where the original would also find a cache in the mod's folder or the install (*likely*, `reversing/findings/FINDINGS-modlayer.md`); decided: "User folder only" |
| why | as decided |
| to undo | have `CMapCache.OpenOrBuild` take `Open`'s answer first, and pass `askInstall: true` |

**And since 2026-11-20 a cache the original wrote into the player's folder is no longer taken as it is**: "make the
map-cache rebuilding more thorough", after a machine whose cache lay half in the install and half in the player's
folder drew a broken map. A cache is used only where it ends in our own list of its contents and every file is
there (`mechanics/mapcache.md`, section 11); the original's is built again once, the same bytes, and the list - one
file the original does not know - is left in its folder.

## 23. A lent unit's leader cannot be changed

**Decided** 2026-11-09, the original having been seen in play letting the host do it.

| | |
| --- | --- |
| the original | the panel's `leader_button` on a lent unit is first disabled and then enabled again by a later test in the same routine, so the host may open the leader window, which lists the host's own leaders |
| here | the button and the portrait are greyed for a lent unit, and the command is refused |
| the difference today | the host cannot give a unit lent to it one of its own leaders |
| a mod loses | nothing; this is the engine's rule |
| why | a choice: a lent unit is the lender's |
| to undo | drop the `Lender` tests in `CUnitPanelText.MayChangeLeader`, `CUnitHeaderEntry` and `CAssignLeaderCommand` |

`docs/mechanics/expeditions.md`.

## 24. A loaded unit's first attack estimate counts its whole modifier

**Decided** 2026-11-11, ours, not raised for a decision: uninitialised memory cannot be reproduced.

| | |
| --- | --- |
| the original | the AI's attack odds keep the part of each unit's modifier that hangs on the unit alone - combined arms, experience, the leader, dissent, supplies, the difficulty, and for a defender its dig-in, ground and encirclement - in a cache that nothing initialises, so a loaded unit's first estimate counts that part or nought by what memory held, differently from run to run |
| here | the part is always counted, as the original counts it after the unit's first hour |
| the difference today | a loaded game's first AI estimates: tried the other way - nought for every loaded unit - entering the August 1938 save gave 110 of 110 land orders and the July 1941 save 16 the original did not give, where this gives 107 of 110 and 1 |
| a mod loses | nothing; this is the engine's arithmetic |
| why | counting the part matches the most units, and the original's own answer is not reproducible |
| to undo | there is no faithful undo; a run's nought units are not knowable |

`reversing/findings/FINDINGS-liveread.md`, section 46; `docs/mechanics/moving.md`, section 11.4.

## 25. BiceLib's Lua functions are not provided

**Decided** 2026-11-11: an accepted break. **Confirmed 2026-11-16**, after a first attempt at giving the
functions as `OpenHOI3.BiceLib` was taken back off main: compatibility patches for a DLL made for another binary are not
for the normal engine, which is finished first, with BlackICE testing the original's own modding API; BiceLib's patches and
mechanics, and an API for mod-defined native interface elements, belong to the enhanced engine (`docs/enhanced.md`, *Asked
for*; the attempt was discarded, and the enhanced engine starts afresh). The one fix BlackICE cannot play without is
made for every game: entry 29. BlackICE's `bicelib_lua.lua` passes over the DLL where the global `OpenHOI3` is set.

| | |
| --- | --- |
| the original | with BlackICE, `script/bicelib_lua.lua` calls functions that BiceLib - the mod's DLL, injected into the original's process - registers with the game's Lua, for its overlay, autosaves, map modes and commands |
| here | nothing provides them, so a call to one fails where the mod is played |
| the difference today | none in Their Finest Hour alone; with BlackICE, every BiceLib feature is missing |
| a mod loses | every BiceLib feature, until the interface below exists |
| why | BiceLib's features are to come back as a native interface of this engine's own that the mod can call, built from the fact base's prose, never from BiceLib's code or offsets |
| to undo | build that interface; nothing here is to be removed |

## 26. A click with a docked fleet or a based air unit selected goes where it is aimed

**Decided** 2026-11-13, the original's having been tried in the running game: in this case an
exception is made and the fixed Fleet -> Fleet is implemented right away.

| | |
| --- | --- |
| the original | while exactly one unit is selected that has no counter on the map - a fleet lying in port, an air unit at its own base - its click test offers no building picture and no counter but those of the same owner's units in that unit's own province, and otherwise answers nothing; so clicking a port with fleets in it goes *fleet, nothing changes, fleet* - every second click is lost |
| here | the click goes to what is under it as it does with anything else selected - a port's or an airfield's picture to the next of the player's units there, a counter to its unit - so a port goes *fleet, fleet* |
| the difference today | no click is lost going round a port's or an airfield's units |
| a mod loses | nothing; no file says anything about it |
| why | as decided: the original's lost click is a fault |
| to undo | in `CMapView.Click`, while the one unit selected has no counter, ask no building picture and take a counter only of the same owner's units in that unit's province, falling to nothing otherwise |

`reversing/findings/FINDINGS-seaair.md`, section 6.

## 27. A bookmark chosen makes the world afresh at its date

**Decided** 2026-11-15: proposed by the session building bookmarks and accepted ("Ok") before the build.
Read in `reversing/findings/FINDINGS-bookmarks.md`, sections 1.3, 2.1 and 4; the spec is `docs/mechanics/bookmarks.md`,
section 2.

| | |
| --- | --- |
| the original | keeps one world in the lobby and moves it: a later bookmark replays the history from the clock to its date; an earlier one **rewinds to the defines' `start_date`** - each entry's undo - and replays forwards. An undo is not always exact: a dated `manpower` undone writes the officers into the manpower, a `revolt_risk` comes back cut to whole points, a land leader's `rank` undone takes him off his unit - so a later bookmark chosen and then an earlier one may leave a world unlike the earlier one chosen at once |
| here | every bookmark chosen makes the world afresh at its date, from countries read anew: the same world whatever was chosen before |
| the difference | only after a later bookmark and then an earlier one, and only where an undo is inexact - the manpower is set again by every new game, and the lobby has no units for a leader to leave |
| a mod loses | nothing a file says |
| why | one way to make a world at a date - the one a first choice takes - and no undo to keep for every kind of history entry |
| to undo | keep the lobby's world and move it, giving every history entry an undo as the original's, the rewind with them |

## 28. The player's folder is not a layer of game files

**Decided** 2026-11-16, on its being shown the original's search path with the player's folder in front and its
`music` folder of `.mp3`s: "Keep entry 28". The switch is `CModRules.UserFolderIsLayer`.

| | |
| --- | --- |
| the original | reads every file through a search path whose front is the player's folder - `Documents\Paradox Interactive\Hearts of Iron III` without a mod, `...\<user_dir>` with one - so a file put there stands in for the mod's and the install's (`reversing/findings/FINDINGS-modlayer.md`) |
| here | the player's folder is asked by name only for what the game writes there - the settings, the saves, the message settings, the map cache, the logs, the battle plans; a game file is looked for in the mods' folders, `tfh/` and the install (`mechanics/mods.md`, section 2) |
| the difference today | the base game's player folder holds a `music` folder of `.mp3`s, which the original's search path puts in front of the install's music folder and this does not look in; nothing else in it is a game file. The file checksum walks the original's whole search path, the player's folder first, and is the original's figure |
| a mod loses | nothing it ships: a mod's own files are in its folder. A player's own file dropped into the player's folder to override one is not read |
| why | so that the base game reads what it read before the mod layer, and a stray file in the Documents folder does not change a game |
| to undo | set `CModRules.UserFolderIsLayer`, which puts the player's folder in front of the layers with a mod; without one it would need the Documents folder added too |

## 29. A province's most infrastructure is its `infra` building's

**Decided** 2026-11-16, setting BiceLib aside for the normal engine: BlackICE runs without its DLL
but for this one fix, which the normal engine keeps for every game - "Keep the fix, record it".

| | |
| --- | --- |
| the original | stores the figure of whichever infrastructure building it writes last - a plain store, a level built writing a tenth of its level whatever the building's figure - so a mod adding a second one puts provinces out of every supply area once a game is loaded: BlackICE's `extra_infra` left 1,603 provinces in none, and the original's AI crashed on them (`reversing/findings/FINDINGS-extrainfra.md`, sections 2 and 6) |
| here | the first building of the infrastructure kind, `infra`: what was built of it, damaged or not (`CSupplyFigures.MostInfrastructure`; `mechanics/supply.md`, section 2) - what BlackICE's DLL makes it with `fixMaxInfrastructure` |
| the difference today | none in Their Finest Hour, which has one infrastructure building; BlackICE's areas as with its DLL |
| a mod loses | a second infrastructure building's figure standing in for the first's, which no mod is known to want |
| why | so that BlackICE plays without its DLL, the normal engine giving none of BiceLib (`docs/enhanced.md`, *Asked for*) |
| to undo | store the last building written's figure in `CSupplyFigures.MostInfrastructure` |

## 30. The install's Lua runs on LuaJIT, and `pairs` walks a table in LuaJIT's order

**Decided** 2026-11-19, on a measurement of both interpreters: "I think the 'pairs' issue is not that big of a deal.
Since the pairs order is unspecified, no code should rely on it" - and the original's Lua kept "with a switch".

| | |
| --- | --- |
| the original | runs its scripts on Lua 5.1.4, its `lua5.1.dll`, whose tables hand `pairs` and `next` their entries in an order that follows from 5.1.4's hashing and layout |
| here | LuaJIT's interpreter, set to answer the C interface and the scripts as 5.1.4 does - integers 32 bits wide and rounded to even, `math.mod` and `string.gfind` - but laying out its tables its own way (`native/luajit/readme.md`; `mechanics/lua.md`, section 1) |
| the difference today | a script that keeps the first of several equal choices may make another: within a new game's first days - the fourth in the base game, the second in BlackICE - the ministers post the same commands in another order and the production minister picks other brigades among equals, so a game plays otherwise from the same seed. Every check against the start save comes out the same under both. A fraction given to `string.sub`, `string.byte` and a few others is cut where 5.1.4 rounds it, which no script was found to do. **And its arithmetic is double precision** where the original's runs on an x87 held at 24 bits; the 5.1.4 build rounds each result so and LuaJIT cannot, so a trading script's test that comes out equal to the thousandth may answer otherwise - Turkey's trade of 7 September 1939 did (`mechanics/lua.md`, Ours) |
| a mod loses | nothing a script may rely on - Lua leaves the order unspecified - but a mod's AI may choose otherwise among equals than it does in the original |
| why | about a fifth of the AI's Lua time: about 256 ms of a BlackICE day to 199, measured back to back on one build (`docs/performance.md`, section 2) |
| to undo | `OPENHOI3_LUA=5.1.4`, the client's `--lua=5.1.4` or the savegame tool's `lua=5.1.4` runs the original's Lua 5.1.4, still built beside it (`CLuaInterpreter`); making it the default is `CLuaInterpreter.Chosen`'s fallback |

## 31. Games between machines are our own: no LAN scan, no metaserver, another port

**Decided** 2026-11-20: "We shouldnt get limited by the old in this regard" - our own networking, with direct
connections by address only - and, of the menu, "just build the menu exactly like the original. Since it is defined
in the gui files and is moddable we need to use that."

| | |
| --- | --- |
| the original | its multiplayer menu scans the local network for games and lists them, joins one of them or an address on port 1638, and opens the metaserver; machines speak its own protocol |
| here | the same menu from the same `.gui` elements (`mechanics/frontend.md`, section 8), over our own connection (`docs/multiplayer.md`): **nothing is ever found by a scan**, so the list holds its None row and Join Lan Game stays greyed; **the metaserver's button is greyed**; **the port is 19390**, and an address may end in a colon and another, an IPv6 address standing bare or in square brackets; a host's game name is asked for and used for nothing; the connect log's lines are the original's keys said for our own outcomes |
| a mod loses | nothing of its interface: every element is found by the original's names. A game cannot be joined with the original's executable, nor one of the original's from here |
| and with it | the command queue's history of the last hundred serials, which skips a command come twice over the original's protocol, is not kept: nothing here delivers a command twice (2026-11-28, "Document only"; `mechanics/tick.md`, section 4) |
| why | a drop-in engine cannot share a game with the original in any case, its simulation not being bit for bit the original's; and the original's transport is not worth making again |
| to undo | a scan of the local network and a list of what it finds would fill `games` and enable `join` (`CMultiplayerMenu`); the port is `CLineLink.DefaultPort` |

**And in the lobby** (`mechanics/frontend.md`, section 9), by the same decisions: ~~**one country has one
player**, where the original lets two share one~~ - **reversed the day it was written**, 2026-11-20: "I want co-op.
In the original the first player to choose the country is the 'primary' one, and gets event popups." Players may
share a country as the original lets them (`docs/multiplayer.md`, section 8). What stands: ~~**a ban is a kick**, no
list of the banned being kept~~ - a banned machine's address is kept out while the host's program runs;
**a client's Options panel shows the host's choices with every arrow greyed**, where the original greys
the difficulty's and the game mode's four and leaves the five areas' to each player - here they show the
client's own and are handed over in play (entry 60) (asked for: "The game options"; before that the panel was
hidden); its victory conditions button is not shown, which the original leaves usable ("Remove the victory
conditions button too"); ~~a save the host chooses is not sent in the lobby but as the game starts~~ -
it is sent as it is chosen; **how far a save has come is said in the chat** and not on the
players' rows (asked for so: "Save transfer progress in the overlay message, and the lobby chat"); a thrown-out
player reads the chat's line and gets no dialog. **And the port may be another**: `openhoi3_port` in the player's
`settings.txt`, a key of ours that the original drops when it writes that file ("Port setting, only via the
settings.txt for now").

**And of the chat in play** (`mechanics/chat.md`; built from the original's `chat.gui`, on "The missing
chat is the only thing I want implemented"): the window, its button, Tab and Escape, the five channels by faction
and Ctrl and Tab are the original's; **nine of its eleven slash commands, the channels players make, word
completion and the lines of `menubar.gui`'s `chat_list` are not built**, their code not being read; `/whisper` and
`/reply` are. **A mod's own shortcut on the window's `close` button is not followed** - Tab is the view's; a
player who changes faction leaves the old channel at once; and a channel's line is sent only to the machines of
the players in it. What a row looks like - the order of clock and name, the colours - is ours until the
original's is read or seen.

## 32. A headquarters handed to the AI starts defensive

**Decided** 2026-11-21: "When a player sets a unit to ai control, make the initial stance be the defensive one for all 3
kinds."

| | |
| --- | --- |
| the original | a theatre's headquarters handed over is adopted by its agent at stance 1, Prepare, its air and naval stances 0; a corps, an army or an army group keeps the stances its plan held (`reversing/findings/FINDINGS-aiplans.md`, `BuildPlan`, step 1; `FINDINGS-hqrows.md`, 7a) |
| here | every headquarters handed over - a theatre's, a corps, an army, an army group - starts **defensive** on the ground (2) and in the air and at sea (1), posted with the box (`CAutomateUnitCommand`; `mechanics/unitpanel.md`, section 9.1; `mapunits.md`, section 12) |
| a mod loses | nothing: no file sets these stances |
| why | a handed-over headquarters should neither sit at Prepare nor keep whatever its plan last held |
| to undo | post Prepare, 0, 0 for a theatre and nothing for the levels below it, in `CAutomateUnitCommand.Execute` |

## 33. The Video tab's multisampling row chooses the window's mode

**Decided** 2026-11-26: "Window modes. Fullscreen, Windowed, Borderless Window. I think we can place the setting in
the video category by replacing the 'multisample level' setting."

| | |
| --- | --- |
| the original | the Video tab's third row - `multisample_label` with the text `SM_MULTISAMPLE`, `multisample_value` and its two buttons - steps `graphics.multi_sampling` through the sample counts the screen supports and asks a restart for a change; full screen or a window is `graphics.fullScreen`, taken at the start, with no row of its own (`reversing/findings/FINDINGS-settingswindow.md`) |
| here | that row, by the same element names, steps the window's mode - Fullscreen, Windowed, Borderless Window - under the heading "Window Mode", put in force at Apply with no restart and kept as `window_mode` in `openhoi_settings.txt`, in every game; the samples and `fullScreen` are read from `settings.txt` and written back as they were, `fullScreen` choosing the mode at the start where none is kept (`mechanics/gameoptions.md`, section 3) |
| a mod loses | a `settings.gui` that words or lays out the row for multisampling is laid out the same and headed "Window Mode" whatever its `SM_MULTISAMPLE` says; the player can no longer set the samples in the game, only in the file. A mod may word the row with `OPENHOI_WINDOW_MODE` and the three `OPENHOI_WINDOW_MODE_...` keys |
| why | the three window modes were asked for, and the samples' row was the one given up for them: "I dont even know what that does" |
| to undo | bind the row's buttons to a sample count again in `CGameOptionsWindow` and `CGameOptions`, leave the heading's text alone, and give the window's mode a row of its own - an enhanced game's `openhoi_game_options` window has room |

## 34. A loaded game gains no doctrine level on entering

**Decided** 2026-11-28: "Keep it as it is." Asked after the pass over the specs listed it as a missing feature; it had
been left out and listed in `enhanced.md` as a fault, with no entry here.

| | |
| --- | --- |
| the original | entering any game - a new one, and a loaded one at every load - runs every country's six shares of IC with nothing to spend; equipment does not move, but a doctrine (a technology with `change = no`) costs nothing, so every brigade behind its country in a doctrine gains a level (`reversing/findings/FINDINGS-unitdaily.md`, section 5; `mechanics/upkeep.md`, section 5). So each save and reload hands out a free doctrine level |
| here | a new game's entry does it (`CUpgrades.RunAtEntry`); a loaded game's runs the upgrade share for its need alone (`CProduction.RunNeedsAtLoad`), and its brigades come out of the load at the levels the save gave them |
| a mod loses | nothing a file can say: which technologies are doctrines stays the files' `change` key; the extra level on a load is the exe's |
| why | a save and a load should leave the game as it would have gone on without them, and a free level at each load is a fault - listed in `enhanced.md` |
| to undo | give `CUpgrades.Run` `apply: true` in `RunNeedsAtLoad`, once a game has been loaded, and set the save checks beside it |

## 35. Making an ally a puppet keeps one alliance

**Decided** 2026-11-28: "Document only." Asked after the bytes showed the case reachable; it had been listed under *Not
built* as not traced.

| | |
| --- | --- |
| the original | the puppet row's command, where overlord and puppet are already allied, makes a second alliance between them that takes the pair; the first stays on the list of pacts and on no pair - doing nothing in play, written into every save beside the second and an alliance again after a load (`reversing/findings/FINDINGS-puppetrows.md`, step 9; `mechanics/politics.md`, section 11.1) |
| here | the alliance standing is the only one, before and after |
| a mod loses | nothing a file can say: only an ally left with no land, whose capital the overlord owns, reaches it - by a script's or a run of peaces' doing - and nothing in Their Finest Hour or BlackICE does |
| why | it is a fault of the original's (listed in `enhanced.md`), and building it faithfully means keeping an alliance that counts only in the save and after a load, for a case no file reaches |
| to undo | in `CCreateVassalCommand`, where the two are allied, add a second `CAlliance` that takes the pair, and keep the first as a pact that the save writes and a load brings back as an alliance |

## 36. An order of battle file's other country keys are reported, not applied

**Decided** 2026-11-28: "Document only." Asked after the pass over the specs listed it as a missing feature.

| | |
| --- | --- |
| the original | an order of battle file is read through the country's own save loader (`CCountry::LoadKey`), one key at a time onto the country as it stands, so any key a saved country holds - a law, a technology's levels, a capital, ministers, flags - is applied from it (`mechanics/units.md`, section 3) |
| here | the units, the three kinds of construction line, `last_election` and a block under another country's tag are read as the original's; any other key is reported - "a key that is not understood" - and left |
| a mod loses | a law, a technology or any other country key set from an order of battle file. None of the base game's, Their Finest Hour's or BlackICE's 1,173 files has one (surveyed 2026-11-28): their top-level keys are the units, the construction lines, `last_election` and the `SWE` pair block |
| why | the save loader here reads a country's block whole, filling in what is missing, which would undo the history's set-up if handed a file's few lines; applying a key at a time means splitting it into a step per key, for a case no file uses |
| to undo | split `CSaveLoader.ReadCountry` into one step per key that changes its own field alone, and hand `COrderOfBattleReader`'s other keys to those steps |

## 37. The Video tab's counters box is greyed, or the interface's scale

**Decided** 2026-11-28: "I want do add a UI scale slider to openhoi3. The 'use counters' setting could be replaces by
it since we dont support the 3d sprites anyways." And of how: "please make a mod declare it. If it doesnt get declared
simply show the old counter setting. Also please grey that setting and add a tooltip saying that it is not supported."

| | |
| --- | --- |
| the original | the Video tab's `counters_checkbox`, with `counters_label` and its text `SM_COUNTERS`, sets `mapRenderingOptions`' `alwaysCounters` at Apply (`reversing/findings/FINDINGS-settingswindow.md`); nothing scales the interface, which is one pixel of the screen to a pixel of its files |
| here | the box is greyed and cannot be pressed, with a tooltip of ours: "Unit sprites are not supported: OpenHOI3 always shows units as counters." Where a mod's interface files declare the window `openhoi_video_options` with a slider `openhoi_ui_scale_slider`, the box and its label are put away and that row stands for them: the interface's scale, 50% to 150%, in force as the slider is let go, put back by leaving without Apply and kept by Apply as `ui_scale` in `openhoi_settings.txt` (`mechanics/gameoptions.md`, section 3). `alwaysCounters` is read from `settings.txt` and written back as it was |
| a mod loses | nothing of its files: its box and label are drawn as it lays them out, greyed. The player can no longer set `alwaysCounters` in the game - which did nothing here (entry 12) |
| why | a scale for the interface was asked for, and the counters box was the row given up for it: its setting is the one this engine does not take. The slider is a mod's to declare because every element is an interface file's |
| to undo | take the greying and the tooltip off `counters_checkbox` and bind the box to `AlwaysCounters` again in `CGameOptionsWindow` and `CGameOptionsSliders`; a declared row would then need a place of its own |

## 38. The map is drawn flat: no picture is raised off the ground

**Decided** 2026-11-29, offered the choice for item 61 of the missing-feature worklist: "Leave heights out" - the map
flat everywhere, counters included, rather than lifting the raised pictures or everything.

| | |
| --- | --- |
| the original | its camera hangs straight over the map with a perspective of 0.785 radians (`mechanics/mapunits.md`, section 7), and a picture hung above the ground is drawn further from the screen's middle and larger by `height / (height - lift)`: the resource icons and the buildings' pictures raised by the building's `building_nudge` of `positions.txt` and 1 more, the air and naval modes' icons by 3, the counters lifted too, and a message's text on the map rising 6 towards the camera as it fades (`reversing/findings/FINDINGS-resourceicons.md`, section 2; `FINDINGS-airmap.md`, section 4; `FINDINGS-mapmodesrest.md`; `FINDINGS-messageshow.md`, section 5) - at the closest zoom an icon raised 3 and 20 map units from the middle about 52 pixels further out and 8% larger, at the starting zoom about 3 pixels |
| here | every picture and counter is drawn where its point is on the flat map, at its own size, whatever the camera's height; a message's map text stands where it was put while it fades and grows - it had climbed the screen before, which neither the original's straight-down camera nor a flat map does (`mechanics/messages.md`, section 6) |
| a mod loses | `building_nudge` moves nothing on screen, as a raise nobody sees: a mod that lifts a building to stand clear of another gets them overlapping as on a flat map |
| why | the map is a 2D view; the counters were already drawn flat (`mechanics/mapunits.md`, section 2), and lifting only some pictures would part a picture from a counter on its point |
| to undo | scale each picture's and counter's offset from the camera's look point, and its size, by `height / (height - lift)` in `CUnitCounters`, `CMapBuildings`' drawing and the air and naval layers, the lift as listed above |

## 39. A modifier's kind is its key: `local_unit_speed` and four more do what they say

**Decided** 2026-12-02: "in the original there are a few 'local_speed' modifiers, but they dont work. Please investigate
them, I want them to work in Openhoi3". The reading of that day found one fault behind it, which takes in four more
kinds; all are mended as one, which is the session's reading of the decision - the user's word was for the speed.
This engine has kept a modifier's values by key since modifiers were built, so nothing changed in play that day but the
strategic resource's term: the entry records a difference that was there unknown.

| | |
| --- | --- |
| the original | keeps a value a modifier block gives by its kind's **place in the engine's list** of kinds, and where a rule asks for a kind it asks by the kind's **own number**. For the first 102 kinds the two are the same; the last six were made out of order, `naval_intel_boost` twice, and for them they are not (`reversing/findings/FINDINGS-modifierslots.md`). So in a static or an event modifier, a law, a minister type or any other modifier block: **`local_unit_speed` does nothing**; **`strategic_resource_efficiency` is what the march takes for the province's local speed** and does nothing to the resource; `naval_intel_boost` is what the radar takes for its boost over land and `local_underground` for its boost at sea; `land_intel_boost` does nothing. A **building's** one modifier is kept by the kind's number, so there each of the five does what it says. Read, not watched in a running game |
| here | a kind is its key, in a modifier block as in a building: a province's `local_unit_speed` is in the march's term with the weather and in the speed tooltip's line (`mechanics/movement.md`, section 5), its `strategic_resource_efficiency` is added to its resource's efficiency (`mechanics/modifiers.md`, section 6), and the radar's two boosts are the country's `land_intel_boost` and `naval_intel_boost` (`mechanics/intelligence.md`, section 4) |
| a mod loses | whatever it leaned on of the misfiling. Known: Their Finest Hour's covert operation `sabotage_strategic_resource`, whose `covertopsmod_damage_resource` (`strategic_resource_efficiency = -0.99`) slows a land unit in the province to a hundredth for 30 days in the original and here takes 0.99 off the resource's efficiency; and `sabotage_area` and `scout_area`, whose `local_unit_speed` of -0.2 and +0.2 changes the march here and nothing there. BlackICE's `province_nuked_I` and `_II` (-0.4) slow a march here. A file that used `strategic_resource_efficiency` on purpose to slow units would stop slowing them; none of the base game's, Their Finest Hour's or BlackICE's does. No file of the three gives `land_intel_boost`, `naval_intel_boost` or `local_underground` in a modifier block. For a mod made for both engines: **a building's `local_unit_speed` slows the march in both** |
| why | the user asked for the speed modifiers to work; the fault is one misplaced entry of the original's list and no rule, and reproducing it would mean keeping every modifier's values by place, for the sake of two covert operations only a player gives |
| to undo | keep a modifier block's values under the kind the original's rule would find them by - a block's `strategic_resource_efficiency` as `local_unit_speed`, its `naval_intel_boost` as `land_intel_boost`, its `local_underground` as `naval_intel_boost`, its `local_unit_speed` and `land_intel_boost` under kinds nothing asks for - where the block is read, leaving a building's as it is and the names a tooltip lists them by the file's; a fix of the enhanced mode would then put them right (`enhanced.md`, *Existing departures that could become switches*) |

## 40. The Wiki: the engine words its pages

**Proposed** 2026-12-02 by this fork, for an in-game encyclopedia of the playthrough (`mechanics/wiki.md`); the
decision is the project's.

| | |
| --- | --- |
| the original | has no such pages; and this project's rule is that the engine words nothing - a control of its own is declared by a mod's interface files, its words the mod's localisation |
| here | The Wiki's phrases are the engine's: each an `WIKI_...` localisation key with an English default in `CWikiWords`, which a mod or a translation overrides by giving the key; the game's own keys are used where it has them (`BATTLE_OF`, `BOMBING_OF`, `WEATHER_*`, `<TAG>_ADJ`, a decision's `_title`) |
| a mod loses | nothing; it may override any phrase. A language whose word order a phrase's pieces do not fit reads stiffly: the sentences are built from parts |
| why | the pages are the engine's, from its own record, in every game that keeps it, not a mod's page; without defaults a game with no mod shows keys |
| to undo | drop the English defaults in `CWikiWords.Text` (answer the key), and ship the phrases as a mod's `localisation/openhoi/` file |

## 41. The Wiki: a button the engine adds to the top bar

**Proposed** 2026-12-02 by this fork (`mechanics/wiki.md`, section 5); the decision is the project's.

| | |
| --- | --- |
| the original | its top bar holds what its `topbar` window declares |
| here | a mod's `topbarbutton_openhoiwiki` in that window is bound as the bar's other buttons are; where none is declared, the engine adds its own in the screen's top right corner (10 from the right, 8 from the top): in the look and size of the game's alert icons - the small square buttons under the top bar (`alerts.md`) - a frame of `GFX_alerticons` with its picture taken away, and a serif W (EB Garamond, already shipped) in the colour of the alerts' pictures (`CTopBar.AddWikiButton`, `CTopBar.DressWikiButton`, `CWikiButtonFace`; at first an olive square with an amber edge, in the look of the engine's own windows, which it still is where the strip cannot be read) |
| a mod loses | nothing: declaring the button takes the place of the engine's |
| why | the encyclopedia is to be found in any enhanced game, with or without a mod's interface files |
| to undo | return from `AddWikiButton` where no button is declared; an Alt and a click still opens it (entry 44) - F9 did as well at first (entry 42) |

## ~~42. The Wiki on F9~~

**Reversed 2026-12-03** by this fork, as nobody needs the key any more: the top bar's button
(entry 41) shows and hides the Wiki, and an Alt and a click (entry 44) opens the page of what is clicked, which Shift+F9
did only for what was selected. Neither key does anything now; F9 is left free, as in the original
(`mechanics/wiki.md`, section 1). What follows is kept as it was proposed, for the record.

**Proposed** 2026-12-02 by this fork; the decision is the project's.

| | |
| --- | --- |
| the original | leaves F9 free (its screens take F1 to F8; this engine's pictures F11 and F12) |
| here | F9 shows and hides the Wiki (`CWikiWindow.ToggleKey`), and Shift+F9 opens the page of what is selected on the map; checked after the mod window's key and before the game's own |
| a mod loses | nothing |
| to undo | another key in `CWikiWindow.ToggleKey`, or a setting as the mod window's key is |

## 43. The Wiki in a game enhanced by its save

**Proposed** 2026-12-02 by this fork; the decision is the project's.

| | |
| --- | --- |
| the original | - |
| here | the encyclopedia is made wherever the game being played is an enhanced one - by its folders, or by the save it was loaded from, whose rules it carries (`savegame.md`, `openhoi_rules`) - for a country played and for a game watched; the mod window is made only for a game enhanced by its folders and played. Only where the lobby's rule to collect statistics is on: with it off there is no record and no Wiki, no button (a mod's declared one put away) and no Alt and a click (entry 44), as in a faithful game (`mechanics/wiki.md`, section 1) |
| a mod loses | nothing |
| why | a save played enhanced keeps its record wherever it is loaded; its pages should be readable there |
| to undo | make the window under `_enhancedGame` in `CSession.MakeWiki`, as the mod window is |

## 44. The Wiki on Alt and a click

**Proposed** 2026-12-02 by this fork (`mechanics/wiki.md`, section 1); the decision is the project's.

| | |
| --- | --- |
| the original | an Alt held changes no click: a click on the map, a row, a portrait or a flag does what it does without it. Its keyboard handler reads two keys for Alt that it never sets, so a drag box ignores Alt (`mechanics/selection.md`, section 9); its only other Alt is in tooltips - the wheel scrolling a long one, an event's or a decision's lists shown whole while it is held - which no click asks |
| here | in a game with the Wiki - an enhanced one, entry 43 - an Alt and a left click opens the Wiki at what is clicked, and does nothing else: nothing selected, ordered or pressed, the map given nothing. What each place opens is listed in `mechanics/wiki.md`, section 1. Where a unit or a building is being placed, or on an element that marks no page, the Alt and click is the click it was; a drag box with Alt is a drag box. A faithful game takes nothing: there, as before, Alt does nothing to a click |
| a mod loses | nothing a file says. A player who clicks with Alt held out of habit, in an enhanced game, opens a page instead of selecting |
| why | a page of the encyclopedia is wanted of what is in front of the player, and Alt was free on every click; Shift+F9 opened only what was selected, and has been taken away (entry 42, reversed) |
| to undo | leave `CMapView.WikiClicked` unset and have `CSession.WikiClick` take nothing; the screens' marks are then never asked |

## 45. In the air mode a click on the large air base wins over a counter on it

**Decided** 2026-12-02, asked of the loose end left when the small pictures were taken off the air and the naval modes:
"The air base icon should win". Numbered 45, as 40 to 44 are taken by the Wiki's entries on its branch.

| | |
| --- | --- |
| the original | asks the two large pictures of the air and the naval modes first, but scores them as it scores any picture under the pointer, so a counter under the pointer beats the large air base and takes the click (`reversing/findings/FINDINGS-seaair.md`, section 6) |
| here | in the air mode the large air base is asked before any counter and wins: a click on it picks the next of the player's air units based there, whatever stands over it (`mechanics/airmap.md`, section 5). The naval mode's large port is asked after the counters, as the reading has it |
| a mod loses | nothing a file says: which of the two takes a click is the engine's alone |
| why | in the air mode the air base is what the player is there to pick, and a land unit's counter standing on it would otherwise hide every air unit based there |
| to undo | ask the air mode's large air base (`CAirMapLayer.AirBaseAt`) after the counters in `CMapView`'s click, as the naval mode's large port is |

## 46. A headquarters may go aboard a fleet

**Decided** 2026-12-03 by the user, in both the normal and the enhanced game, asked beside the `load_oob` landing's fix:
"In the original you cant put Corps, etc on the ships" - and, offered the choice, "Allow HQs everywhere". Made exact the
same day: "The original doesnt outright refuse, but the higher oob units simply end up on the sea province instead of
being transported."

| | |
| --- | --- |
| the original | never carries a headquarters - a corps, an army or above - in the user's play: it is not refused, but sent into a sea it ends up standing in the sea province instead of aboard the fleet there, stranded. *Not established* where that is decided: the fact base's reading of the boarding test and of the load order's execution lets any land unit pass, a headquarters included (`reversing/findings/FINDINGS-transport.md`, section A.1), so the step that leaves it unboarded is one not read - the march into a sea, or the putting aboard itself |
| here | a headquarters boards as a division does, by the load order, by marching into a sea where a fleet may take it, or written aboard in a save or a file an event loads, and only it boards - the units under it stay where they are (`mechanics/transport.md`, section 1) |
| a mod loses | nothing a file says: who may board is the engine's |
| why | the user's choice; a headquarters shipped beside its divisions keeps them in its reach, and BlackICE's Weserübung file already writes its corps aboard |
| to undo | let a headquarters marching into a sea enter it unboarded, and take none aboard by the load order, once the original's step is read - which strands it there as the original does, and in an enhanced game the fix `stranded_at_sea` then takes it out the next day |

## 47. A mod that declares the character set GB2312 is drawn as Chinese

**Decided** 2026-12-05 by the user, in both the normal and the enhanced game, on the project's issue 8 - a player's
Chinese translation of BlackICE 12 shown as pairs of accented letters - and narrowed by him the same day to the
drawing alone: "we are only saving the bytes exactly as is, then we apply the font to the bytes".

| | |
| --- | --- |
| the original | draws a byte a character from a table of 256 glyphs, whatever a file's `charset` says; a Chinese translation shows as two Latin letters for each character, and is played on a patched executable, which was not read |
| here | a game one of whose `font = { }` entries says `charset = "GB2312"` is **drawn** as Chinese: where a text is drawn, two bytes that are a GBK pair are the one Chinese character - the game's own escapes kept, a Western text left as it is - in a Chinese typeface behind every font, broken into lines between any two characters, and laid along the map as names (`mechanics/interface.md`, section 6, *Text of another character set*; `mapnames.md`, section 2) - and, on issue 10, in the Dear ImGui windows too: the Wiki, a mod's pages and the AI debugger. **The game itself is the original's**: its tables' texts, its units' names, its saves, what its scripts are handed and what goes between machines are the bytes they always were (`localisation.md`, section 4; `savegame.md`, section 28) |
| a mod loses | a mod that writes `charset = "GB2312"` on a font entry and means its tables' high bytes as Windows-1252 letters: a text with two high bytes side by side - "créée" - is drawn as Chinese. None is known; the base game and BlackICE write `"ANSI"` |
| why | the user's choice; without it a whole community's translations cannot be read here, and the mod's own files say what they are |
| to undo | have `CCharset.Of` answer Western always: every text is then drawn a byte a character as before, and nothing asks for the Chinese typeface |

## ~~48. A save that holds a character with no byte is written as UTF-8~~

~~**Decided** 2026-12-05 by the user with entry 47: a save whose text held a character above 0xFF was written whole
as UTF-8 behind UTF-8's three-byte mark and read back by the mark, which the original cannot read.~~ **Reversed the
same day by the user, before it left its branch.** It followed from making a table's texts their characters as they
were read; with the game holding bytes and only the drawing reading them (entry 47), a save is written and read as
it always was and there is nothing to depart in (`mechanics/savegame.md`, section 28).

## 49. A save may be written compressed, which the original cannot open

**Built** 2026-12-09, after the saves a long BlackICE game writes: its 1960 save holds 331 MB of text. Built on by
default in any game, on its branch's own choice; **decided by the user on 2026-12-11, before it landed: on by default
in an enhanced game alone.** A normal game writes into the original's own `save games` folder, where a file has to be
one the original opens; an enhanced game's saves have a folder of their own and hold keys the original does not know
already. The player's own choice holds in either game.

| | |
| --- | --- |
| the original | writes a save as its text, Windows-1252, and reads nothing else: a file that is not that text does not load |
| here | where the player's `compress_saves` is on, a save, an autosave and the extra autosaves are written as a zip archive holding one entry, the save's text byte for byte, deflated; the extension stays `.hoi3`. **With no word of the player's - no `openhoi_settings.txt`, or one without the key - an enhanced game compresses and a normal game writes the text**, as the original does. BlackICE's 1960 save is 168 MB so, 49% of the text, and the base game's 1942 save 31%. **Every reader here takes both**: a file beginning with a zip's `PK 03 04` is read through its entry, any other as text, so the original's saves load as ever (`mechanics/savegame.md`, section 30). What goes between machines and a recording's start stay the text |
| a mod loses | nothing a file says. **A normal game's player loses nothing unasked**: the saves are the text unless the player's file says `compress_saves = yes`. **An enhanced game's player has saves the original cannot open** - as an enhanced save is anyway, by its keys. Unticking the box - the Game tab's `openhoi_compress_saves_checkbox` where a mod declares it, or `compress_saves = no` in `openhoi_settings.txt` - has every save written after it the plain text. A save already written compressed is turned back by opening it as a zip and taking out its one entry, or by loading it here and saving again |
| why | a long game's saves are a third of a gigabyte each, three autosaves and the player's own beside them; compressed they take half the room, for some 3 seconds more of writing on the largest, a sixth of its time, and 0.15 on a base game's |
| to undo | have `CEnhancedSettings.Compresses` answer no where nothing is chosen, so a player asks for compression in any game; or take the setting out and have `CSaveFiles.Write` always write the text - the readers may keep taking both |

## 50. A unit a `load_oob` file holds waiting to be placed takes a number after the game's last

**Built** 2026-11-19 with the reading, as a spec's *Ours*, and written down here on 2026-12-10. That day's branch
also gave each block of a file numbers of its own, in both games, after BlackICE's games: twenty air groups loaded by
one file shared one number, so that a command naming one found another, and the playthrough record told the twenty
as one unit, four rows in ten of a long game's. **That half was made an enhanced game's fix, `oob_block_numbers`, on
the user's word on 2026-12-11, before it landed** (`enhanced.md`, *What is built*): it changes what a normal game
holds, and in the original the copies share a number too.

| | |
| --- | --- |
| the original | keeps a `unit_deployment`'s `{ id type }` pairs as the file writes them [exe, `CCountry::LoadKey`]: a pair may be a live unit's own, and where a file writes one block over and over - BlackICE's seven `AI_CAG_buildup` files twenty times each, four of Spain's six or eight - every copy has the same pairs (`mechanics/units.md`, "A file of units as a game runs") |
| here | every pair takes the next number after the game's last, in the order the reader meets it, the same pair the same number through the whole file (`CSaveIds.After`) - so no pair is a live unit's, and the copies of a block written over and over share the first's numbers, as in the original they share the file's. An enhanced game's fix `oob_block_numbers` gives each block numbers of its own (`CSaveIds.NextBlock`) |
| a mod loses | nothing a file says: a unit's number is not the content's, and no file names a unit by a pair it wrote in another block |
| why | here a unit's number is what a command, a save's references, the playthrough record and the Wiki know it by, and a pair kept as written could be a unit's already in the game |
| to undo | keep the file's pairs, as the original does - which would need every lookup of a unit by its number to allow for two |

## 51. An edit box selects, steps and erases by word, and takes the clipboard

**Built** 2026-12-12, asked for by the user that day: "selecting multiple characters, ctrl + delete deletes the next
word, shift + arrow key selects". In every game, as the clipboard of 2026-11-20 already was (written down here with
it): it is how keys reach a box, and changes nothing the game holds.

| | |
| --- | --- |
| the original | a box takes Backspace, Delete, Home, End and Left and Right with neither Ctrl nor Shift; it has no selection and no clipboard, a click leaves its caret where it was, and with Ctrl held no character reaches it - Shift with an arrow, Ctrl with an arrow and Ctrl with a letter go on to whatever else takes keys (`mechanics/interface.md`, section 8) |
| here | Shift with Left, Right, Home or End selects as the caret moves, Ctrl makes Left and Right a word's step, Ctrl and Backspace erases the word before the caret and Ctrl and Delete the word after it with its spaces; a click puts the caret where it lands, with Shift held selecting to there, a drag selects and a double click selects a word; Ctrl and A selects the whole text, Ctrl and C copies what is selected (or the whole text where nothing is), Ctrl and X the same and erases it, Ctrl and V pastes over what is selected; a character typed replaces what is selected and Backspace and Delete erase it. **Kept**: Shift and Delete still goes on, and the original's quirks stand - the `'` and `%` steps, Backspace at the very start, End by the length the last edit stored |
| a mod loses | a button whose `shortcut` is `LEFT` or `RIGHT` is no longer pressed by that arrow with Ctrl or Shift held while a shown box has the keyboard - in the base game and BlackICE the ledger's page arrows, in a window that has no box. `DEL` is as before: Ctrl and Delete was the box's in the original too, as a plain Delete, and Shift and Delete still goes on, to the battle plan window's delete button among others |
| why | a name, an address or a search is otherwise edited a character at a time |
| to undo | `CEditText.Key` taking Left and Right with neither modifier alone and Delete without Ctrl, `Type` refusing Backspace with Ctrl, and `CGuiTextBox` placing no caret on a click and taking only the clipboard's three |

## 52. A save that could not be made or written is told to the player

**Built** 2026-12-13 on its branch's own choice, in the review of the work that makes a save beside the frames
(`mechanics/savegame.md`, section 11): a save failed there was only logged, and the player, the notice gone, had no
way to know. In every game: it changes nothing the game holds. Not raised for a decision before it was built; put to
the user at the pull request's review that day as his to accept or refuse, and not refused - "Please fix the issues",
of which this entry's missing word of who chose was one.

| | |
| --- | --- |
| the original | logs `Failed to write save file` and shows nothing; the menu closes as after a save made |
| here | the same line logged, and shown in the original's one-button dialog `DefaultInfoDialog` - as the battle plans' window tells a plan not saved - its title the original's `SM_ALERT`, its text the log line, the first line of it alone where a fault of this program's adds the rest; a second failure while it stands is added under the first. A name the menu's save refuses is told the same way (`CSession.TellSavesFailed`) |
| a mod loses | nothing: the dialog and its title are the original's, and a mod that restyles `DefaultInfoDialog` restyles this too. The text is the original's log line, not a key a mod words |
| why | a save written on a thread of its own fails after the menu has closed, and an autosave with no window at all; a full disk or a folder with no right to write would otherwise lose the player a game they believe saved |
| to undo | `CSession.SayWrittenSaves` calling `CDiagnostics.Warn` alone, as before |

## 53. The minimap's frame is wrapped round the picture and cut at its edges

**Built** 2026-12-18, the user's choice that day, given the three ways to mend the frame they saw running far past
the minimap: cut at the picture's edges. Wrapped round it east and west the same day, on their word: "so it doesnt only
show half of what you are actually looking at". In every game: it is how the camera's view is drawn, and changes
nothing the game holds.

| | |
| --- | --- |
| the original | the frame is worked out from the camera and drawn as it comes out, never clipped to the picture nor wrapped round it; near an edge of the map it runs off the picture, by up to about 38 pixels at the camera's highest, 1000 (`mechanics/minimap.md`, section 2) |
| here | the frame is worked out as the original's, drawn again a picture's width east and west, and each side is cut where it leaves the picture: what runs off one edge comes in at the other, as the map goes on, while north and south it is only cut. A side wholly off the picture is not drawn, and nothing is drawn along the picture's edge where the frame was cut |
| a mod loses | nothing: the frame's size and place are the original's arithmetic, on the picture the mod's `minimap_pic` declares |
| why | the camera here goes on past 1000 until the whole map is on screen (`mechanics/mapunits.md`, section 7), and the frame, which grows with the height, then stood several times the picture's size across the minimap's buttons and the map; cut but not wrapped, it showed near the seam only the half of the view on one side of it |
| to undo | `CMinimapView.UpdateFrame` drawing `CMinimapFrame.Corners` as a closed line, without `Clip` |

## 54. A full screen keeps the screen's mode and draws the map at the settings' size

**Decided** 2026-12-20, the user's choice of three after a player reported that the resolution written in
`settings.txt` was not followed: "Render at it, stretch up", over changing the display's mode through the system and
over a size for a window alone. In every game.

| | |
| --- | --- |
| the original | makes its Direct3D 9 device at `graphics` `size` and `refreshRate`: with `fullScreen` the screen is switched to that mode, without it a window is made that size (`reversing/findings/FINDINGS-settingswindow.md`) |
| here | a window is made that size, as the original's. In either full screen - Fullscreen or Borderless Window (entry 33) - the screen keeps its own mode and rate, which the engine cannot change: the map is drawn at the settings' height and stretched to the screen's, and the interface drawn at the screen's own pixels on its canvas 1080 high (entry 2). The rate is not applied in any mode (`mechanics/gameoptions.md`, section 3, *The resolution*) |
| a mod loses | nothing: no file of a mod's sets the resolution |
| why | a game cannot change the screen's mode on Linux, nor on Windows without a call of the system's that leaves the desktop switched where the game dies; a lower size still buys the frame rate a player sets it for, and a higher one draws the map finer. The interface cannot be drawn at another size than the window without giving up the canvas of entry 2, and its own scale is the player's on the Video tab (entry 37) |
| to undo | change the screen's mode in `CGameOptionsWindow.StartWindow` for a full screen - `ChangeDisplaySettingsEx` with `CDS_FULLSCREEN` on Windows, which the system puts back when the program ends - and leave `ApplyMapScale` at 1 |

## 55. The message log's category boxes are kept between games

**Decided** 2026-12-20, the user's choice of three after players reported that the state of the log did not survive
leaving the game: "Every game", over an enhanced game alone and over the original's way. Asked with it whether a
closed log should be remembered: "No, as the original" - the log is open as a game is entered, there as here.

| | |
| --- | --- |
| the original | sets the log's six category boxes, as a game is entered, from the six numbers of `categories` in `settings.txt` - 1 shown, 0 hidden and ticked - and **never writes the boxes back**: the file is written as a game is left with the numbers it was read with, so a filter changed in play lasts until the game is left (`reversing/findings/FINDINGS-settingswindow.md`, section C.8) |
| here | the boxes are set from the key the same way, and a box that changes a number puts the six into the player's settings, written as the game is left. In every game |
| a mod loses | nothing: no file of a mod's holds the key. A player who plays the original too finds the filter last set here in force there, the original reading the same key |
| why | a filter is set once for a playthrough, and setting it again at every start reads as a fault. The original keeps the outliner's switches in the same file the same way |
| to undo | drop the `CategoriesChanged` handler in `CSession`: the key is then read and never changed |

`docs/mechanics/messages.md`, section 5.1.

## 56. Six noughts in `categories` are every category shown, and so is no key

**Decided** 2026-12-20, the user's choice of three, with entry 55: "All shown", over telling the first release's files
apart from a player's own and over the original's meaning.

| | |
| --- | --- |
| the original | reads `categories` over six noughts of its constructor's, and 0 is a category hidden: six noughts, or a file with no key, are a log that shows nothing, every box ticked. No player of it meets that, the `settings.txt` shipped beside the executable - which it reads where the player has none - saying six ones |
| here | six noughts, however they come about - written, or left by a list that is short or empty - are six ones; and a player with no file or no key has six ones, the install's own file not being read (entry 13) |
| a mod loses | nothing. A player who hides all six categories finds all six shown at the next start; five hidden are kept |
| why | the first release wrote six noughts into every settings file it made, taking the constructor's default for a key it did not apply - so applying the key as the original does would have emptied the log of everyone who played that release |
| to undo | take the test for six noughts out of `CMessageLogFilter`'s constructor |

`docs/mechanics/messages.md`, section 5.1.

## 57. A locked slider keeps its amount when the IC or the leadership changes, its screen open or not

**Decided** 2026-12-21, the user's choice of three after the user found locked leadership sliders taking a share of new
leadership: "Lock keeps its amount" - always, open or closed, the free sliders taking the change in equal parts - over
the free ones taking it in proportion and over leaving a change of the total to the shares. In every game.

| | |
| --- | --- |
| the original | holds shares, and nothing in the game reads a lock. **While the production or technology screen is open**, a change of the total gives each slider the new maximum and keeps its amount, and the sliders neither locked nor in the player's hand take the difference in equal parts, which the screen sends as new shares - so a locked slider keeps its amount. **While it is closed**, every category keeps its share, a locked one too, and the next opening starts the sliders from the shares (`reversing/findings/FINDINGS-countryviews.md`, section 6.4) |
| here | the open screen's rule throughout, the screen opened yet or not: the sliders and their locks stand from the game being entered, and a change of the total is followed and sent as the open screen's is. Not while the AI holds the sliders, nor in a game played back, nor - for production - while the slider automation stands above Manual Control, the screen open or not: the script's shares of that day stand, where the original's open screen most likely sends its own over them (from the rule of its open screen, not seen), and lend-lease over its limit is not put down to it meanwhile. Two cases of ours: a loss larger than the free sliders hold is taken from the locked ones in equal parts, where the original's open screen leaves its sliders above the total and cuts the shares it sends; and with every slider locked the change is left to the shares, as the original's open screen leaves it (`mechanics/sliders.md`, section 3) |
| a mod loses | nothing: no file of a mod's sets how a slider follows the total. A save holds shares as the original's does |
| why | the user's: a lock reads as "keep this much", and one that holds only while a screen stands open does not do that |
| to undo | drop `Unseen` from `CProductionView` and `CTechnologyView`: the open screens then keep the original's rule and the closed ones leave the change to the shares |

## 58. A technology's unit figures stand under their type, and a cut line keeps its indent

**Decided** 2026-12-21, the user's request after the indentation of conditions (entry 10): in BlackICE, whose
technologies change nearly every unit type, "without indents you can barely see when the next unit type begins".

| | |
| --- | --- |
| the original | writes each unit type a technology changes as its short name, `: ` and its figures folded into one line with commas; a tooltip and the technology panel's rows cut a line too wide and start what is cut at the left edge, whatever spaces the line began with |
| here | the short name and `:` on a line of their own, every line of figures under it three spaces in; and a tooltip and the panel's rows start what they cut from a line with the spaces the line began with - kept only where they leave half the width, and given up for a word too wide for what they leave. So an indented condition or effect that runs over two lines stays indented too |
| the difference today | the spaces before a line, and a line more for each unit type; the words, figures and order are the original's. A ship's list of levels in the designer, naming one type, is as before |
| a mod loses | nothing of its files. A text of a mod's that is laid out in a tooltip with leading spaces and runs over a line sees its continuation indented |
| why | a technology that changes many types reads as one block of figures in the original, and a nested condition cut for its width loses its place in the tree |
| to undo | take `keepIndent` out of the two calls of `CTextLayoutLineBreak.Break` - `CTooltipBox` and `CTechDetailsRows` - and write the figures after `name: ` again in `CTechnologyEffectsText.For` |

`docs/mechanics/technologyscreen.md`, section 9; `docs/mechanics/tooltips.md`, section 3.

## 59. A ship taken to be upgraded is not listed among the sunk ships

**Decided** 2026-12-24, by the user, asked whether the original's listing should be built: left as it is here.

| | |
| --- | --- |
| the original | disposes of a ship taken to be upgraded by the routine every ship that leaves the game goes through, which also puts it on the list of sunk ships (`reversing/findings/FINDINGS-savedbattle.md`; `reversing/findings/FINDINGS-upgrades.md`, section 2) |
| here | the ship is not put on the list; its air groups are let go to the nearest air base, as the original lets them go |
| a mod loses | nothing |
| why | the ship was not sunk, and comes back from the yard |
| to undo | add the ship to the list where `CUpgradeRegimentCommand` takes it from its fleet |

`docs/mechanics/upgrades.md`, *Not settled*.

## 60. In a game between machines each player hands over his own country's areas

2026-12-27, made on players' reports of their production being switched to the AI, and confirmed by the user.

| | |
| --- | --- |
| the original | asks the local player's record of every human's country, so on each machine another human's country goes by that machine's own player's choices |
| here | each player's country goes by its own player's record; the lobby's five areas are the host's country's |
| the difference today | none in a game of one |
| a mod loses | nothing. A save of a game between machines may hold a line `openhoi_automation` in a country's block, in a faithful game too, where a player other than the host has handed something over |
| why | the AI runs on the host alone, so the original's rule made one player's press everybody's |
| to undo | have `CGameState.AutomationOf` answer `Automation` for every country |

`docs/multiplayer.md`, section 16.

## 61. The battle plans' icon tool shows the icon before it is placed

**Decided** 2026-12-30, the user's request: "when placing an icon, it would show a preview of the icon so you can place
it more accurately". In every game.

| | |
| --- | --- |
| the original | shows an icon from the press on, following the mouse until the button is let go; before the press nothing says how large it is or how it is turned |
| here | with the icon tool up, the icon a press would place stands under the mouse, in the chosen kind, colour and turn, as a text sign does in both. It is drawn only: the plan, the save and what is sent to other machines are as they were |
| a mod loses | nothing |
| why | an icon could be set down only by eye, and put right only by erasing it |
| to undo | take `CPlanEditor.IconPreview` out of `CBattlePlanWindow.DrawOnMap` |

`docs/mechanics/battleplans.md`, section 9.

## 62. Tab completes a word in the console

**Decided** 2027-01-02 by the user: "Tab in every game". Like the edit box's selection and clipboard (entry 51) it is how
keys reach a box, and changes nothing the game holds.

| | |
| --- | --- |
| the original | its console completes nothing: Tab is a character its edit box refuses, and goes on to whatever else takes keys |
| here | Tab fills in the word before the caret as far as it is clear, and lists what fits where that is no further: the commands and their aliases, countries' tags, rebel types and the other fixed words (`mechanics/console.md`, section 1) |
| a mod loses | a button whose `shortcut` is Tab is not pressed by it while the console's line has the keyboard |
| why | commands and tags are otherwise typed out whole, and looked up in `help` first |
| to undo | `CConsoleView._Input` taking no Tab, and `CConsoleCompleter` with it |

## Stricter, with the same meaning

Not departures - a file means what it meant - but a mod's author will see them, so they
are listed.

- **A mod named that is not there is said**, and a `.mod` file's key the original does not read - the old `extend` and
  `replace` among them - is reported. The original plays without the mod, and drops the key, in silence; so does this
  (`docs/mechanics/mods.md`, sections 1 and 3).
- **A key nothing recognises is reported.** The original drops it without a word; this
  reads the rest of the file the same way and says which key it did not know. So far in
  the interface files (`docs/mechanics/interface.md`, section 2), in unit types, historical
  models and orders of battle (`docs/mechanics/units.md`), in events and decisions
  (`docs/mechanics/script.md`), and wherever a loader knows the whole of what a block may hold.
- **A modifier block's keys are the original's closed list** - its 107 engine keys, the 32 mission efficiencies under
  each order's own key and a `suseptibility_<tag>` for each faction, 142 in Their Finest Hour - and a key outside it is
  reported and dropped wherever a modifier is read: laws, ministers, policies, static, event and triggered modifiers,
  strategic resources, governments, factions and buildings. The original logs it, or for a building drops it in
  silence (`docs/mechanics/modifiers.md`, section 2). The base game, Their Finest Hour and BlackICE
  use none.
- **A theory or a practical named in a technology's `allow`** is reported and left out, as the original leaves it out
  silently: it is no condition there (`docs/mechanics/research.md`, section 5). Neither Their Finest
  Hour nor BlackICE writes one.
- **An order of battle's `leader` naming no declared leader** is reported and passed over, where the original passes
  over it in silence (`docs/mechanics/leaders.md`, section 5).
- **A brigade of a type nobody declares is left out**, and said to be. The original keeps
  it with no type, which nothing can then use. It is still given its number, so the units
  after it are numbered as the original numbers them.
- **A texture named with the wrong extension is found**, as it is in the original, and a
  path with a backslash that should have been doubled still names the file it names
  there. Neither is reported.

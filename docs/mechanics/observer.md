# An observer game: a game nobody plays and somebody watches

*Ours*: the original has no such game. The AI runs every country, and the person at the screen looks on and orders
nothing. It is the client's form of the savegame tool's headless game, set up by the same file of the mod's
(`headless.md`, section 6), and like it one country is played by the AI **in a person's place**, so that a mod which sets
itself up by a person's decision is set up.

The button and the window are the mod's to declare, in `interface/openhoi/`; a mod that declares neither has no observer
game but the switch's (section 6).

## 1. The lobby's button

`openhoi_lobby_observer` with the button `observe` `[gui]`, whose texts are `OPENHOI_OBSERVE`, `OPENHOI_OBSERVE_TIP` and,
with a save loaded, `OPENHOI_OBSERVE_SAVE_TIP` `[mod: localisation/openhoi/]`. It asks for no country.

- **It needs something to begin from** - a bookmark chosen, or a save loaded - and is greyed without, its tooltip saying
  what Play's says (`CLobbyText.WhyNotStart`).
- **A bookmark**: a new game at that date, after the set-up window (section 2).
- **A save**: that game goes on at once, with no window: its set-up was done when it was new. Whoever played it leaves his
  country to the AI, the areas he had handed over with it.
- **The Options panel holds**: the difficulty, the game mode and the rules of the lobby's are the game's.
- **Not between machines**: the button is not shown.

## 2. The set-up

Read from the mod's `common/openhoi_headless.txt`, the file a headless game is set up by, with two keys only an observer
game has a use for:

    watch = GER                        # the country looked through at first
    choices = { 50163 50165 50166 }    # the events whose answers are asked for before the game, in this order

- **The window** `openhoi_observer_setup` `[gui]`: a list `list` with a row `openhoi_observer_setup_entry` for each event of
  `choices` - its title in `event`, the option chosen in `option`, `previous` and `next` going round the options, the
  event's description as the tooltip of both texts - and the buttons `start`, `back` and `reset`, worded by
  `OPENHOI_OBSERVER_START`, `OPENHOI_OBSERVER_BACK`, `OPENHOI_OBSERVER_RESET` and `OPENHOI_OBSERVER_RESET_TIP`. The titles, options and
  descriptions are the events' own.
- **What a row shows at first**: the option chosen for the last observer game, else the file's answer, else the event's
  first option. Reset goes back to the file's.
- **What is remembered** is only what was chosen otherwise than the mod's file has it (`observer_choices` in
  `openhoi_settings.txt`; `gameoptions.md`, section 5), so that a row left alone follows the mod when it changes. An option that
  is gone from the mod is passed over.
- **An event of `answers` that is not in `choices`** is answered as the file says and not shown.
- **No window**: with no `choices`, with no `player` in the file - nobody is there to answer - or with either window
  undeclared, the game starts at once on the file's answers.
- The window closes by itself when the lobby behind it is turned to a save or to nothing.

**The start** is a headless game's step for step (`CObserverStart`, `CObserverGame.Begin`): the game made with nobody played
and the stand-in in a person's place with its answers, the two days before the first hour, entering, and then the
file's `decisions` taken, each run to its end. The stand-in answers its events, all through the game, with the options
chosen.

## 3. Watching

- **Nothing is ordered from outside**: `CGameState.Observed` closes `CSimulation.Post`, the one way in for a screen, a switch
  or a tool, as a playback closes it.
- **The country looked through** is `watch`'s, where it has land and a capital, and else the one with the most industry. The
  map opens on its capital, and its top bar and screens are shown. **Who is looked through changes nothing in the
  game**: the same game looked at through Germany and through the Soviet Union has the same hash each midnight
  (`savecheck.md`, `headless`, *An observer game*).
- **The end** (`endgame.md`, section 2): the victory conditions and the end date raise the dialog and stop the clock as in a
  game played. It is titled *Victory!* whoever has won, and the end screen words its result and picks its music as the winner's, a
  watcher having no side. **The country looked through losing its last province ends nothing.**

- **A plain click on a province looks through the country that holds it**: its controller, or its owner where rebels do
  (`CObserverGame.LookedThroughAt`). The sea, land that is nobody's, a unit's counter, a battle's marker, a drag and a click with
  Shift change nothing.
  - *What changes*: the top bar and every screen, the outliner, the province view, the message log - begun anew - the map
    modes about one country, and the country the Wiki's and the mod's pages are about.
  - *What stays*: the map with its view, its mode and the province selected, the clock and its speed, the count to the next
    autosave, the battle plans, the Wiki and the mod's window with the page they show, the console and its lines, and a dialog
    waiting for an answer.
  - In the convoy map mode a click on a convoy shows it, and one beside every convoy looks through the province's holder
    (`ownconvoys.md`, section 7).
  - A country screen closes the map to the pointer, as in the original: it is shut before another country is clicked.
  - *How*: the interface alone is made again (`CSession.LookThroughNext`), in about a tenth of a second (`performance.md`, section 48),
    with no loading screen - where the replay bar's change of country makes the whole session again (`replay.md`, section 16).
    The session stays, so a `--click=` script goes on in the new country.

- **Recorded** by the lobby's rule *Record a replay*, as a game played is, and watched again from its saves without fog of war and
  with the same click on a province (`replay.md`, section 19).

## 4. No fog of war

A game watched hides nothing, whichever country is looked through. **It is a matter of what is shown alone** (`CShownIntel`):
what each country knows of each province stays in the game as `intelligence.md` has it, because the AI picks its air targets,
finds fleets and chooses its ways by it, and the original's `debug fow`, which raises what is known, would change the game.

- **The map** is drawn unfogged, every unit with its type, name and figures, every building; the map modes and their
  tooltips give every province's figures, a mod's own map modes among them.
- **Every land battle has its marker**, coloured from the attacker's side where the country looked through has no part.
- **The province view** and its tooltips show everything of a province.
- **The espionage screen** shows other countries' true figures, as the original's `debug spy` does, and beyond it the whole of
  their research and production, of which spies see a part.
- **The Wiki** shows every page as of today, whatever the lobby's Wiki rule says (`wiki.md`, section 10).
- **The intel map mode, the province view's intelligence figure and the line of a map tooltip that names it** still say what the
  country looked through does know: that is what they are for.

The debug menu has no fog of war switch in a game watched.

## 5. Saved and loaded

An enhanced game's save says that it was watched, with who stands in and the answers chosen:

    openhoi_observer={ standin="BOL" answers={ 50163="Normal Soviets" } }

(`CSaveObserver`; `savegame.md`, section 35.) **Watched again**, by the lobby's button, it keeps both, whatever the mod's file says by
then. **Played** by a country chosen in the lobby, the game is no longer watched and has no stand-in: the set-up it did
stays done. A save of a game somebody played, watched, is given the file's stand-in and answers, and takes none of its
decisions. A faithful game's save is the original's and holds none of it, so it opens as a game nobody has chosen yet.

A game loaded goes another way than the one played on, as every load does (`savegame.md`, section 20).

## 6. The switch

`--observe=TAG` starts an observer game without the lobby, looked at through that country, on the file's answers; with
`--load=FILE` it goes on with that save so, and `--date=` and `--seed=` hold for a new one. A save that was watched goes on so without
the switch too, unless `--country=` names who plays it.

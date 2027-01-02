# The Strategic Effects window

`modifier_window` of `interface/modifier_interface.gui`, headed `MODIFIERS_ACHIEVMENTS` - "Strategic Effects": every
triggered modifier the player's country might have, those it has drawn plain and the others greyed, each with how
many of its conditions are met. Read out of the original
(`reversing/findings/FINDINGS-countrymodifier.md`, section 3; the tally's rules
`reversing/findings/FINDINGS-triggereval.md`, sections 10 to 12). What a triggered modifier is and when a country
has one is `modifiers.md`, section 5. `confirmed` unless marked.

**P** is the player's country.

## 1. Opening it

- **`menubar_modifiers_button`**, by the minimap in `menubar`, opens it where it is shut and shuts it where it is
  open. Its tooltip is `STRATEGIC_EFFECT_BUTTON_TOOLTIP`, one line.
- Opening it fills it at once (section 2). It also shuts the window `menubar_goals_button` opens, and that button
  shuts this one: the two never stand together. The goals window is the victory conditions' window, built
  (`endgame.md`, section 5).
- `close_button` shuts it.
- **Nothing is shown where nobody is played.**

## 2. What it lists

While it is open it is filled again **once a game day**, and as it opens:

    rows = every entry of triggered_modifiers.txt, in file order, whose potential holds for P
           (the potential block alone, in a scope of P with no FROM and no province)
    where the list has another number of rows, it is emptied and made again with that many

So an entry P could never have - `winter_war` for anybody but Finland - is not listed, and one P could have and has
not is.

## 3. A row, `modifier_entry`

For each listed entry, in order, on the list's next row:

- `modifier_name`: the entry's name, its key localised.
- `modifier_effect`: **every value of its modifier**, one line a kind - the kind's own name, `": "`, a coloured sign
  and figure, `§W` (`modifiers.md`, section 8).
- `modifier_strip`: the frame of the entry's **`icon`**, a 17-frame strip, **counted from one** as every frame is -
  `icon = 1` its first frame. Corrected on the maintainer's look at the original: this said the strip was
  counted from nought, guessed from the file's icons running 1 to 16 on a strip of 17 frames, and every icon was drawn
  one frame late. What `icon = 0`, or none, draws is not known; *ours* draws the first frame.
- **Plain where the entry is on P's list, greyed where it is not**: the row's background (`modifier_entry_bg`) and the
  strip are drawn in the buttons' "up" or "disabled" look (`interface.md`, section 5). The routine sets the states 1
  and 4; that they are those two is `inferred` from the shader's order counted from one.
- `modifier_status`: `n / m`, how many of the entry's **`trigger`** conditions hold, counted as in section 4, out of
  how many there are.
- `modifier_progress`, a bar standing upright: n x 100 / m in hundredths, nought where m is nought.
- `modifier_info`, the "?", is drawn as its file has it and carries the row's tooltip (section 5);
  `modifier_progress_overlay` is drawn and does nothing.

## 4. The tally

The `trigger` block is an "all of", and each of its conditions counts so, P's scope given to each:

| condition | counted | met |
| --- | --- | --- |
| a plain condition | 1 | where it holds |
| "all of" (`AND`), and a block over a set - `any_owned_province`, `any_core`, `any_neighbor_country`, `any_neighbor_province`, `enemy`, a region | its own conditions, each as this table counts it, **in the scope it was given** | as they are met |
| "one of" (`OR`) | 1 | where any of its conditions holds |
| "none of" (`NOT`) | its own conditions as this table counts them | those counted **less** those met |
| a scope - `GER = { }`, `1626 = { }`, `controller = { }` | its own conditions, in the scope it names | as they are met |

- **A block over a set does not move the scope**: `any_owned_province = { ... }` counts its conditions in P's own
  scope, not in any province's. The original's.
- **A scope that names nothing counts its conditions all the same**, in a scope of nobody, where asking whether it
  holds would have refused. The original's.
- "None of" with nothing in it counts nothing.
- Every condition is asked again for the tally, whatever it answered before; "all of" does not stop at the first
  that fails.

So `naval_supremacy_in_the_west`, ten provinces each asked whether its controller is in P's faction and a "one of"
over ten `controls`, says `n / 11`.

## 5. Tooltips

- **A row's "?", `modifier_info`, and nothing else in it** says the entry's **`trigger` block's account of itself**
  - the window hands the element to each row in turn, and a row takes it only where it is that row's
  `modifier_info`. Corrected on an account of the original ("It should only show on the '?' icon"), which the
  routine then bore out: the first reading had every element of a row answer. In P's scope: a line for each
  condition with a green or red asterisk, as a decision's `allow` and a technology's requirements are written
  (`scripttext.md`, section 3).
- The button's, section 1. Nothing else in the window says anything.

## 7. The event modifiers - ours, an enhanced game's

Asked for: the window shows the event modifiers the country holds as well - those an event or a decision
gave it by `add_country_modifier`, for some days or for ever (`effects.md`, section 6) - on a tab of their own. Built
that day (`CEventEffectsText`, `CStrategicEffectsView`, `CStrategicEffectsEntry`). The mod declares two windows in
`interface/openhoi/` [mod], found by name; with neither, the window is the original's.

- **`openhoi_modifier_tabs`**, put into `modifier_window` and measured from its corner: the buttons `strategic_tab`,
  the window's own view, and `event_tab`. With it declared the heading, `modifier_label`, is put away. **The chosen tab
  shows its sprite's first frame and the other its second**, as the original's battle plan window draws its tabs; a tab
  of one frame looks the same either way. A button of a plain picture draws no words, as the original's, so a tab's
  title is a text box of the window's over it. The tab chosen stays chosen while the window is shut. BlackICE's are
  the battle plan window's tabs, `GFX_bp_tab_current`, over the heading's bar, headed `MODIFIERS_ACHIEVMENTS` and
  `OPENHOI_MODIFIERS_EVENT`.
- **The rows** are the country's event modifiers, **the soonest to run out first and those given for ever last**, those
  that run out together in the order they were given - every one the country holds, a modifier of no values among them,
  as the AI's `ai_trade_timer` or a rail construction's wait. Filled as the window opens, as a tab is chosen and once a
  game day; a change of tab makes the rows again.
- **A row** is the same `modifier_entry`: `modifier_name` the modifier's name localised and `modifier_effect` every
  value of it, as section 3 writes a triggered modifier's; the background drawn plain, as a modifier the country has;
  the strip, the "?", the bar, its overlay and the tally put away - an event modifier has no icon and no conditions.
  What of the row's picture lies behind them stays.
- **`openhoi_modifier_expiry`**, put into each row and measured from its corner, under the name: `modifier_expires_label`
  says `OPENHOI_MODIFIER_EXPIRES` ("Expires:") and `modifier_expires_date` under it the day the modifier runs out - the
  day of the hour it lasts to, written "1 January, 1936" as the original writes a day, its month by the original's month
  keys. One given for ever has no label, and `OPENHOI_MODIFIER_PERMANENT` ("Permanent") for its date. BlackICE's stands
  at the foot of the name's column, so it reads from the bottom up.
- **The date is red within a week and orange within a month**, in the engine: the days left counted up - an hour into a
  day is a day - red at 7 or fewer (the fonts' `R`, 179 32 32), orange at 30 or fewer (214 110 10), else the font's own
  colour. Drawn as the box's colour, so the font needs no escape for it; no font of the original's has an orange one.

## 8. A row's values in a list, and a name too wide - ours, an enhanced game's, in both views

Asked for after BlackICE's `AI Zitadelle`, eleven values, ran past its row and out of the window, and
`game_balance_tech_stage_2_cooldown` stood past the name's column. In the original `modifier_effect` is an
`instantTextBoxType`, whose lines run on past its box (`interface.md`, section 6), and its font leaves a first word of
any width whole. Built that day (`CModifierCardText`, `CLongWordBreak`).

- **The values in a list that scrolls**, where the mod declares two windows [mod]: **`openhoi_modifier_effects`**, put
  into each `modifier_entry` and measured from its corner, holding the list box **`modifier_effect_list`**; and
  **`openhoi_modifier_effect_line`**, a row of the list, its text box **`modifier_effect_line`**. With both declared,
  `modifier_effect` is put away and each value is a row - one line as `modifier_effect` writes it, its colours closed
  at its end - so the list is the original's list box: as many rows as go whole into its height, **its scrollbar shown
  only where they do not all fit**, its buttons and the wheel moving it a line at a time. The wheel goes to the list
  under the mouse that overflows, so over a row whose values fit it scrolls the window's list. BlackICE's list stands
  where `modifier_effect` did, 385 across and 94 high with the standard list's bar beside it, its rows 14 high, a
  line of `Arial12`: six lines show. BlackICE declares neither: its row, declared in the interface
  language, is as high as `modifier_effect`'s own words need (`uilanguagenotes.md`, *Found while building the battle plans*).
- **A word too wide for the name's box** is broken into pieces that fit, a newline between them: each piece cut after
  its last `_` or `-` that leaves it fitting, else after the last character that does. A word that fits, and every
  space, is left to the font - so a localised name breaks as before. Colour escapes take no room. The name's box being
  of fixed size, what does not fit its height is still cut off.

## 9. A search - ours, an enhanced game's, in both views

Asked for: a box to type in that narrows the list, right of the event tab, looking in a row's name and in its values.
Built as a window the mod declares (`CModifierSearch`, `CSearchMatch`, `CStrategicEffectsView`).

- **`openhoi_modifier_search`** [mod], put into `modifier_window` and measured from its corner, as the tabs are; it
  needs neither the tabs nor the list of section 8. Its box is the edit box **`search_text`**. An element
  **`search_hint`**, which a mod may leave out, is shown while the box holds nothing: the mod's words for what the box
  is for. With the window undeclared there is no search. BlackICE's stands between the event tab and `close_button`, on
  a built-in field (`builtin.md`, section 4), its hint `OPENHOI_MODIFIER_SEARCH_HINT`, "Search name or effect", a text
  box under the edit box at the place the typed line stands.
- **While the box holds something other than spaces, each view keeps only the rows that hold it**: in `modifier_name`,
  or in the values as the row writes them (section 3) - a value's own name, the colon, its sign and figure, so "metal"
  finds every modifier with a value of metal and "-5" every one that takes five off something. The text's spaces at
  either end aside, capitals and accents disregarded, colour escapes taking no part; the name is the localised one,
  not the key, and the expiry of section 7 is not looked in. The match is the leader window's search's
  (`leaders.md`, section 12).
- **It narrows after the view has made its rows**, so what is kept stands in the view's own order with its own tally,
  and is narrowed again at each filling - once a game day, as a tab is chosen, as the window opens. As the text
  changes, the list is shown from its top.
- **The text is kept** as a tab is chosen and while the window is shut, for as long as the game is on screen: the box
  shows it, so a list that is short says why.
- **A click on the box gives it the keyboard**, and no shortcut fires while it has it. **A press anywhere else gives
  the keyboard back**, and so does shutting the window - it stands open while the game is played, and the keys are the
  game's again without the box being emptied. Opening the window does not give the box the keyboard. Escape is not the
  box's, so it shuts the window as ever.
- **Two keys, `only_active` and `only_inactive`** (asked for by the user), which a mod may leave out: the triggered modifiers
  in force alone, or those that are not; the one that is lit pressed again, all. They narrow with the text, are kept as it is, and are off over
  the event modifiers, which are all in force.
- Searching changes nothing in the game, a save or a replay.

Tried with `--click` on BlackICE, Germany: "Metal" keeps the shortages of zinc and manganese and the others with a
value of metal, and not those of tungsten, rubber and nickel; "ZINC" the one row of that name, kept with its text
through shutting the window and opening it again, and letters typed after a click on a row go nowhere; on a later
save's event tab "money" keeps the modifiers with a value of money.

## What looks wrong and is built so

- **The tally counts a block over a set in the wrong scope** and **a scope that names nothing as though it named
  somebody**, so `n / m` can disagree with whether the modifier applies (section 4).
- **The rows say nothing of `potential`**: a modifier whose `potential` holds but whose `trigger` stands at `m / m`
  can only be one the day has not yet tested.

## Ours

- **The values shown of a modifier that goes with a variable** (`modifiers.md`, section 5.1) are those at the variable's
  figure now, for a modifier the country does not have too, and change on the screen as the variable does.
- `--screen=strategiceffects` opens it at the start, for a look.
- The event modifiers' tab, an enhanced game's (section 7).
- A row's values in a list that scrolls, and a name too wide broken, an enhanced game's (section 8).
- The search, an enhanced game's (section 9).

## Not established

- What the frame of an icon set to nought is in the original (section 3).

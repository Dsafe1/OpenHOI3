# The sliders: how IC and leadership are divided by hand

The six sliders of the production screen and the four of the technology screen are one
thing in the original, and one here. This is what a slider shows, how a set of them stays
adding up, and when what the player sets reaches the game. No addresses and no offsets.
Each rule says how sure it is - `confirmed`, `likely`, `inferred` - and where this project
chooses its own behaviour the paragraph is marked **Ours**.

Source: `reversing/findings/FINDINGS-countryviews.md`, sections 2 and 3, read for this.
**Nothing in it was checked against a running game.** What the shares *do* once set is
`production.md` and `leadership.md`.

Colours are written `§R` and `§W`: the escapes for red and white.

## 1. A slider is a window

`confirmed` Each slider is a window of its own, made from a window type and put down the
screen: the first at a `positionType` the files name, each next one further by another.

| | window type | first at | each next by | how many |
| --- | --- | --- | --- | --- |
| production | `domesticpanel_slider` | `domestic_eco_slider_start` | `domestic_eco_slider_offset` | six |
| technology | `tech_slider` | `leadership_slider_start` | `leadership_slider_offset` | four |

The code finds these in it by name:

| kind | name | what |
| --- | --- | --- |
| text box | `title` | the share's name |
| text box | `value` | what the slider holds |
| text box | `need` | what the share needs |
| scrollbar | `actual_slider` | the slider itself |
| button | `ic_need_button` | sets the slider to its need; a window may have none |
| icon | `limit` | a marker on the slider; only the production screen's has one |

`confirmed` **The order down the screen is the reverse of the shares' own order.** The
shares are made into sliders first to last and each is put in front of the one before:

| production, from the top | technology, from the top |
| --- | --- |
| upgrades, reinforcement, supplies, production, consumer goods, lend-lease | research, espionage, diplomacy, officers |

That is the order of the little pictures the interface files draw beside them.

## 2. What a slider shows

`confirmed` **The title** is the text of a key: `DISTRIBUTE_UPGRADE`,
`DISTRIBUTE_REINFORCE`, `DISTRIBUTE_SUPPLY`, `DISTRIBUTE_PRODUCTION`,
`DISTRIBUTE_CONSUMER_GOODS`, `DISTRIBUTE_LENDLEASE`; `DISTRIBUTE_RESEARCH`,
`DISTRIBUTE_ESPIONAGE`, `DISTRIBUTE_DIPLOMACY`, `DISTRIBUTE_NCO`.

`confirmed` **A slider holds an amount, not a share**: so much IC, or so much leadership.
It runs from nothing to the whole of what the country has - its IC, or its leadership -
whatever range the interface file gave the scrollbar. When the country's total changes
every slider is given the new one.

**`value`** is the amount to two decimals, behind a colour its share chooses:

| share | colour |
| --- | --- |
| production, consumer goods, diplomacy | `§R` when the need is greater than the amount, `§W` when not. `confirmed` |
| supplies, reinforcement, upgrades | the same, `likely`: their routines are the shape of production's and were not read |
| lend-lease | always `§W`. `confirmed` |
| research, espionage, officers | none. `confirmed` |

`confirmed` The comparison is in hundredths. *Not read:* whether the amount is rounded or
cut to them - the original prints it from a float, and adds a term nobody has read before
it compares. **Ours:** the amount is rounded to the nearest hundredth, for the figure and
for the comparison alike. A share is cut off when it is stored, so the amount it gives is
a hair under the amount it was set to - 6.898 IC where 6.90 was meant - and cutting again
would paint every country's consumer goods red on the day the game starts.

**`need`** is the text of `SLIDER_NEED` followed by the need to two decimals, for the
shares that have one:

| share | its need |
| --- | --- |
| consumer goods | the fraction of its IC at which the country's dissent stands still - what it demands, and what its dissent modifier adds - times its IC. `confirmed` |
| production | what the things being built want: a full day of every line in the queue, **as last counted** - at the end of the day's share, of entering's run with nothing to spend, and when a line is ordered or cancelled, and not when a change of law prices the lines again (`buildqueue.md`, section 4). `confirmed` |
| reinforcement, upgrades | what reinforcing and upgrading cost, as their shares last counted it (`upkeep.md`, section 8). `confirmed` |
| supplies | what the units asked for today, in IC (`upkeep.md`, section 8). `confirmed` |
| research | **the number of projects on the queue.** `confirmed` |
| diplomacy | the leadership that pays the upkeep of the influences it runs: `INFLUENCE_UPKEEP` [mod: common/defines.lua] for each country it influences, times a thousand over `LEADERSHIP_TO_DIPLOMACY` [mod], cut toward nought - a thousandth below nought where that define is nought. [exe] `confirmed` |

**When each is worked out.** Consumer goods, research and diplomacy are worked out each time the
slider is drawn, from what the country holds then; production, reinforcement and upgrades are
figures their shares keep, counted at the moments above; supplies is what the day has counted of
the units' asks. So on any game's first screen the first three are the game as it stands, and the
others are as `upkeep.md`, section 8, and `buildqueue.md`, section 4, have them. [exe] *Measured* on
our first screen at 1936, nothing keeping them: production 13.984 for Germany and 13.573 for Britain,
consumer goods 12.864 and 16.100, research and diplomacy nought for every country, none having a
project or an influence before its first hour. In the Ireland game's saves of 1939 to 1941 loaded,
Germany's and Britain's diplomacy needs are 2.000 - one influence each, at an upkeep of 1 over
`LEADERSHIP_TO_DIPLOMACY` 0.5 - and their research needs 26 to 60 projects.
| lend-lease | none: the line reads the text of `DISTRIBUTE`, and its button opens a window of its own. `confirmed` |
| espionage, officers | none, and no line. `confirmed` |

*Ours:* supplies, reinforcement and upgrades need what their units ask for
(`upkeep.md`, section 8) - on a new game's first screen the second day's, and on a loaded game's
nought for supplies until the first midnight, as the original's. Production's is the
original's, the change of law no longer counting it, and diplomacy's too: it was
nought, "nothing influencing anybody", long after influence was built, and so was the upkeep the
diplomacy slider's tooltip and the top bar's write.

`confirmed` **`limit`** is hidden unless the share gives a figure above nought to put it at
(`ja`; "nought or more" here at first), and only lend-lease does - its limit, below. **Where it goes**, in the
slider window's coordinates:

    x = the bar's x + its least end's button's width + 5 + (the room the knob moves in x the limit's share of the
        range, cut to a whole) - the marker's width / 2, cut
    y = the bar's y

The 5 is the original's own figure, not half the knob, so the marker's middle stands a little left of where the knob's
would be at the limit. Its picture is a faint box with a line down its middle, the bar's height, and the knob is drawn
over it: with a cap near the knob - America's of March 1936, 29 of 281 IC - it is never seen, with a cap well clear -
Britain's, 71 IC - it stands right of the knob. `confirmed` (`reversing/findings/FINDINGS-lendleaseslider.md`, section 5;
`reversing/findings/FINDINGS-scrollbar.md`, section 4). Built (`CEconomySlider`); at first it was kept
hidden.

`confirmed` **The production screen holds lend-lease to that limit**
(`reversing/findings/FINDINGS-lendleaseslider.md`): each frame it is open, a slider over its limit is put down to it and
the free sliders share what it held in equal parts (section 3), and what that makes is sent to the game within a second as
any setting of the player's is. Lend-lease's limit is **nought while the country gives lend-lease to nobody** - an
agreement given and not yet ended, whatever its state - and otherwise its IC times the most it may give
(`LEND_LEASE_MAX_IC_LOW` to `_HIGH` by effective neutrality over `LEND_LEASE_NEUTRALITY_LIMIT` [mod: common/defines.lua],
`aid.md`). So the slider moves under the mouse and springs back; it is neither greyed nor locked. A locked slider is not
held to it, nor an excess under half a hundredth of an IC [exe]. **The game's own share is not held to it**: a country
whose screen is not open keeps the share and its IC goes nowhere (`docs/enhanced.md`); the AI's script zeroes its own
[mod: script/ai_production_minister.lua]. **Nor by the screen being drawn once behind the loading screen**
(`prepare = at_load`, `uilanguage.md`, 11.3), which did it until 2026-12-31: a game entered with a mod's prepared production screen had the player's
shares sent before anything was opened - Italy's dissent 0.03 after thirty hours where it is 0.07. Built (`CSliderGroup.SetLimit`, `ClampToLimits`;
`CLendLease.SliderLimit`), on a report that the original holds the slider at nought.
**Ours: only while the sliders are
the player's to send** (section 3). Under the slider automation the limit is marked and the script's share stands: put
down and sent up to a second later, it took an older day's amounts over the script's when the days ran fast.

## 3. The sliders always hold the whole between them

`confirmed` Whatever the player does to one slider, the others make room. The original
works it out again on every pass, up to ten times over:

1. what is left is the total less the sum of the sliders;
2. the sliders free to move are those that are neither locked nor in the player's hand;
3. what is left, divided equally between the free ones, is added to each - a slider will
   not go below nothing or above the total, and gives back what it could not take;
4. until what is left is under half a hundredth.

So a slider the player moves keeps its place, and the rest absorb the difference in equal
parts. With nothing free to absorb it, the moved slider cannot move.

**Ours:** the same rule in thousandths and in one pass - an equal part each, a part a
slider cannot take going round again, and the moved slider giving way if nobody can take
it. The original's floats need the ten rounds and the tolerance; whole numbers do not.

`confirmed` **A locked slider stays where it is.** The original's own words for it:
`SLIDER_UNLOCKED_TOOLTIP`, "Right click to lock", and `SLIDER_LOCKED_TOOLTIP`, "Locked,
right click to unlock". `confirmed` **A locked slider is drawn in grey**: locking is
disabling the slider's own button, and a disabled button is drawn by the `disable`
technique of the original's button shader (`interface.md`, section 5). The same
was seen of the running game.

**When the total changes** - the country's IC or leadership, from one day to the next (`reversing/findings/FINDINGS-countryviews.md`, section 6.4, `confirmed` from the bytes, not watched) [exe]:

- **The country holds shares**, and nothing in the game reads a lock: while a screen is closed every category keeps
  its share, a locked one too, and opening the screen puts every slider at its share of the total, locked or not.
- **While the screen is open**, each frame the total has changed the sliders are given the new maximum and keep their
  amounts - none is put back by its share - and the rounds above hand the difference out: in equal parts, over the
  sliders neither locked nor in the player's hand. So **a locked slider keeps its amount**, and the free ones take the
  whole gain or loss in equal parts, not in proportion to what they hold. What the rounds set counts as moved, so it is
  sent as the player's setting would be (section 4), and the locked category's share falls as the total grows.
- With every slider locked nothing is handed out or sent, and the country keeps its shares.

**Ours** (`docs/compatibility.md`, entry 57, the user's choice): **the open screen's rule whether the screen is open or
not**. The sliders' amounts and locks stand from the game's first frame, before either screen is first opened, and each
screen follows its total every frame it is not up as it does while it is, sending what that makes - except while the AI
holds the sliders, and in a game played back, where the sliders are put back by the shares. **The production screen's
slider automation above Manual Control holds them too** (`CPlayerAutomation.SetsProductionSliders`): at first it was not
asked, and on a day the IC changed the screen, open or not, sent the day before's amounts over the shares the script had
just set. The amounts are the
sliders' own, as the original's screen keeps its own, so a locked slider keeps its amount to the thousandth - put back
from the game's shares at each change, cut off at a part of the whole in 32768, it lost up to that much every time.
**A save and a load do not quite reproduce them**: a load makes the sliders again from the shares, so a locked slider
may stand up to a part in 32768 of the total lower than it would have, and what is sent after differs by that much -
as in the original, whose screens are made again from the shares as a game is entered. Two cases the original's open
screen leaves otherwise: **a loss larger
than the free sliders hold is taken from the locked ones in equal parts**, where the original leaves its sliders above
the total and cuts the shares it sends; and **with every slider locked** the change is left to the shares, as there.
The lend-lease limit is still held only while the production screen is open, as in the original (section 2). Built:
`CSliderGroup.FollowTotal`, `CSliderPanel.Follow`, the views' `Unseen`.

**Where the lock is kept** (`reversing/findings/FINDINGS-countryviews.md`, section 6, `confirmed` but where marked):

- **A right click on the slider locks and unlocks it**, where its `.gui` entry says `lockable = yes` (the default is no;
  both screens' files say yes) and its `drag` is on; a locked slider is unlocked by a right click too.
- **The country keeps a mirror of the production screen's locks**: six figures, 1 locked, in the screen's list order -
  upgrades, reinforcement, supplies, production, consumer goods, lend-lease, the shares' own order turned round. The
  screen writes it while open; **its sliders start locked as it says whenever they are made**. Nothing in the game reads
  it, and the balancing goes by the sliders themselves.
- **A save keeps it for the played country alone**, `slider_locks = { 0 0 0 0 0 0 }` before `alignment` - every reference
  save has the one block, in the `player=` country - and a load reads it from any block. So a production lock
  lasts the session and a save and a load. Where the key falls beside `mobilize` no save shows; here it is after it.
- **The technology screen keeps no locks of its own**: **as it is built** its sliders start locked as the production
  screen's first four entries say - research by upgrades, espionage by reinforcement, diplomacy by supplies, officers
  by production - and it never writes them, so a lock set there lasts only while the screen stands. The original's,
  kept (`docs/enhanced.md`). **It is built once, as a game is entered, and again when the played country changes** -
  so a lock set on the production screen in play never shows on the technology screen (the user's check of the
  original: "it does not happen there"); only a loaded save's locks, or another country's on a change of
  the played one, are there to be read. *Not seen in the original*: that loaded case; it is the reading's.
- New countries start with every entry 0.

*Ours:* the screens are made the first time they are opened, where the original makes them as a game is entered; the
sliders' amounts and locks are not - they stand from the game's first frame, reading the mirror then, as the
original's screen does as it is built.
**The technology screen is given the mirror as it stood when the game was entered** (`CTechnologyView.LocksAsEntered`,
kept by the session as it is made) and starts its sliders by that, as the original's does. At first it read
the mirror at its first opening, so that a lock set on the production screen before then came up on it - a
regression of ours, found by the user in play, and mended in every game. The original writes the mirror straight from its screen and sends no command, it being one client's; here it is
`CSetSliderLocksCommand`, posted when the locks differ from the country's, as nothing changes the game otherwise.

`confirmed` **`ic_need_button` puts the slider at its need and half a step and locks it there**; pressed on a slider
already locked it moves it to its need and **leaves it locked** - the path that would let go needs a latch nothing sets
on these sliders. *Corrected: this said a press on a locked slider lets go.* For lend-lease it opens the
lend-lease window and moves nothing.

## 4. When the game is told

`confirmed` The sliders are the player's until they are sent: the original sends what they
hold **at most once a second** of real time, and only when something changed.

**Ours:** the same, as a command - `CSetProductionSharesCommand` or
`CSetLeadershipSharesCommand` - carrying each slider's share of the whole, cut off so that
they never come to more than one. Closing the screen sends at once what had not been
sent. While something sent has yet to be taken the sliders show it; when the country's
shares change for any other reason the sliders follow them. A change of the total alone is followed as section 3 says,
and what that makes is sent in the same way, the screen up or not.

## 5. Ours

- **`CSliderGroup`** in `OpenHOI3.Interface` holds the amounts and the rule of section 3,
  and is tested with no engine. `CSliderPanel` in the client is the windows and section 4.
- **The scrollbar's layout is ours** - a button at each end, the track between, the slider
  on the track: `interface.md`, section 2.

## 6. Tooltips

Source: `reversing/findings/FINDINGS-productiontooltip.md`, section 4, and
`reversing/findings/FINDINGS-techtooltip.md`, section 1. Tried with `--click`; reviewed in play:
"Looks good". `confirmed` unless said.

**A slider's tooltip is what its share would do at the slider's position**, before the position is
sent to the game. Over the slider itself, the second half says `SLIDER_LOCKED_TOOLTIP` when it is
locked and `SLIDER_UNLOCKED_TOOLTIP` when not.

**The position becomes a share** in two ways, one a screen:

- production: the amount over the country's IC, worked out in floats and then **rounded** to the
  nearest 32768th; with no IC the amount itself;
- technology: the amount **rounded** to a 32768th first, and then divided by the country's
  leadership in that kind, **cut**; with no leadership the amount itself.

*Ours:* the amounts are thousandths, so the production screen's division is exact before it is
rounded where the original's floats are not.

In what follows `s` is the share, `IC` the country's IC and `L` its leadership, each product cut to a
32768th as the original makes it, and every figure **rounded** to its places. All of it is the first
half.

| share | what it says |
| --- | --- |
| lend-lease | nothing |
| consumer goods | a line, `DCG_TOTAL_NEED` with what the country needs on consumer goods (its demand and its `dissent` modifier, never below nothing) times a hundred, a line; `DCG_TROOPS_GOODS` with the standing army's term of the demand times a hundred and the land brigades in service, a line; the sources of `war_consumer_goods_demand` at war or `peace_consumer_goods_demand` at peace; and where a day would move dissent **at this share**, a line, `DCG_DISSENT` with `§G` and the change below nothing or `§R+` and it above, then a space |
| production | `DCG_PRODUCTION`: `IC * s` over the build queue's need, times a hundred - **not divided at all when nothing is needed**; what it spent; the need |
| supplies | `DCG_SUPPLIES`: what `s` makes, `§R` at nothing or less and `§G+` above; `s` times a hundred; then **straight after**, with no line between, the sources of `global_supplies`; then where technology adds to supplies, a line, `FROM_TECHNOLOGY`, `: §G+`, it times a hundred, `%§W` and a line |
| reinforcement | `DCG_REINFORCE`: `IC * s` over what reinforcing needs, times a hundred, **undivided when nothing is needed**; and where `reinforcement_bonus` is above nothing, a space and `DCG_REINFORCE_BONUS` with one and the bonus **to one place, cut**: `1.2` |
| upgrades | `DCG_UPGRADE` with the brigades upgrading and what upgrading needs; then **with nothing between**, `DCG_UPGRADE_OK` where `s` in thousandths, cut, times `IC` is at least the need, else `DCG_UPGRADE_BAD` with `IC * s` over the need times a hundred |
| officers | `DCG_OFFICERS`: `L * s * LEADERSHIP_TO_OFFICERS * (1 + officer_recruitment)` to one place; then where the sources of `officer_recruitment` are more than two characters, a line and them |
| diplomacy | `DCG_DIPLOMACY`: `L * s * LEADERSHIP_TO_DIPLOMACY`, and the influence's upkeep |
| espionage | `DCG_ESPIONAGE`: `L * s * LEADERSHIP_TO_SPIES` |
| research | `DCG_RESEARCH`: `L * s`, the projects, and their cover - `L * s` over the projects, or one with none - in `§R` under one and `§G` from one, times a hundred, `%§W` |

**Kept as read**, though they look odd: production and reinforcement with nothing needed give a
hundred times the IC; the supply share's sentence runs into its first source; the upgrade share's
two sentences touch; the reinforcement bonus is cut where everything else is rounded.

The standing army's line is the term the demand takes (`production.md`, section 3) and the land brigades in service the
hour counted, those waiting to be placed among them - at first it read `0.00` and counted the brigades
its own way. *Ours:* Production
says what it spent as the day's spending of its queue. Nothing influences anybody, so the upkeep is
nothing.

*Ours:* **how the consumer goods need was come to, and what the setting does to dissent**, an enhanced game's, asked
for by the user beside the two queues' (`productionscreen.md`, section 8; `technologyscreen.md`, section
9; `CConsumerGoodsCostText`). Under the original's text, a blank line, the heading `OPENHOI_GOODS_COST_HEAD` and a
table with a column of shares of IC and one of IC, worked as `production.md`, section 3, has it: the country's peace
figure, or its war figure at war; at peace the standing army's term, with the land brigades in service, the IC and the
effective neutrality it is worked from; the least or the most the demand may be, 1% and 99%, where that bites; the
`dissent` modifier, where not nought; then the need - `CProduction.Needed`, the slider's own; where the slider is set;
and a day's change in dissent at that setting, `CProduction.DissentChange` - the top bar's - red where it rises and
green where it falls. Under it `OPENHOI_GOODS_COST_NOTE`, how a share under or over the need moves dissent. The setting
and the change are worked in 32768ths and rounded to be shown, the setting to a hundredth of a percent and its IC to a
hundredth, as the slider shows them: cut to thousandths, a fifth would read 19.9%. Thirteen keys
`OPENHOI_GOODS_COST_...` in the mod's `localisation/openhoi/texts.csv`, the heading's switching the block on. Display
only. Seen with BlackICE, the mouse's own events: Germany on 1 January 1936, its peace figure -21.5% and
the army's +7.2% held at the least, 1%, and the dissent modifier's -1% taking it to the slider's need of nought; set at
4.96%, 13.34 IC, dissent -0.05 a day, as the original's line says.

## What is not established, in one place

1. **Little was seen running.** The sliders were tried: dragging
   is right, and a locked slider is grey. The figures beside them were not compared.
2. **Rounding**: whether `value` and `need` are rounded or cut to two decimals, and the
   term added before the colour's comparison.
3. **What locks a slider** in the original's code. The tooltips say a right click; the
   routine was not found.
4. **The supplies slider's need.**
5. **The commands the original sends**, past the once-a-second gate.
6. ~~**`limit`**: where lend-lease's marker goes.~~ Read (section 2).

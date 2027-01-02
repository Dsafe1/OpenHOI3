# Own convoys and marked seas

*Built*, on the user's word: convoys of one's own beside the automatic ones, drawn on the map; seas convoys keep out of, in
two levels; and the AI's countries using both. What was measured of the AI, and what was not, is in section 10. **All of it is ours**: the original has none of it. What the original does, and
what stays so wherever this says nothing, is `convoys.md`, `convoywindows.md`, `convoyarrows.md` and `navalmissions.md`, section 8.

**Where a figure or a rule lives**: [defines] a line of `common/defines.lua`, named, which a mod may set - for one of ours,
`OPENHOI_...`, the figure given here is the engine's own, taken where the mod has no such line; [engine] fixed in this engine's
code, out of a mod's reach; [mod] a mod's file; [exe] fixed in the original, and kept. **A rule or a figure with no mark is
[engine].** Figures marked *guess* are set by feel and not by a run. Where a paragraph says *the other way*, that is what was considered and not built.

## 1. In short

- A convoy can be marked **own**. The automatic upkeep never ends, moves or replaces it, and it comes first
  for transports.
- A country can mark a sea province **avoid** - its convoys go there only where there is no other way - or **never** -
  they do not go there, and one with no other way does not sail.
- Ways are looked for again as a mark changes and as a war begins or ends, not only after a loss.
- The AI gives the same commands, by what it may know and by nothing else.

Three choices of an enhanced game (`docs/enhanced.md`, *The shape*), each off unless the mod names it under `with`:

| choice | what it turns on |
| --- | --- |
| `own_convoys` | sections 2, 5 and 7: the mark, first in line for transports, drawing on the map |
| `convoy_sea_marks` | sections 3 and 4: the marks, the danger known, ways looked for again |
| `convoy_ai` | section 9: the AI's use of whichever of the two above is on |

With none named, and in a faithful game, no rule below runs: every place asks `state.Rules.Chooses` first. Switched off
in a running game, the marks are kept and not read.

**One thing `own_convoys` changes for the automatic convoys too**: no supply or resource convoy loads more than lies in its
harbour (section 2, *No convoy loads more than lies there*). So a game with the choice and no own convoy in it can differ from
one without.

**One line of every game's is written otherwise**, a faithful one's too, with the same answer: `CConvoyRules.NearestPort` measures the
distance to a port before it asks whether the seas are connected, and asks only of one that would be taken.

Code: `lib/OpenHOI3.Sim/Convoys` - `COwnConvoys` and `COwnConvoyShips` (section 2), `CSeaMarks`, `CConvoyWays` and
`CConvoyHarbours` (section 3), `CConvoyLookAgain` and `CConvoyDanger` (section 4), `COwnConvoyOrders` (section 5),
`CConvoyStop` and `CSeaMarkLook` (section 7); `lib/OpenHOI3.Sim/Commands`, the three of section 5; `lib/OpenHOI3.Sim/Agents`,
`CConvoyAi` and its like (section 9); `lib/OpenHOI3.Content/Saves/CSaveSeaMarks`. What section 7 says of the player's side
names its own.

## 2. An own convoy

**The player reads *Manual*** for it (the user's word), against *Automatic*: the words are the mod's. *Own* is the name here, in the
choice, the save and the code.

**What it is.** A `CConvoy` with `IsOwn`, and `IsByHand` where a player made it so (section 9). Only a supply or a resource convoy can be own, never a trade or a
lend-lease one: a trade route and the giving of aid make and end theirs.

**Ends.** A supply convoy runs from a harbour of the home block - the block the country's capital stands on - to a
harbour the country holds outside it, or inside it more than `SUPPLY_SAME_AREA_DIST_CUTOFF` [defines] provinces from its
depot. A resource convoy runs from a harbour the country holds outside the home block to one inside. These are the
original's window's own rules (`convoywindows.md`, section 4); only its "no port that has one already" is left out.

**What automatic may not do with it:** end it, move it to another harbour, or take transports off it that it wants.

**What automatic still does:**

- *Counts it.* The need of a block (`convoys.md`, section 7) is less by what the own convoy's harbour lands **times how
  fully it is manned, at most one**. An automatic one is counted whole, manned or not, as the original does. Without the
  difference an own convoy of 3 ships of 9 would starve a block whose need it seems to meet. Manned means with the free
  transports it can be given: counted empty, one just made would have automatic
  send a convoy to the next harbour as well, which then stays. So it is with the switch `auto_maintain_convoy` off too, where
  the player gives them and another automatic one would get none either.
- *Gives way to it.* While an own supply convoy **can sail** to a harbour, no automatic one is made to that harbour and
  one that is there goes, the same night and not after four days. That holds with no ships on it too. While it cannot sail it is as if it were not there, so automatic may feed the harbour instead.
- *For resources*, the yield of a cut-off block is gathered in one harbour (`convoys.md`, section 8). An own resource
  convoy that can sail is asked first for that harbour, and an automatic one in the same block goes. What waits in the
  old harbour is moved by the day's gathering as it is today. Two own resource convoys from one block are refused.

**Ships.** In the day's sharing out (`convoys.md`, section 9) the own convoys come before everything, in the order of
the country's list:

1. one over what it wants gives the rest back;
2. what the own ones are short of is added to what the supply convoys are short of, so the poorest resource runs give
   theirs up for it as they do for supply;
3. each own one is filled from the free transports to what it wants. **One left short keeps
   what it has** - where the original empties a convoy under strength and fills it again in its turn;
4. then the original's sharing, for all the others, with what is left.

A run for resources whose block yields nothing is idle, as the original has it, and gives its ships back.

**No convoy loads more than lies there.** The original loads `transports / wanted` of what lies there, unheld [exe] (`convoys.md`,
section 2), and takes the rest out of a harbour that then holds less than nothing. There it lasts a day, the sharing out taking the
ships too many away and the window giving none. A convoy with three times what it wants landed 30, -30, 90, -150 and so on of 10 yielded
a day. So in a game with `own_convoys` the share is held to a whole, and less than nothing loads nothing, for every supply and
resource convoy: with the sharing out switched off one whose way grew shorter has too many for as long as the player leaves them there.
Trade and lend-lease convoys keep the original's. Without the choice nothing is held.

**Escorts** an own one has by the same rule as every other: a share of those the country has on its convoys, more only after a
loss of the last hundred days, and none with no transports on it. `TransportsNeeded` counts what it wants, so the AI's Lua builds
ships for it.

**With the switch `auto_maintain_convoy` off** the original's sharing does not run, and nobody moves any convoy's ships, an own one's
neither: the player gives and takes them with the steppers of the details window, which act at once and go no higher than what it wants. One just drawn stands empty
until he does. With the switch on the next midnight undoes what he set there, as the original does for every convoy.

*The other way*: a number of transports and of escorts the player fixes for an own convoy. It was built, and **taken out on the
user's word**, for it brought nothing. What a convoy can land is held by the harbour it runs to (`convoys.md`, section 6), so
ships over what it wants land no more, and they cost: a raid meets the convoy's ships over a fifth of its way [exe], so with more
on it there are more to hit. Measured in one game (`savecheck.md`, under `convoyorders`): about 25 transports and 6 escorts where 18
transports are wanted landed no more than 18 and lost seven times as many.

**When things go wrong:**

| what happens | what becomes of it |
| --- | --- |
| a port is lost or handed to a puppet, the capital's block changes, or there is no way | it stays on the list, does not sail, and its ships go back to the free ones at the next sharing. It sails again by itself when it can; one with no way at all is looked at on one day in seven (section 4) |
| no ships are left | it stays, empty, and is first in line for the next ones |
| peace | nothing: it goes on, and its escorts go back as every convoy's do |
| the country holds no land any more | its own convoys go, as all its convoys |
| the country is handed to the AI, or its player drops out | what he made own stays as he left it, and so do his marks (section 9); what the AI makes meanwhile is its own to end |
| it is taken back by a player | he finds his own as they were, and beside them what the AI made, which he may end, change or take over |

So **an own convoy never goes by itself**, and costs nothing while it cannot sail. *The other way*: end it with its port
and tell the player; that wants a message type of ours in a file the original reads, and a port lost and won back would
lose the convoy.

An own supply convoy whose start is no longer in the home block must not sail: a sailing from elsewhere loads what lies
in the harbour and puts it in the stockpile (`convoys.md`, section 6), the wrong way about. Nor may a resource convoy
whose start has come into it, which would load the stockpile and leave it in a harbour abroad, or whose end has gone out
of it: the original leaves such a one running, and for an own one that would be for good. So
`CConvoyRules.IsRouteUsable` asks of own convoys: for supplies, both ends the country's and the start in the home block;
for resources, the end in the home block and the start outside it, the country's or a puppet's not at war with it - an
automatic one that fetches from a puppet can be made own.

In the Arcade game mode no own supply convoy can be made, and one of a game turned to Arcade goes as the others do.

## 3. Marked seas

**Per sea province.** The map's `region.txt` [mod] is no basis: of BlackICE's 3,547 sea provinces its regions hold 1,019, many
in two or three at once, and "pacific coast" is 215 provinces in one. So `CCountry.SeaMarks` is a sorted table of
province to `avoid` or `never`, and the player paints with a box. *The other way*: whole regions by one click; can be
added as a brush once the map data has regions worth it.

**Only sea provinces that are no lake** can be marked. Marks are the country's own; nobody else sees them.

**In the search for a way** (`CConvoyRoute.Find`):

- no mark: the original's search and nothing else, province for province;
- with marks:
  1. the original's search with every marked sea closed. A way found is taken;
  2. else an exact search with only `never` closed: of all ways the one through the fewest `avoid` provinces, and of those
     the cheapest. A way found is taken;
  3. else there is no way.

So **avoid means "only if there is no other way", and then as little of it as can be**. The second search settles a
province as it is taken off the heap, not as a step first reaches it: the original's does the latter and may return a way
that is not the cheapest (`convoys.md`, section 4), which here would cross more avoided water than needed. The first
needs no such care, every marked sea being closed to it. The avoided provinces are counted before any cost and have no
price of their own: a raided sea beside an enemy's coast costs 40 times as much itself [exe], so that at any price a few such seas on the other
way would send the convoy through one more that its owner avoids.

**A way is broken** (`CConvoyRules.IsPathBroken`) also where it crosses a `never`. Crossing an `avoid` does not break it.

**Whose convoys obey**: every convoy the country **owns**: supply, resources, the trade convoys of what it **buys**, and
lend-lease it **receives**. What it sells sails in the buyer's convoy by the buyer's marks. A trade convoy left without a
way carries nothing and its route stands inactive, as one without ships does today.

**The home harbour.** It is the home port nearest by a straight line, as today, **while a way clear of every marked sea
leads from there**. For a supply or resource convoy made automatically, where none does, it is the one the **best way**
leads to: one exact search starting at the far harbour and going outward, a step costing what it costs in the sailing
direction - out for supplies, home for resources - and the first home harbour taken off the heap is it: fewest avoided
provinces, then cheapest, and of two alike the first of the block's. One whose water is not connected for the country is
passed over. So a blocked Channel does not leave London's convoys standing with Liverpool free, and a mark elsewhere only
bends their way: were the best of all harbours asked for at any mark, two seas marked off Portugal would move half of Britain's
convoys to Swansea, into worse water. Without marks the straight line stays, so that the choice alone moves no harbour.

**A trade's and a lend-lease's harbours.** Each has its two by its own rule (`trade.md`, section 5; `aid.md`, section 3), and
keeps them while a clear way joins them. Where the owner's marks leave none (`CConvoyHarbours`):

1. another harbour of the owner's, in the block its rule looks in - the one its seat of government stands on;
2. where none of those has a clear way, any of them with any harbour of the partner's, in the block of its seat;
3. where no way is clear at all, the same two with what is only avoided open: the fewest avoided provinces;
4. else it stands, its route inactive, and is looked at again on one day in seven as any other.

Of several the cheapest way decides, and the larger harbour of two alike. Both ends have to be harbours whose water is
connected for the owner, and for a lend-lease for its giver too. It stays **the same convoy**: its number, ships, escorts, age,
what it last carried and a lend-lease's own efficiency, and the trade route it serves is told of it, so none is ended or made
twice. It goes back to its rule's two harbours as a sea on that way is opened, and with the last mark gone in any case. One
agreed on while seas are marked begins so. Of a convoy from Taranto to Phuket: with the Gulf of Taranto closed it sails from Reggio di Calabria, with the seas off Phuket from Brindisi to Singora, with
Suez round the Cape, and with Suez and Gibraltar not at all. A partner's own marks do not count.

**An island that would starve.** `never` is taken at its word: the convoy stays on the list and does not sail. The player
is told which convoys would stop **before** the mark is given (section 7).

**Warships are not touched.** They go where they are ordered, by hand or by the naval AI, which weighs its own risks
(`moving.md`, section 14), and their way is `movement.md`'s. A mark that stopped them would change naval war, which was not asked.
For the same reason troops at sea are not touched.

**A harbour's own sea.** A way may come to a harbour from any sea its province touches, as the original's does, and not only from the one the harbour opens
onto. So **a sea marked never also closes each harbour that opens onto it** (`CSeaMarks.ClosesHarbour`), for every kind of convoy and at both ends: Rhodes opens
onto the Dodecanese and touches the Aegean, and with the first marked its convoy sailed on by the second, its line drawn across the marked sea into the
harbour. One only to be avoided does not close it: the way by the other sea is then the better one.

## 4. When ways are looked for again, and the danger known

**Again**, for a country of a game with `convoy_sea_marks`:

| when | which convoys |
| --- | --- |
| its marks change | at once, in the command: those whose way goes through a sea newly marked, or that have none; and where a sea was opened, those that would now sail through it or from another harbour |
| a pair at war is made or ended with it in it | all it owns, at the next day's sailing |
| the day after a ship was lost | that one, as the original does |
| every seventh day, by (day + the convoy's number) | those with no way at all: the original never looks again for these. An own one is looked at so with `own_convoys` alone, while its two ends hold |

For the second the country keeps the hour of its last such change, `LastWarChangeHour`, written in `CWarSides` where each
pair is set and cleared - not where entering a game takes a country without land off its wars, or a loaded game would look
where the one saved does not. The day's sailing looks where that hour is 1 to 24 hours back, so each change is met once. Without it a convoy keeps its peacetime way along an enemy's coast until it is hit.

Looking again (`CConvoyLookAgain`) means: for an automatic supply or resource convoy, first its home harbour (section 3) -
where that is now another, the convoy runs from there from now on, **the same convoy**: its number, its place in the list, its
ships, its age and the last attack on it stay, so a fleet told to escort it still does - and then the way. The harbour is
looked at as the marks change, and goes back as they come off; and as a
war begins or ends only for a country with marks. Automatic is one whose kind's switch is on: with
`auto_supply_convoy` off the player made them, and their harbours are left to him. Convoys are taken in the
list's order. `NoteConvoysChanged` is called once, so the arrows are redrawn. The weekly look is at the way alone, and is
not taken on a day all were looked at.

**Nothing of it is spread over hours or days**, nor is the AI's look (section 9): a country's own marks changed cost 0.1 s at
the worst, and Britain's look 50 to 90 ms of the one day in seven that is its. On the day a war begins every country in it
looks at once; spreading those looks over the days after would be the mend, were it felt. The figures are in
`docs/performance.md`, section 56.

**The danger known.** `CCountry.ConvoyDanger`: sea province to a figure in thousandths, kept for **every** country of such
a game, played or not, by the game's own day and not by an AI step. It holds only what the country was told or saw:

- **a loss**: where a raid sinks ships of its convoy, `OPENHOI_CONVOY_DANGER_SUNK` [defines] (100 *guess*) a ship there, and half of
  it in each sea beside. The owner is told place and number today (`CConvoyLosses`). A raid beaten off is told to the
  raider alone, so it does not count; nor does a loss no message names a place for;
- **a sighting**: each day, after what countries know is made again (`CProvinceIntel.Rebuild`), for each fleet of an enemy
  at sea in a province the country knows at 2 or more - what its map shows a unit at -
  `OPENHOI_CONVOY_DANGER_SEEN` [defines] (20 *guess*), and half beside. Which ships they are is not asked: at 2 the map does not
  say;
- **fading**: each day less by `OPENHOI_CONVOY_DANGER_FADE` [defines] (30 of a thousand *guess*), what is left cut towards nought -
  so that a small figure goes by one a day and does not stay for ever; under 1 it is dropped. The fading comes before the
  day's sightings.

Added when asked, and not kept: **an enemy's harbours**. The water an enemy-held port opens onto has
`OPENHOI_CONVOY_DANGER_PORT` [defines] (300), and the danger falls in even steps to nothing `OPENHOI_CONVOY_DANGER_REACH`
[defines] (2) provinces out: 300, 150, nothing. Of several harbours the nearest counts and they are not added up, or a coast of twenty
ports would be worth thirty ships sunk. Who holds which land is on everybody's map. That there is a port is taken as known,
**its level is not read**. This part is there on the first day of a war, before anything was lost.

**Why two provinces.** At four, half the world's seas were dangerous and the word said nothing. *Measured* on a BlackICE
game with 25,000 raids on its record, by `SaveCheck convoylook ... dump=` (what one game did; how it was
played to that month was not noted): raids of January 1942 for each hundred convoys passing a
sea, by the provinces to the nearest enemy harbour that day -

| | 0 | 1 | 2 | 3 | 4-5 | 6-9 | 10 and more |
| --- | --- | --- | --- | --- | --- | --- | --- |
| United States | 26 | 32 | 29 | 0 | 5 | 2 | 0.4 |
| Australia | 250 | 31 | 17 | 11 | 1 | 2 | 0.7 |
| Japan | 70 | 43 | 77 | 79 | 22 | 0 | 0 |
| Britain | 7 | 8 | 12 | 6 | 10 | 5 | 0.9 |

so harbours tell most within two or three - as much as a danger kept of 200 to 400 does in the same month, whence the 300 -
and for Britain, hunted across the Atlantic, little. **Its own losses tell it
more**: in the same month a sea with a danger kept of 400 or more saw ten times the raids of one with none (Britain 21
against 1.8, Australia 224 against 3.8, Japan 87 against 20).

Read right after the day's rebuild, the sightings hang on nothing a save leaves out: intelligence is not saved and a
loaded game makes it again in the same place. Peace clears the table. An enemy is a country at war with it: not the rebels,
whom the search for a way counts.

The danger never changes a way by itself. It is what the AI decides by, and what the map tells the player while he marks
seas - the same figure for both.

## 5. The commands

All are in `Sim/Commands`, name their country in `_country` - which is how the host refuses one for somebody else's
(`COrderCheck`) - and hold plain values, so the recording's codec writes them.

| command | carries | `MayExecute`, else it is dropped | does |
| --- | --- | --- | --- |
| `COwnConvoyCommand` | country, from, to, supplies or resources | `own_convoys`; both ends harbours the country holds, and as section 2 has them; not Arcade for supplies; no own convoy of that kind already ending at `to` (supplies) or loading in `from`'s block (resources) | makes it. An automatic one between the same two becomes it; one to the same harbour (supplies) or from the same block (resources) goes and its ships come over, where the new one can sail. Else it starts empty and is filled at midnight, as any made in play |
| `CSetConvoyOwnCommand` | country, convoy, own or not | `own_convoys`; the country's; neither trade nor lend-lease; for own, what the first refuses for two, and for supplies not Arcade | sets or takes off the mark; off, automatic has it |
| `CMarkSeasCommand` | country, provinces, none / avoid / never | `convoy_sea_marks`; the country there; at least one of the provinces a sea and no lake | each that is a sea and no lake is marked or unmarked, the others passed over as a box holds land too; where anything changed the ways are looked for again, section 4 |

**Each refusal has its reason**, an `EOwnConvoyRefusal`, which the command gives for itself (`Refusal`) and
`COwnConvoyOrders` before there is one: `RefuseStart` for a start alone, `Refuse` for two ends, `RefuseMark` for
a convoy. So the map and the windows can say why, and never say other than what the command then does.
For the two ends the start is looked at first. A harbour of a puppet's or an ally's is "not ours". An own convoy that
cannot sail today still keeps a second one out.

`COwnConvoyCommand` does not ask for a way: drawn to a place no way leads to, it stands there red, and the map has said so
beforehand. The automatic one to that harbour then stays: taken away, the upkeep would make it again the same night with no
ships. Ending one is the original's `CCancelConvoyCommand`, which names its country here as the three above do, so that the
host refuses one for somebody else's. An order of an older recording names none and is for whoever has the convoy; from a
client the host refuses it. The original's other convoy commands - a convoy made in its window, ships and goods changed -
name no country, so the host lets anybody's through: known, and left.

What the original's ships and goods commands do is unchanged, and the details window posts them for an own convoy as for any other.

## 6. Saves, the hash, replay and several machines

**In an enhanced save alone, and only where there is something to write.** Each is one scalar line in quotes, as
`openhoi_automation` is, and never a block, so a reader that does not know the key steps over one value
(`savegame.md`, section 39, which has the rest; a long list is several lines of its key, sixteen numbers each):

    in a convoy's block:    openhoi_own="1"                          1 where a player made it own, 0 where the AI did
    in a country's block:   openhoi_sea_avoid="10534 10535"
                            openhoi_sea_never="10536"
                            openhoi_sea_by_hand="10535"              those of the two a player marked
                            openhoi_convoy_danger="10534 212 10535 96"       province, thousandths
                            openhoi_last_war_change="1939.9.1.5"     only while under a day old

A save without the third list loads: its marks count as the AI's, so they stay while the country is played and are the
AI's to change where it is not. Any other value of the first is reported and leaves the convoy to automatic.

`CSaveConvoys` reads and writes the first and `CSaveSeaMarks` the rest. That the original steps over an unknown
line inside a convoy's block was not tried; no enhanced save is loaded by it (`docs/enhanced-features.md`). A province a
newer map no longer has as sea is left out and reported.

**The hash** (`CStateHash`, the countries' part) takes in the marks and whose they are, the danger, the last war's hour and each own convoy
**only where there are any** (`COwnConvoyHash`), as the events ordered for later do. Convoys themselves are not in the hash. That is
left, so that the faithful game's hash stays what it is; an own convoy's two ends, goods and ships go in, and whether a player made it.

**Replay and several machines.** Everything of sections 2 to 4 is the game's own day or a command, worked out from saved
state, so it is the same on every machine. The AI's part is an `AiStep` that only posts. It keeps nothing for itself: what
it must remember is the marks, the danger and the own convoys, all in the state. It draws nothing from either generator.

## 7. The player's side

**The split.** What is said and allowed is `COwnConvoyText` and `CConvoyDrawing` in `OpenHOI3.Interface`, the colours
`CConvoyMapColours` and the line of a way `CConvoyWayLine` beside them; the client's `CConvoyMapTool`, `COwnConvoyPart` and
`COwnConvoyMark` find elements by name and `CConvoyMapLayer` draws. Windows, places and words are the mod's,
`interface/openhoi/convoys.gui` and `localisation/openhoi/convoys.csv`. With nothing declared, or without the choice, there is
no button and the original's windows are as they are. Another look of the same mod declares the same names.

**Windows, all declared by the mod:**

| window | where | elements |
| --- | --- | --- |
| `openhoi_convoy_tools` | over the map for as long as it is in the convoy mode, `moveable` | `new`, `remove`, `seas`, the first two shown with `own_convoys` and the third with `convoy_sea_marks`, each with an icon of its name and `_chosen` shown behind the one in hand; `close`; `hint`, a text; the icons `background`, `background_seas` and `background_shown` |
| `openhoi_convoy_map` | part of `openhoi_convoy_tools` while a convoy is shown | `title`, `hint`, `close`, `remove`, `details` |
| `openhoi_convoy_settings` | part of `convoy_settings` | `draw` |
| `openhoi_convoy_own` | part of `convoy_details` | `own`, a tick, with its words in the text `own_label`; `show`; `note` and `advice`, texts; `note_ground`, an icon shown while it does not sail, and `advice_ground`, one shown with the second |
| `openhoi_convoy_mark` | part of a `convoy_entry` | `own`, an icon; `show` |
| `openhoi_convoy_seas` | part of `openhoi_convoy_tools` while seas are marked | `hint`; the brushes `avoid`, `never`, `clear`, each with an icon of its name and `_chosen` shown behind the one in hand; `clear_all` |
| `openhoi_convoy_warning` | over the map | `text`, `accept`, `cancel` |

**In a mod's own look** (`uilanguage.md`) the same windows are declared by the same names, and no element but these is asked for. `openhoi_convoy_own`,
`openhoi_convoy_settings` and `openhoi_convoy_mark` are windows put into the three of the production screen, which stand where the declaration of each places a
`window` of their name. What the engine does for a declaration besides:

- the fact `own_convoys`, `yes` in a game that has them, `no` in `convoy_settings` and `convoy_details` of one that has not, and on a `convoy_entry` only where the mark was put in:
  what makes room for the mod's part;
- the tool and the brush in hand are `chosen`, so that their `_chosen` icons may be left out, and the three backgrounds too: the window is as high as what is open in it;
- the tools' window comes and goes by its `enter` and `leave`; **Escape in it is a step back**, as the right button's click is, and with no tool in hand the map's;
- the list a right click on a map mode's button opens is told by the fact `of` whether its rows are `shades` or `modes`, as the Naval button's are, and that button says
  nothing while its list is up, over which its tooltip would lie;
- the question is made as it is asked and put over the whole interface where its `veil` covers the screen, as the game's other questions are. Its two
  buttons have Enter and Escape by the `.gui` file.

**The convoy map mode** (`MapMode.Convoy`; the user's word is that it is a mode of its own and no part of the naval one). It is there
with either choice, where the mod declares `openhoi_convoy_tools`, and is reached as an enhanced game's other map modes are: a right click
on the Naval map mode button lists it under the game's own (`custommapmodes.md`, section 2), and that button is down in it. The supply and the naval mode are as the
original has them, but for the faint lines of marked seas every mode has. In it:

- the land is coloured by who holds it: the country itself, its faction, an enemy, anyone else; a sea is darker the more dangerous it
  is known to be; the arrows are the supply mode's (`convoyarrows.md`), and each convoy the player may remove has a disc at its far
  harbour, gold for supplies and blue for resources [engine: `CConvoyMapColours`];
- with no tool in hand the mouse is the map's as ever, but for a convoy under it: its way is drawn over the others and the pointer
  says its two harbours, what it carries, its ships and why it does not sail. A click shows it, and a click again at the same place
  the next one there. Over a sea without one the pointer says what the brushes say;
- a tool is taken by its button and put down by the same button, a right click or Escape, and the map stays in the mode. Another mode or a screen
  over the map lets go of everything. `close` in the window's corner leaves the mode for the naval
  one, whose button lists it, as the other listed modes go back to theirs.

A convoy is under the pointer within 12 pixels of its disc or 6 of its line [engine] (`CConvoyPicker`): the disc first, then the nearest line.
Supplies lie beside resources on the same way, by the three pixels their arrows are apart.

**It is all one window** (the user's word): the brushes and the convoy shown open inside the tools' window, at the place their own
windows declare, and the window is as high as the background shown - one for each of the two and one for neither. It is dragged by
any part that is no button and stays where it was put until the game is left; grown past the foot of the screen it is moved up.

**Drawing a convoy.** The start says which kind it is - a harbour at home sends supplies and fuel out, one overseas brings its land's
resources home - so nobody is asked.

1. `new`, or `draw` in the production screen's `convoy_settings`, which puts the screen away and goes to
   the convoy mode. Both work with automatic on. The harbours it can start from are lit, a disc on each and its province
   coloured, gold for supplies and blue for resources; other land is darkened.
2. A click on a lit harbour takes it as the start - on its province, on its disc or within 14 pixels of it [engine], or on the sea in
   front, where only one lit one opens onto that sea. Now those it can go to are lit.
3. With the pointer on one, the way is drawn and the pointer says: the two names; what the harbour lands in a day, or what
   the land yields; transports and escorts needed and free, those of a convoy it replaces with them; how many seas; how many
   of them are dangerous and how much, and how many its owner avoids, the way then orange; which automatic one's place it takes.
   Where it cannot be: why, in a line - whose the harbour is, by land already, one of ours there already, no way.
   *So a convoy no way leads to is not made from the map*, though the command would.
4. A click makes it, the bar's line says so, and the start is asked again for the next. A right click or Escape
   takes back the start, and with none taken puts the tool down. 1 click for the tool and 2 for the convoy.

**Removing a convoy.** `remove` in the bar, and each click on a convoy removes it at once: its way is red under the pointer, which says
what the click does, and nothing is asked, for two clicks draw it again. Only these can be picked; or `remove` in the strip of one
shown, which for any other is greyed and says why:

- one of the player's own;
- with the automatic upkeep of its kind switched off, any supply or resource convoy, which is then one he made in the original's window.

One the upkeep made would be made again the same midnight, and one of a trade or lend-lease ends with that, so neither can be. The
command is the original's own for a convoy cancelled (`CCancelConvoyCommand`), and the ships go back to the free ones. **With the upkeep on it may send one of
its own there at midnight**, since the place is no longer taken; the pointer says so.

*The other way* for supplies: one click on the far port, the game choosing the start. The user's word is that the player gives both ends.

The discs are quads of one multimesh (`CConvoyHarbourDiscs`), which its shader keeps at their size on the screen, so that a zoom
redraws none of them; the signs on marked seas are drawn so too (`CSeaSigns`). What it saves is in `docs/performance.md`, section 55.

**Where the windows over the map may stand** [mod: `interface/openhoi/convoys.gui`]: under the top bar's picture. BlackICE's reaches down to y = 78, see-through in its
lower part, and takes every click on it, so that a button under it is dead there though it is seen whole.

The way under the pointer is looked for once for a pair of ports, and again as a command or an hour has run; the tool stands
under the HUD and so asks nothing while hours run.

**A convoy shown.** `show` in a row of the list or in the details closes the screen and shows the convoy in the convoy mode:
all of its way in view and drawn over the others, its ends lit, and the strip with its ships, whose it is and why it does not
sail where it does not. `details` there goes back to its window.

**Marking seas.** `seas` takes out the brushes (`CSeaMarking`, `CSeaMarkText`). A click on a sea gives it the
brush's mark, and on one that has that mark takes it off; a left drag paints every sea whose middle lies in the box, which
shows a dot on each and says how many; the third brush takes marks off, and `clear_all` every one. The command is posted as
the button is let go, and the arrows follow as it runs. A right click or Escape lets a box go, and with none puts the brushes down.

Yellow is avoid, red is never, told apart by how light they are as well. A sea is darker the more dangerous
it is known to be: some from half of `OPENHOI_CONVOY_AI_AVOID` [defines], high from that whole, and none in peace. The pointer says the sea's name and mark, where it is
dangerous why - an enemy's harbour near, or ships lost or enemy fleets seen there or beside it - and how many of our convoys pass, the first three by name. The
strip has a line on darkened seas only while there is one.

**A marked sea is hatched, not filled** (the user's word): slanted lines in the mark's colour and a fine line round each sea, the
sea seen between, in **every** map mode - whole in the convoy mode and 0.12 of it in every other [engine] (`CConvoyMapColours.Hatch`). Only the player's own marks. Drawn by the sea's quad once more over the water (`CMapSurfaceHatch`,
`SeaHatch.gdshader`), made as the first is marked and hidden while none is. The lines lie on the map, so they stand still as it is moved; their distance goes by the zoom in
steps of two, every second line fading in or out between two steps, and their width is the screen's. The line round a sea is the raster's border smoothed,
and there is none along a coast. The flat map of an install without a quad cache has no hatching.

**Before a `never` that would leave convoys with no way** the command is not posted: `openhoi_convoy_warning` names the first five,
those for supplies first, and how many more, and only `accept` posts it. Which they are is `CSeaMarkLook` in `Sim/Convoys`, which changes nothing: of the
convoys that sail today and whose way goes through one of those seas, each that would find no way **from any harbour it may use** -
worked out by what the command itself asks (`CConvoyHarbours`), so that what is said is what comes. A last line counts those
that would sail between other harbours instead; where none would stop nothing is asked. A convoy left without a way says in the list and on the map that seas marked as never may be why.

**The signs** - a yellow triangle, a red disc with a white bar (`CConvoySignLayer`) - stand on the marked seas while seas are marked and in no
other case: the hatching tells the two apart by itself.

**Why a convoy does not sail** is said for every kind, trade and lend-lease too, in its window (`note`, and what can be done about it in `advice`, with
`advice_ground` behind it where a window wants one) and in the tooltip of its row, which is red. `CConvoyStop` in `Sim/Convoys` finds the
reason by the rules the day goes by, in their order, and the provinces to blame:

    its trade has ended; a harbour held by nobody, by another country, by one at war with its owner
    an own one's harbours no longer one on the capital's land and one off it; both on one land
    a way is open again, and in how many days it is taken
    every way goes through a sea marked never, the first two of the seas by name - from any harbour for those that may
        move, and between its two for an own one, which keeps them because the player chose them
    its way goes through water closed to it, and who closes it from where: of Gibraltar and Suez both, where both are
    no sea joins its harbours
    no transports: the land it loads in yields nothing; the sharing out switched off; none free; or some to come

**And why one with ships and a way carries nothing**, for those of the country's own supplies and resources: in yellow, as nothing is wrong with
it. Nothing is said of one that carried anything at its last sailing, however little. Each reason is said only where the rules of the loading (`convoys.md`, sections 6
and 8) hold it as things lie now:

    nothing of what it carries lies where it loads, and what the land yields comes to nothing after its modifiers
    the land's yield is brought to another of its harbours, by name: two lands each with a convoy became one, and the
        first of the list takes all. The original keeps the second, its ships with it, and so does this
    the land it supplies has no room for more (the room of a sailing), by the harbour's name
    it was made today, after the sailing
    any other, that it carried nothing today: its room opened since the morning, its ships came today, its goods are switched off

It is looked for again only as an hour or a command has run, for a way may have to be. The giver of a lend-lease is not told what stops the receiver's convoy.

**The list.** An own convoy has the icon `own`; its tooltip begins with whose it is, and for
one that does not sail, or sails empty, the reason in a line. Own ones stand first. Their arrow on the map is the type `convoyArrow1`, over the
others: `arrows.gfx` [mod] declares it, the original draws nothing with it, and BlackICE gives it the light grey arrow.
Seen from so far that an arrow is a thread, under 1.9 pixels of the screen to one of the map [engine], the same layer draws an own convoy's
way once more as a light line that keeps its width, with a head.

**The details window.** The tick `own` posts `CSetConvoyOwnCommand`, greyed where that is refused, its tooltip saying why. The
original's figures and steppers are as for any other convoy (section 2, *With the switch*). `note` says why the convoy does not
sail or carries nothing; else that it is automatic or another's, and of an own one nothing, for the tick says it.

**Texts**, every one a key of the mod's, with the original's `$NAME$` places:

    OPENHOI_MAPMODE_CONVOYS                                           the map mode, in the Naval button's list
    OPENHOI_CONVOY_NEW, _REMOVE, _DRAW, _SHOW, _DETAILS, _REMOVE_THIS the buttons, each with _TIP
    OPENHOI_CONVOY_FROM $FROM$, _WAY, _MADE and _REMOVED $WAY$        the start taken, a way, one just made or removed
    OPENHOI_CONVOY_BROWSE, _BROWSE_SEAS                               the bar's line with no tool in hand, the second without own_convoys
    OPENHOI_CONVOY_REMOVE_PICK, _REMOVE_NOTHING, _REMOVE_CLICK, _REMOVE_AUTOMATIC, _REMOVE_NOT_OWN
    OPENHOI_CONVOY_KIND_SUPPLIES, _KIND_RESOURCES, _KIND_TRADE, _MORE_HERE and _MORE_HERE_CLICK $NUM$    a convoy pointed at
    OPENHOI_CONVOY_PICK_START, _PICK_NOTHING, _PICK_END_SUPPLIES, _PICK_END_RESOURCES, _PICK_NO_END    what comes next
    OPENHOI_CONVOY_STARTS_SUPPLIES, _STARTS_RESOURCES, _YIELDS $GOODS$, _YIELDS_NOTHING
    OPENHOI_CONVOY_LANDS $VALUE$, _TRANSPORTS and _ESCORTS $NEED$ $FREE$, _SEAS $NUM$, _CLICK
    OPENHOI_CONVOY_THROUGH_AVOID $NUM$, _THROUGH_DANGER $NUM$ $DANGER$, _DANGER_NONE, _DANGER_SOME, _DANGER_HIGH
    OPENHOI_CONVOY_REPLACES, _BECOMES                                 $WAY$ $NUM$
    OPENHOI_CONVOY_NO, _NO_NOT_OURS $COUNTRY$, _NO_PORT, _NO_SAME, _NO_BY_LAND, _NO_NOT_HOME, _NO_TWICE, _NO_TWICE_LAND,
        _NO_ARCADE, _NO_ANOTHERS, _NO_WAY
    OPENHOI_CONVOY_OWN                                                the tick, with _TIP
    OPENHOI_CONVOY_IS_OWN, _IS_AUTOMATIC, _IS_ANOTHERS, _ON_IT $TRA$ $ESC$
    OPENHOI_CONVOY_STOPPED_PORT and _PORT_WAR $NAME$ $COUNTRY$, _PORT_NOBODY $NAME$, _CAPITAL, _SAME_LAND and _WAY $FROM$ $TO$,
        _NEVER and _NEVER_ANY $SEAS$, _CLOSED $WATERS$, _AGAIN $DAYS$, _AGAIN_SOON, _TRADE_OVER, _NOTHING $NAME$,
        _BY_HAND, _NONE_FREE $NEED$, _SHIPS
    OPENHOI_CONVOY_EMPTY, _EMPTY_NOTHING, _EMPTY_ELSEWHERE and _EMPTY_ENOUGH $NAME$, _EMPTY_NEW     one that sails with nothing
    OPENHOI_CONVOY_ADVICE_PORT $NAME$, _CAPITAL, _NEVER, _NEVER_OWN, _NEVER_ANY, _CLOSED $COUNTRY$ $NAME$, _BY_HAND, _NONE_FREE
    OPENHOI_CONVOY_SEAS_OPEN, _BRUSH_AVOID, _BRUSH_NEVER, _BRUSH_CLEAR, _CLEAR_ALL      the buttons, each with _TIP
    OPENHOI_CONVOY_SEAS_PAINT, _SEAS_RUB_OUT, _SEAS_MARKED $AVOID$ $NEVER$, _SEAS_DARK, _SEAS_IN_BOX $NUM$
    OPENHOI_CONVOY_SEA_OPEN, _SEA_AVOID, _SEA_NEVER, _SEA_DANGER $DANGER$, _SEA_DANGER_HARBOUR, _SEA_DANGER_MET, _SEA_CONVOYS $NUM$
    OPENHOI_CONVOY_SEA_SUPPLY, _SEA_RESOURCES, _SEA_TRADE $WAY$, _AND_MORE $NUM$
    OPENHOI_CONVOY_STOPS_TITLE, _STOPS $NUM$, _STOPS_WHAT, _STOPS_ELSEWHERE $NUM$; _STOPS_ACCEPT and _STOPS_CANCEL, each with _TIP
    OPENHOI_CONVOY_NO_WAY_NEVER                                       the same as without, where the country has any sea marked never

A key the mod has no text for shows as the key.

## 8. What looks wrong and is built so

All the original's [exe] (`convoys.md`, sections 4 and 7), and kept with the three choices on too:

- an automatic convoy is counted whole though empty (section 2, *Counts it*);
- at peace every harbour gets one;
- the search for a way does not always find the shortest;
- sea beside an enemy's coast is 8 times as dear and more;
- raided water is 5 times as dear for five days, **whoever's convoy was raided there**, which tells every country's search of
  raids it was not told of. The AI's rules below do not read that figure.

The first and the last are faults, and are listed in `docs/enhanced.md`.

## 9. The AI

**In the engine, tuned by defines**, not in the mod's Lua. It needs a search for a way with and without a mark, for dozens of
convoys: an engine's work, and the Lua has no hold on ways or seas. A mod tunes it by the figures below, turns it off by
not naming `convoy_ai`, and its Lua goes on deciding how many ships are built. *The other way*: a Lua function
asked for each country; it can be added over the same step if a mod wants rules of its own.

**When.** `AiStep(CConvoyAi.RunDaily)` at the end of the day, after the danger's day. It looks at a country nobody plays
on one day in seven, by (day + its place in the list), and on the day a war began or ended with it in it
(`LastWarChangeHour` 0 to 24 hours back: a war declared while the clock stands at the hour of the look comes after it, and is met the next day). Not while a new game is being made. It posts commands and changes nothing.

**What it may read**: its own state, its own convoys, its danger table with the enemy's harbours, who holds what land. It
does not read enemy fleets, `LastConvoyAttackHour`, a convoy of another's or an enemy port's level. A test holds it to
that (section 11). The ways it tries are found by the convoys' own search, which knows of raided water what section 8 says.

**What a player made it leaves alone.** A mark and an own convoy each keep whether a player made them
(`CCountry.SeaMarksByHand`, `CConvoy.IsByHand`): who gives the order is part of the command, so it is the same on every
machine and in a recording. Where the AI comes to play the country - handed over, or its player gone from a game
between machines - it never changes, adds to or takes off a mark of his, whatever the danger and in peace too, and never ends
his convoys. It works round them: no lane of its goes through a sea he closed, nor through one he avoids
while there is another way, and a harbour he closed is no home harbour. What it makes itself meanwhile it may take back,
and he, once he is back, may too: painting a box over seas the AI marked makes their marks his, and a click takes one off. The automatic convoys are nobody's.

With *exposure* of a way = the danger of its seas added up, the harbours' part with it:

**a. At peace with everybody**: all its marks off.

**b. Seas to avoid** (`CConvoyAiSeas`, `CConvoyAiLanes`), as somebody would at the map: choose the lanes, close what is
dangerous beside them.

1. *The lanes.* For every convoy the way of the least provinces and danger together: a province more weighs 1000 / the
   average way (ten at the least) / `OPENHOI_CONVOY_AI_RISK` [defines] (0.5), which is what it costs in ships - dearer by as much as the country's transports
   are short, at most three times - and a danger itself. A convoy whose home
   harbour automatic finds has its lane from whichever home harbour is best, so Britain's may leave the Thames for the west.
   One search outward for all of those and one for each harbour of the others.
2. *The seas.* Those with a danger of `OPENHOI_CONVOY_AI_AVOID` [defines] (300) or more that the convoys go through and no lane does;
   then, up to three times, those the convoys would go through instead. **The lanes stay open**, so every convoy keeps a
   clear way, and the second search of section 3 is never needed for these.
3. *Opened again*, for all, is what sends one convoy so far round that it takes more ships than it spares.
4. *Whether.* By the 48 convoys that want most ships,

       gain = the sum of   transports wanted x (exposure now - exposure then) / 1000
       cost = the sum of   transports wanted then - transports wanted now, and four for each of the added ones not free

   the seas are marked where gain x `OPENHOI_CONVOY_AI_RISK` is at least a quarter of a ship and more than the cost.

**A mark stays** until the danger known there is under `OPENHOI_CONVOY_AI_KEEP` [defines] (30), a tenth of what it took to make it:
two months and a half with no ship lost there; or until a lane goes back through that sea though it weighs 1500 more for being
marked [engine, five times what marks one]. So it takes clearly more to set one than to keep it. *Measured* by
`watchmarks` over nine months of 1942 of a headless BlackICE game (section 10): of 928 marks made by all countries 37 came
back within three months of coming off, 29 of them Britain's, whose convoys met new losses there.
All of it is one to three commands, and none where nothing
changes. **It acts at the end of the day a war begins**, by the harbours alone, an enemy's harbour being as good as three
ships lost.

**c. Seas to never use.** Only to stop **resource** convoys with no way at all but through a sea with
`OPENHOI_CONVOY_AI_GIVE_UP` [defines] (10) ships' worth of danger, where the stockpile has 90 days' [engine, *guess*] use of each good
they bring. **Never where a supply convoy crosses that sea**: it starves nobody; nor where one a player made his own does.

A sea given up stays so while the danger is half of that or more **and** 45 days of stock are left [engine]. The convoys that stand for it
have no way, so it is judged by the way each would take with everything the AI gave up open at once: several such seas in
a row are what one convoy stands for, and with one alone opened it would still have none.

**d. A convoy along its own coast** (`CConvoyAiOwn`). Automatic never makes one inside the home block. Where units in the
home block get under 800 of a thousand of their supplies [engine], the home harbour nearest the most of them is looked at: if it
holds less than a day's asking while more was asked of it today than passed through it, and an own convoy may run to it
(section 5), one supply convoy is made to it from the harbour nearer the depot that the best way leads from. One a week at
most, **and only with ten transports [engine] free and no convoy short of any**: an own convoy is filled before every other,
and Germany in 1942 had given five of its harbours on the Black Sea the two ships that fetched its ore. Ended from its 21st
day on where the harbour holds seven days' asking [engine], and at once where the others go short. Given back to automatic where the
land around it changed so that it runs along the coast no more.

**Escorts it leaves to automatic**, which sends them where a ship was lost lately. Sending them before the first loss was
built, measured and taken out: raiders of 1940 and 1942 in BlackICE bring a convoy attack of 11 to 60 and more, so a way of
thirty provinces would want two hundred escorts to turn one away, and escorts that do not turn a raid away are themselves sunk. In two runs of three months from
January 1940 of a BlackICE game Britain's guarded convoys were raided three times, turned nobody away and lost 62 escorts and one transport.
A player who piles escorts on one convoy will see the same.

**The raiders' side.** The original's AI hands its raiders every enemy convoy's way **with no sighting asked**
(`CSeaTargets`), and this is left. So against AI raiders a detour that stays within their reach is followed, and
gains less than against a player. The exposure counts harbours for that reason. Whether the raiders should be blind to what
they have not seen is another question, of `moving.md`, section 12.

## 10. What was measured of the AI

The AI has the same commands, the same danger figure and the same maps of who holds what as a player, and looks once a week.
Whether it uses them as well as one was **measured against nothing ordered, on two saves, and against one
list made by hand, on one of them**, three months each, and no
further.

**How.** `OpenHOI3.SaveCheck headless ... convoys=FILE` writes a line a month for each country with convoys: ships sunk, goods
landed, days lost for want of ships, units badly supplied (`savecheck.md`). One war played by nobody, from one save, with several
seeds (`seed=`); the wars part within weeks, so a difference smaller than the seeds' own spread is no result. All runs have
`own_convoys` and `convoy_sea_marks`, which without the AI only look again as wars begin. What the countries knew of the danger on the first
day was filled from the save's record of raids, the same for all.

**The games.** Headless BlackICE games of this engine's, every country the AI's, saved at 1 January 1941 and 1942; the
runs of a table start from one save. **How each was played to that day - its start, its seed, its build - was not noted**, so nobody
makes these games again: the tables are what those games did. To repeat the comparison, play BlackICE with nobody playing to the day wanted,
save, and run `headless` from that save with and without `convoy_ai`, the seeds named alike in both.

**The list** (`convoyorders=FILE`) was made from the map, the losses of 1941 and the ways the convoys sailed: the North Sea,
the Channel, the seas north of Scotland, the French and Spanish coast and the western Mediterranean closed to Britain's,
with an own convoy to Alexandria; the strait of Formosa and the China coast to Japan's; Cape Matapan to Italy's, with own
convoys to Tripoli and Durres. It was given on the first day and not touched again, where the AI looks every week. **The AI's
maker made it, no player did.**

From 1 January 1942, three months, seeds 21, 22 and 23, the average in brackets:

| | nothing | the AI | the list |
| --- | --- | --- | --- |
| Britain: transports sunk | 687, 878, 765 (777) | 530, 397, 409 (445) | 698, 518, 669 (628) |
| Britain: supplies and fuel landed, thousands | 379, 328, 368 (358) | 365, 415, 399 (393) | 381, 410, 393 (395) |
| Britain: resources home, thousands | 89, 68, 104 (87) | 79, 238, 223 (180) | 128, 241, 144 (171) |
| Britain: units overseas badly supplied | 12, 23, 21 (19) | 12, 9, 13 (11) | 10, 16, 15 (14) |
| Britain: days a convoy stood for want of ships | 3062, 3815, 3465 (3447) | 2868, 2567, 2821 (2752) | 2699, 2206, 2950 (2618) |
| Japan: transports sunk | 227, 232, 242 (234) | 225, 230, 246 (234) | 233, 238, 235 (235) |
| Japan: supplies and fuel landed, thousands | 234, 206, 197 (212) | 215, 202, 205 (207) | 216, 208, 205 (210) |
| Japan: units overseas badly supplied | 62, 72, 56 (63) | 39, 37, 43 (40) | 49, 73, 59 (60) |
| Italy: transports sunk | 59, 60, 60 (60) | 59, 57, 61 (59) | 60, 60, 58 (59) |
| Italy: supplies and fuel landed, thousands | 34, 36, 33 (34) | 40, 35, 26 (34) | 34, 34, 35 (34) |
| Italy: units overseas badly supplied | 184, 168, 191 (181) | 186, 199, 175 (187) | 226, 194, 169 (196) |
| all countries: transports sunk | 1355, 1577, 1468 (1467) | 1191, 1080, 1066 (1112) | 1349, 1163, 1335 (1282) |
| all countries: supplies and fuel landed, thousands | 993, 922, 952 (956) | 972, 992, 979 (981) | 986, 992, 988 (989) |
| all countries: resources home, thousands | 271, 296, 321 (296) | 272, 588, 402 (421) | 326, 422, 373 (374) |
| all countries: units overseas badly supplied | 499, 506, 526 (510) | 483, 482, 469 (478) | 508, 519, 499 (509) |
| all countries: days a convoy stood for want of ships | 7235, 8491, 8195 (7974) | 6728, 6378, 7373 (6826) | 6892, 6686, 7119 (6899) |

The AI's figures were set while two of those seeds were looked at, so the same on a save and seeds it was not made by: 1
January 1941, seeds 41 and 42.

| | nothing | the AI |
| --- | --- | --- |
| Britain: transports sunk | 938, 790 (864) | 268, 378 (323) |
| Britain: supplies and fuel landed, thousands | 232, 226 (229) | 236, 221 (228) |
| Britain: resources home, thousands | 129, 129 (129) | 130, 130 (130) |
| Britain: units overseas badly supplied | 6, 6 (6) | 6, 4 (5) |
| Britain: days a convoy stood for want of ships | 183, 180 (182) | 180, 180 (180) |
| Japan: transports sunk | 0, 0 (0) | 0, 0 (0) |
| Japan: supplies and fuel landed, thousands | 194, 191 (192) | 190, 193 (192) |
| Italy: transports sunk | 49, 74 (62) | 72, 50 (61) |
| Italy: supplies and fuel landed, thousands | 28, 38 (33) | 33, 27 (30) |
| all countries: transports sunk | 1146, 975 (1060) | 510, 574 (542) |
| all countries: supplies and fuel landed, thousands | 609, 614 (612) | 615, 606 (610) |
| all countries: resources home, thousands | 285, 282 (284) | 284, 281 (282) |
| all countries: units overseas badly supplied | 484, 470 (477) | 476, 496 (486) |
| all countries: days a convoy stood for want of ships | 2423, 2101 (2262) | 2118, 2178 (2148) |

**What that says.**

- With the AI a quarter fewer transports are sunk in 1942, all countries together, and half as many in the first three months of 1941;
  the list spares an eighth in 1942. Nearly all of it is Britain's. In every seed the AI lost fewer than either.
- Goods landed overseas are the same within the seeds' spread. Resources home are more in two seeds of 1942 and the same in the
  third and in 1941.
- **For Japan and Italy neither does anything that shows** in ships. Italy's ways to Africa and Albania are one to four seas long and every
  one is as dangerous as the next; its losses of 1941 were 72 and 50 with the AI, 49 and 74 without.
- Before a sea marked never closed its harbours and trade convoys took other harbours, the same AI had lost 1067 on the 1942
  seeds and 564 on those of 1941, where it now loses 1112 and 542: no difference the seeds' spread does not cover.
- The seas it gives up (section 9, c) play next to no part: in nine months of 1942 no country gave one up.

**What was not measured**: a list made by a player, who would also change it as the war goes; a human raider, who would look
for the lanes; the base game, its submarines weaker; anything set side by side for longer than three months, or after 1942.

## 11. Tests, and the game without it unchanged

`tests/OpenHOI3.Tests`, the worlds being `COwnConvoyWorld` and `ConvoySeaWorld`:

- **the rules** (`Sim`): `OwnConvoyTests`, section 2 and the switch `auto_maintain_convoy`; `OwnConvoyGoodsTests`, that no convoy
  makes goods or loses any; `OwnConvoyCommandTests`, each refusal, and the orders recorded to a file, played back, and sent from a client;
  `SeaMarkTests`, `ConvoyHarboursTests` and `ConvoyLookAgainTests`, sections 3 and 4; `ConvoyDangerTests`; `ConvoyStopTests`, why one does
  not sail; `ConvoyAiTests`, section 9;
- **the save** (`Content`): `SaveOwnConvoyTests`, written, read and played on to the same hash, and no key where there is nothing;
- **the player's side** (`Interface`): `OwnConvoyTextTests`, `ConvoyDrawingTests`, `SeaMarkingTests`.

**Without the choices** `ConvoyTests` stands unchanged, and `headless ... hash` was set beside main's build: the base game from 1 September to
1 November 1939, faithful and enhanced, and BlackICE from 1 January 1940 and 1941, every midnight the same. **With them**: recordings played
back, also across a save and a load, `reload`, `twomachines` and `joinmachines`. The figures are in `savecheck.md`
(`markseas`, `convoyorders`).

## 12. What a mod supplies

The three names under `with`; the windows and texts of section 7; where it wants other figures, in `common/defines.lua`, section `military`
(the engine's own values stand where one is missing):

    OPENHOI_CONVOY_DANGER_SUNK, _SEEN, _FADE, _PORT, _REACH
    OPENHOI_CONVOY_AI_AVOID, _KEEP, _RISK, _GIVE_UP

`docs/enhanced-features.md` says what each does, for a modder.

## 13. Not established

- Every figure marked *guess*.
- Whether escorts stand up to raiders in the base game, whose submarines are weaker than BlackICE's: not measured.
- What becomes of a country's convoys as it is annexed in the original: the day's look takes away those whose ends are
  lost, and nothing more was read.

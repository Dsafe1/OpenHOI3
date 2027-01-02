# The convoy arrows of the supply and naval map modes

What the map draws along convoys' ways in the supply and the naval mode, and in an enhanced game's convoy mode
(`ownconvoys.md`, section 7). Written as rules this project can implement. No
addresses and no offsets. Each rule says how sure it is - `confirmed`, `likely`, `inferred` - and where a figure lives:
[exe] hardcoded in the original, [mod: file] changeable by a mod. Where this project chooses its own behaviour the paragraph
is marked **Ours**.

Source: `reversing/findings/FINDINGS-convoyarrows.md`, read for this when the arrows were found missing.
Built the same day; not yet seen beside the original in play.

Code: `CConvoyArrows` and `CConvoyArrow` in `lib/OpenHOI3.Interface/Map` make the arrows; `CArrowBand.Through` lays the
band through their points; `src/Map/CMapView` decides when they are made (`UpdateConvoyArrows`) and `src/Map/CUnitCounters`
draws them through `CPathArrows`, the effect every arrow type is drawn with (`movement.md`, section 7).
`CCountry.ConvoyChanges` counts the changes that make them again.

---

## 1. When and whose

- **Only in the supply mode and the naval mode** [exe]. In any other the arrows are taken away, every frame. `confirmed`
- **The player's convoys**, in the order his list has them, and then **the lend-lease convoys he gives**: for each country
  he gives to, in the order the giving began, its lend-lease convoys from him. A lend-lease convoy he *receives* is his
  own (the receiver makes it, `aid.md`), so it is among the first. No other country's convoy is drawn. `confirmed`

## 2. One convoy's arrows

**The picture** [exe names; mod: `interface/arrows.gfx`] - the unit arrows' types, each's `bodytexture`:

| convoy | arrow type |
| --- | --- |
| lend-lease | `unitInvasionArrow` |
| supply: not lend-lease, not trade, carrying supplies or fuel | `attackArrow` |
| anything else - trade, resources | `moveArrow` |

`arrows.gfx`'s own `convoyArrow1` and `convoyArrow2` are never used; a mod that changes them changes nothing. `confirmed`
**Ours**: an enhanced game's own convoys are drawn with `convoyArrow1`, after all others (`ownconvoys.md`, section 7).

**The points**, in whole map pixels with y counting north, starting from the convoy's start province and taking each
province of its way in turn as the leg's end:

    A = the leg's start province's centre (its bounding box's), B = the end's
    a supply convoy: A and B each moved 3 right and 3 north                                    [exe]
    a land start before a sea end: A = the start's naval base position                         [mod: map/positions.txt]
    otherwise a sea start before a land end: B = the end's naval base position
    add A
    where A and B are more than half the map's width apart, the leg crosses the east-west edge:
        B' = B moved a map's width towards A
        d  = a quarter of (B' - A), each axis cut towards nought                               [exe]
        add B', add B' + d - and that piece ends; the next starts with B + d
    on the last leg: add B, add B + a quarter of (B - A), each axis cut towards nought

So a supply convoy runs 3 pixels beside a resource convoy on the same way, its harbour ends excepted: the shift is not
applied to a naval base. A leg between two land provinces (a canal) or two sea zones uses the two centres. `confirmed`

**The band** is the unit arrow's (`movement.md`, section 7): a Catmull-Rom curve through the points, 4 map units wide,
**fully filled** - drawn as a way already walked. **No point is added beyond the ends**, as the unit's own arrow has: the
first and last points only shape the curve, so **the band runs from the first province of the way to the convoy's end**.
The quarter-leg point beyond the end is what turns the head into the harbour. The constructor's filter applies: a point
within a tenth of the next on both axes is left out, and the next with it, but the first and last. `confirmed`

Each piece is drawn once, at the map's middle and a map's width to either side, as every arrow is.

**Under the buildings.** The original hangs each piece on a province's map anchor, depth-tested about half a unit over
the surface, and a naval base's picture stands over it - seen in the original by the user, the arrows
running under the naval base icons. Here the convoy arrows are a layer of their own beneath every building icon and the
naval mode's large naval bases, so the same picture covers them; the units' ways and the plan arrows stay over the
buildings.

**Ours**: which convoy wins where two overlap was not read - the height falls a tenth of a unit with each convoy. Here
they are drawn in the order made, a later one over an earlier. Whether the original's other map pictures - a province's
other buildings, the air mode's - also stand over a convoy arrow was not looked at; here they do, being in the same
layer.

## 3. When they are made again

Each frame in one of the two modes, after the hours due have run: the arrows are made again, all of them, **where fewer
are hung than are wanted** - the player's convoys and the lend-lease convoys he gives - **or where the player's convoys
have changed** since they were last made. Otherwise they stay as they are. `confirmed`

A change is what the original marks [exe]: a convoy made (any kind - by the upkeep of supply or resource convoys, the
convoy window, a trade, lend-lease); one taken away by the upkeep of supply or resource convoys; one taken away because a
lend-lease giver stopped; one cancelled. A country starts and a save loads with a change to show.

**Ours**: and where another country is looked through than they were made for, in a game watched or a playback;
and in the convoy mode once a day, so that its arrows are the convoys its tooltips name and points 1 and 2 of section 4 do not hold there.

**Ours**: the original keeps a flag on the country that the map clears. Here the simulation counts the changes
(`CCountry.ConvoyChanges`) and the map remembers whose arrows it last made and at which count - the same
answer, with nothing outside a step writing the game. The count is read by nothing in the game, kept in no save and in no
hash.

## 4. What looks wrong and is built so

1. **A way found again keeps its old arrow.** Finding a convoy's way again is not a change, so the arrow stays where the
   old way ran until something else changes or the mode is left and chosen again.
2. **A convoy taken away by the day's look** - one carrying a cancelled trade's money, one that lost an end, a trade
   convoy with no trade left - is not a change either: its arrow stays until the next.
3. **The first leg is not drawn.** Out of the starting harbour the band begins only at the first province of the way.
4. **After the map's edge the second piece starts a quarter-leg beyond the leg's end** and runs back to it.
5. **A last leg that crosses the edge overshoots across the map**: its quarter is taken of the leg unwrapped, more than an
   eighth of the map's width, the wrong way. It needs a port beside the edge.
6. **A convoy with no way has no arrow but is still counted**, so while it lasts the arrows are made again every frame.

Each has a line in `docs/enhanced.md`.

## 5. Not established

- Which of two overlapping arrows is in front (section 2, *Ours*).
- Whether the original leaves out an arrow whose anchor province is off the screen.

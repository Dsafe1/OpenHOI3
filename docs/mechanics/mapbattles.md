# Battles shown on the map

*Ours*, at the user's asking ("Some simple battle effects. Like exchanged fire between counters. On the map. So you
can tell that a battle is going on. The effects should have aura, change based on what's happening ... but also be very
optimized"). The original shows a battle by its marker alone (`combatview.md`, section 8). Where a mod's map look asks, in an
enhanced game alone, the ground between the counters shows it too: tracers and shells going to and fro, smoke, burning
vehicles; at sea two lines of ships; in the air a formation and its bombs, or fighters turning about each other. Without the
mod's block, and with the player's box off, nothing is drawn and nothing is worked out.

    openhoi_battle_effects = {          # in map_look of interface/openhoi/maplook.txt
        most = 24                       # so many fights at once at the most: the player's own first, then the largest in view
        light_day = 0.55                # how strong the fire's light is by day
        light_night = 1                 # and by night
        smoke = 1                       # how thick the smoke is
        paused = 0.7                    # what is left of the fires' light while the game is paused
        fire = { 1 0.56 0.20 }          # a flash and a flame
        glow = { 1 0.42 0.13 }          # what they throw on the ground
        own_tracer = { 1 0.80 0.42 }    # the player's side's tracers, and the other's
        enemy_tracer = { 1 0.36 0.20 }
        smoke_colour = { 0.30 0.29 0.28 }
        dust = { 0.55 0.47 0.36 }       # the earth a shell throws up
        water = { 0.92 0.97 1 }         # water thrown up and churned, and the light on a ship's and an aeroplane's rim
    }

Every figure may be left out, and a theme's `map_look` may write any of them again (`mapdraw.md`, section 9).

## 1. Which fights

`CBattleScenes.Read`, asked where the markers are worked out and at no other time: the state is never read by a frame.

**The measure: a battle's effect tells the player nothing the rest of the interface does not tell him at the same hour.** One
rule says which battles he is shown and what of them, `CBattleSight` (tested in `BattleKnowledgeTests`).

- **His own**: on land the battles that have their marker, from the fourth hour and until the battle ends, also when his last unit has
  left it, as the marker does. A battle at sea, one in the air and a bombing have no marker in the original; one shows from its first
  round, with which its message comes, and as long as he is still in it (`CCombatSide.Standing`), as his outliner and his units'
  panels have it. Who holds a province whose ground is bombed is in it with nobody there: he is told by `BOMBUS`.
- **His friends'** (the user: "you can see your faction battle right?"): of a country he shares what he sees with -
  his faction's, an ally by pact, his puppet or his master (`CProvinceIntel.SharesIntel`) - **where he sees the province**, which is a
  level of 2 or more, the one at which the fog of war lifts and an enemy's counter is drawn; on land from the fourth hour too. At
  sea the simulation shares nothing of what an ally's fleet sees, so an ally's sea battle shows only where the player's own ships or
  radar see it. A country on his side of a war without a pact is no friend here.
- **Nobody else's**: strangers', the enemy's with others, in sight or not; none where no country is looked through.
- **In a game watched** (`observer.md`, section 4) every battle is shown as his own is, whichever country is looked through: it hides
  nothing, and every land battle has its marker there too.
- **No raid on a convoy.** It is fought within its hour and on no list, and its own messages tell of it.

| | in his own battle | where else he reads it | in a friend's |
| --- | --- | --- | --- |
| where each side stands | every unit's province | the window's `location`; the marker, half way between them | units whose counter is drawn for him; with none of a side, no fight is shown |
| how large | every brigade, ship and wing of both sides, reserves too | the message, the row's tooltip, the window's lists | what a counter's tooltip counts (level 6), one for a counter it does not count, nothing for one that says "unknown"; with nothing known, a middling size |
| who is winning | the attacker's share | the window's bar and the marker | the share where he is shown the strength of every unit of both sides (level 8); otherwise both sides fire evenly |
| artillery and armour | every brigade of a unit whose counter's tooltip counts them (level 6); of one known less the one type its counter shows; nothing of "unknown" | the counter and its tooltip | the same |

- **A land battle is shown once for each province it is attacked from**, three at the most, each between the attackers' counters
  there and the defenders'.
- What is taken of it: the attacker's share; its size, by the brigades, ships or wings, of a bombing the bombers'; how
  much of it is artillery (a type whose `unit_group` or name says so) and armour (`is_armor`), a third being the whole; and whose
  side the player, or his friend, is on - all of it as the table has it.
- A bombing of a province with nobody in it falls on the point its units would stand at.

## 2. What it tells

- **Who is winning.** The stronger side fires more often and its salvos are longer and heavier; its shells fall close about the
  enemy's counter, where the weaker side's fall short. The line where the two meet - its smoke, one fire always on it - moves
  towards the loser, and vehicles burn about his counter once a side has some two thirds.
- **Who fights.** Without artillery the bursts are a mortar's, smaller and fewer; with armour one of the three guns fires single
  heavy rounds with a flash of their own. A large battle fires more and draws breath less: **a fight has lulls of three
  seconds**, a small one more often, and never two of them running.
- **A landing** has nothing burning on the open water it comes over, and the defenders' shells throw up water about it.
- **Its end.** No shot more; what burns goes out and the last smoke drifts off, nine seconds in all.
- **Bombers** cross the province in a vee, three to seven, their shadows on the ground, and the stick of their bombs walks over it
  behind them; a raid every fourteen seconds. **Fighters** turn about each other in pairs, one on the other's tail, with their
  trails behind them. **A raid or a fight in the air that is over in the game flies on to its end**: four hours are over in
  a moment at a high speed, and would never be seen.
- **At sea** two lines of three ships turn slowly about the counters, a pale rim and a pale wake to each so that they are seen on a dark
  sea; long flashes whose light lies far out over the water, and columns of water about the ship fired at;
  a hit is a burst, and once a side has some two thirds the other's largest ship burns under its smoke. Aircraft have the
  same pale rim where a third or more of what lies about is sea, at an island too. Ships bombed in their port are shown as the port bombed. The lines are drawn no wider than there is water about them, and with too little none is: the
  flashes and the splashes alone (`CBattleScenes.RoomAt`).
- **Night and day** by the map's own sun (`mapdraw.md`, section 9): at night the light on the ground is strong and the smoke
  dark, by day the dust and the smoke's shadows carry it.
- **Paused, a battle holds its breath**: within three quarters of a second the shots' clock all but stops and their light
  goes out; the smoke hangs, hardly moving, and the fires smoulder. A game loaded paused shows it so from the first frame.
- **At the top speed it is as calm as ever.** Nothing goes by the hours: the battle's figures come to their new values over a
  second or so.

## 3. How it is made

- **The rules** are `CBattleStage` and `CBattleLane`, tested in `BattleEffectsTests`: the fights there are, eased, ended and let go;
  the two clocks, the shots' and the smoke's; which are in view. No chance is drawn of the game's: a fight's seed is made of its
  provinces, and every shot's figures of that seed, the shot's number and the clock's turn - in the shader.
- **The drawing** is `CBattleEffects` with `MapBattle.gdshader`: one `MultiMesh` of quads, 118 to a fight, drawn in one call. A
  quad's number says what it is - the third round of the second gun - and the vertex shader works out from the fight's four
  vectors and the clock where it is, how large and how bright, or that it is nothing now. The quads of a fight are in the
  order drawn: smoke, then light. The colour is given multiplied by its cover, so that smoke covers and light adds in one call.
- **A battle lies on the ground as if painted there.** Every place, length and width is in map pixels and asks neither the zoom nor the
  lean: `vertex()` alone takes the finished corner of a quad through the map's camera (`on_screen`), so zooming and leaning bring
  a battle nearer or take it farther and nothing else. What stands or flies over the ground is drawn a fixed way north of its foot,
  not through the camera's perspective, in which it slid over the provinces as one zoomed. *At first things shrank less than the
  map from farther out and the fighting spread by pixels of the screen, so that a battle breathed with the zoom (the user: "They
  don't stay constant on the provinces, but zooming they widen or shorten it's weird").* The sizes are chosen once, for the heights
  one plays at (`GROWN`, `FLOWN`); the fighting spreads 10 to 14 map pixels to either side, and two counters more than 26 apart fight about
  their marker. **The zoom says only how strong things are**: smoke, tracers, ships and aircraft go evenly as the camera rises, the light
  last, so that from far out a battle is a flicker. A line that would be thinner than a pixel is drawn a pixel wide and as much
  fainter. `BattleGroundTests` holds the shader's text to this.
- **Under the names, the counters and the markers**, over the ground: nothing of it covers any of them.
- **The smoke, the foam and the flames** are cut from one picture of 256 by 256 made by `CSmokeNoise` on a worker as the
  map is. No picture of anybody's is used.
- **It is the client's alone**: no command, no save, no hash and nothing between machines knows of it, and it goes on while the
  hours run beside the frame.
- **Made ready while a game opens**: the quads, the picture and the shader, drawn for one frame with nothing to see, so that the first
  battle of a game does not hold the frame it appears in.

The battles of his friends have a box of their own, `openhoi_allied_battles_checkbox`, for these and for their markers (`combatview.md`, section 8).

The player's box is `openhoi_battle_effects_checkbox` in the window `openhoi_controls_options`, kept as `battle_effects` in
`openhoi_settings.txt` (`gameoptions.md`, section 3). What it costs: `performance.md`, section 53.

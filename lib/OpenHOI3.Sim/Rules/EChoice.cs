namespace OpenHOI3.Sim.Rules;

/// <summary>
/// A rule of the enhanced mode that is a mod's choice and no fix: nothing of the original's is wrong where it differs, so
/// an enhanced game plays the original's rule unless its mod names the choice under <c>with</c> in
/// <c>common/openhoi_enhanced.txt</c> - the other way round from an <see cref="EFix"/>, which is on unless the mod names
/// it under <c>without</c>. A yes or no alone: a figure a mod chooses is a define. <c>docs/enhanced.md</c>,
/// <i>The shape</i>.
/// </summary>
public enum EChoice
{
	/// <summary>
	/// The AI lends no unit: one country's AI gives no expeditionary force to another's, and still gives a loaned one
	/// back. The original's AI lends (<c>docs/mechanics/agents.md</c>, section 10.5).
	/// </summary>
	AiLendsNoUnits,

	/// <summary>
	/// A division of exactly one brigade takes no place under its commander, whose units an enhanced game's defines
	/// limit (<c>docs/mechanics/attaching.md</c>).
	/// </summary>
	LoneBrigadeTakesNoPlace,

	/// <summary>
	/// A month of peace hands none of a country's war exhaustion to its neutrality; the figure goes back to nought all
	/// the same. The original hands it over (<c>docs/mechanics/warexhaustion.md</c>, section 2).
	/// </summary>
	NoExhaustionToNeutrality,

	/// <summary>
	/// Each attacking submarine rolls the surprise of a battle at sea for itself, and only those that win have the bonus.
	/// The original rolls once a fleet for the whole side (<c>docs/mechanics/navalcombat.md</c>, section 3).
	/// </summary>
	SubSurprisePerShip,

	/// <summary>
	/// A country's <c>radar_efficiency</c> lengthens the reach of its radar stations, where the original reads it
	/// nowhere (<c>docs/mechanics/intelligence.md</c>, section 4).
	/// </summary>
	RadarEfficiency,

	/// <summary>
	/// A leader's <c>surprise_chance</c> is his side's chance, where it picks its tactic second, of taking the one
	/// that counters the other's outright (<c>docs/mechanics/landcombat.md</c>, section 11).
	/// </summary>
	TraitSurpriseChance,

	/// <summary>
	/// A finished building waiting to be placed may go in a province whether or not the country has researched it,
	/// every other test of the placing standing (<c>docs/mechanics/buildinglines.md</c>, section 6).
	/// </summary>
	PlaceUnresearchedBuilding,

	/// <summary>
	/// The two modifiers the original reads nowhere add to how well a country knows another, the figure one spy raises
	/// by a tenth: <c>offmap_political_intel</c> towards every country and <c>peace_offmap_intel</c> towards one it is
	/// not at war with. The rule is ours (<c>docs/mechanics/intelligence.md</c>, section 1).
	/// </summary>
	MinisterIntel,

	/// <summary>
	/// The next song is drawn among those that may play, each as likely as its chance, where the original takes the
	/// heaviest of chance times a roll of five to nine, so that a factor of 2 beats every factor of 1 outright
	/// (<c>docs/mechanics/music.md</c>, section 2.2). Nothing of the game hangs on it.
	/// </summary>
	WeightedSongs,

	/// <summary>
	/// With Ctrl held, the confirmation of the leader window's "remove all" takes the leaders off the selected units
	/// alone, a command a unit, and off nobody where none of them has one (<c>docs/mechanics/leaders.md</c>,
	/// section 12). Changes which orders a player can give at once.
	/// </summary>
	CtrlUnassignSelected,

	/// <summary>
	/// The AI's line ships what it cannot walk: a division it would send or pull to a short position in an area of the
	/// theatre cut off by land is given the area's sealift target and left to the sealift, only as many as the area's
	/// harbours can feed, and each area's sealift need is at least what its positions want. The original fills an area only
	/// up to its need while the line fills its positions only by land, so an area cut off by land - Germany's East Prussia
	/// behind the Polish corridor - stays short (docs/mechanics/moving.md, sections 7.3 and 15).
	/// </summary>
	SealiftLineNeed,

	/// <summary>
	/// The sea a battle is fought on counts for each ship: the terrain's own <c>attack</c> and the ship's for that
	/// terrain on the ship's attack, their <c>defence</c> on its defence, whichever side it is on. The original asks the
	/// terrain in a land battle alone, so a ship's <c>arctic_sea = { attack = -0.25 defence = -0.1 }</c> and a naval
	/// technology's does nothing in a fight. A ship's defence is read by nothing without <see cref="SeaDefenceCounts"/>
	/// (<c>docs/mechanics/navalcombat.md</c>, section 3).
	/// </summary>
	SeaTerrainCombat,

	/// <summary>
	/// A ship's defence counts in a battle at sea as a unit's does on land: the whole part of its <c>sea_defence</c>, by
	/// what the hour makes of its defence, is how many shots it can meet that hour, each avoided at the better chance,
	/// where the original loads the figure, works the hour's defence out and reads neither
	/// (<c>docs/mechanics/navalcombat.md</c>, section 5).
	/// </summary>
	SeaDefenceCounts,

	/// <summary>
	/// A block of land short of garrisons takes them from another by sea: where none of its own ground is left to mark, the
	/// best division another block has spare - one dropped as surplus there, or any not kept as a garrison - is marked and
	/// given the block's sealift target, and the sealift ships it; on its way it counts as the block's garrison, and is
	/// not released as surplus nor sent anywhere on its own ground; it keeps its garrison mark aboard and ashore, and
	/// the sealift fills no area with a marked garrison. A block short by its own garrison targets takes so; the
	/// garrisons a theatre has beyond its targets, which the split counts for the block of its largest area, are
	/// brought there by sea only where that is home - the theatre holds the capital and the block is the capital's -
	/// and are left where they stand anywhere else; and none is shipped in for a garrison the count leaves out for a
	/// while that has not gone - one the invasion planner holds for a day. The original marks a block's garrisons only from
	/// divisions standing in it or bound there by land, so those a vanished front leaves on an island stay for good -
	/// Northern Ireland keeping 35 against the 5 its garrisons want while Great Britain lacks 43
	/// (docs/mechanics/moving.md, section 7.2).
	/// </summary>
	GarrisonsBySea,

	/// <summary>
	/// The cold in a land battle counts from <c>LANDLOWTEMPERATURETHRESHOLD</c>: a twentieth of how far below it the
	/// temperature is, by <c>LANDLOWTEMPERATUREIMPACT</c>, so it starts at nought at the threshold, above nought or below.
	/// The original takes a twentieth of the threshold and the temperature added and turned about, so a threshold below
	/// nought starts with a step - twice the threshold's twentieth - and one above nought is a bonus to the attack from
	/// the threshold turned about up to the threshold (docs/mechanics/landcombat.md, section 4).
	/// </summary>
	LandColdFromThreshold,

	/// <summary>
	/// The heat in a land battle grows with the temperature as the mended cold does: a twentieth of how far above
	/// <c>LANDHIGHTEMPERATURETHRESHOLD</c> the temperature is, by <c>LANDHIGHTEMPERATUREIMPACT</c>. The original takes the
	/// define whole at any temperature above the threshold (docs/mechanics/landcombat.md, section 4).
	/// </summary>
	LandHeatByDegrees,

	/// <summary>
	/// A wing's defence counts in an air battle as a unit's does on land: the whole part of its <c>air_defence</c>, by
	/// what the hour makes of it, is how many shots it can meet that hour, each avoided at the better chance, where the
	/// original works the defence out and reads it nowhere (<c>docs/mechanics/aircombat.md</c>, section 8).
	/// </summary>
	AirDefenceCounts,

	/// <summary>
	/// A ship type's <c>extra_amphibious_defence</c> counts: the fleet's table for a landing brigade's kind is its
	/// ships' own added up, where the original asks a table that is always empty. And a landing with no invasion
	/// defence has the define's penalty exactly, where the original's is a hundredth worse
	/// (<c>docs/mechanics/transport.md</c>, section 9).
	/// </summary>
	AmphibiousDefence,

	/// <summary>
	/// The south has seasons: a province's latitude is how far it lies from the map's middle either way, where the
	/// original's is nought everywhere south of it - so the south takes the season table's own southern column, the
	/// cold of its high latitudes and days that lengthen and shorten (<c>docs/mechanics/weather.md</c>, section 1).
	/// </summary>
	SouthernSeasons,

	/// <summary>
	/// The seasons turn along a curve, not in the original's five steps: a province's temperature is drawn from its
	/// summer's to its winter's along the year, warmest on 15 July and coldest on 15 January, eased at both ends, and the
	/// night's fall from two degrees to five with it - so that it never jumps on the day a season begins. The original's
	/// base and the cold of its high latitudes stay; a province with no season in the original keeps none. A climate of the
	/// mod's <c>map/openhoi_climates.txt</c> rides the same curve with or without it (<c>docs/mechanics/weather.md</c>,
	/// section 1a).
	/// </summary>
	SmoothSeasons,

	/// <summary>
	/// A rising never frees a country of itself: a rebel faction's month never grants its independence. The original, once
	/// the land wanted has been held its <c>defect_delay</c>, frees the country fifteen times in a hundred each month, with
	/// a revolutionary war on each owner - BlackICE's Indochina freed from France in July 1937 - which the user found makes
	/// no sense for the period. A mod's <c>release_vassal = REB</c> still frees one (docs/mechanics/rebels.md, section 12).
	/// </summary>
	NoRebelIndependence,

	/// <summary>
	/// An air reserve that moves its unit to another airfield costs the unit half its wings' organisation on arrival, as
	/// a change of base does; the original's reserve moves it for nothing (docs/mechanics/fleetsandair.md, section 5.1).
	/// </summary>
	AirReserveRebase,

	/// <summary>
	/// The simplified terrain map mode colours the sea by its terrain, as it colours the land
	/// (<c>docs/mechanics/mapmodes.md</c>, section 6). Display only: it moves no figure of a game.
	/// </summary>
	SimplifiedTerrainSea,

	/// <summary>
	/// Land in no supply area cut off from its side's areas is one block, looked at once a week - at the original's own
	/// weekly hour for the AI agents' areas - where the original's hourly rule keeps it, and handed over whole to an
	/// enemy around it whose land is anchored to its side's areas, between two or more the one holding the most. The
	/// original's rule, which runs every hour with the choice too, keeps such land for good where two enemies hold the
	/// land around it or a friend's land in no area is beside it, and no army can take it: BlackICE's Ghat kept the
	/// Italian Social Republic from capitulating for over a decade. A rule of ours and no mending of the original's: a
	/// holder's own hinterland goes by it too, once the front cuts it off (docs/mechanics/war.md, section 11).
	/// </summary>
	StrandedLandBlocks,

	/// <summary>
	/// A fleet with submarines may start a battle with any fleet it finds, however many screens that fleet has. The
	/// original's holds it off a fleet with more screens than its submarines over
	/// <c>OPENHOI_SUB_ATTACK_SUBS_PER_SCREEN</c>, three, so a pack is nearly always the one found
	/// (<c>docs/mechanics/navalcombat.md</c>, section 1). A rule of ours and no mending of the original's.
	/// </summary>
	SubsIgnoreScreens,

	/// <summary>
	/// A fleet's or an air unit's strength tooltip lists every ship or wing, those at their most too, under the mod's
	/// <c>OPENHOI_UW_FOLLOWING_UNITS</c>; the original lists only those short of their most, under
	/// <c>UW_FOLLOWING_HURT</c>, and says <c>UW_ALL_FIT</c> where none is (<c>docs/mechanics/unitpanel.md</c>, section
	/// 10). Display only: it moves no figure of a game.
	/// </summary>
	StrengthListsAll,

	/// <summary>
	/// The outliner's fleets and air units stand in the order of battle as its land units do: each section begins at the
	/// top-level units and shows only those with a fleet, or an air unit, somewhere under them, and under those only the
	/// commands that lead to one. The original lists every fleet and air unit by itself, whoever commands it
	/// (<c>docs/mechanics/outliner.md</c>, section 2.1). Display only: it moves no figure of a game.
	/// </summary>
	OutlinerHierarchy,

	/// <summary>
	/// The AI keeps the divisions of a corps together. So far the half that keeps them under one corps: the ladder of
	/// commands takes a division from its corps only where it has plainly lost it, and a theatre gives another whole corps
	/// before single divisions; the sectors of the front are not built. The original asks a commander's radio alone and
	/// gives division by division (<c>docs/mechanics/sectors.md</c>, section 6).
	/// </summary>
	FrontSectors,

	/// <summary>
	/// The sound of a battle ends as the battle's window is closed; the original plays the one it has begun to its end,
	/// which in a mod with long sounds is most of a minute (<c>docs/mechanics/sound.md</c>, section 8). Heard only: it
	/// moves no figure of a game.
	/// </summary>
	BattleSoundStops,

	/// <summary>
	/// A fleet with a carrier keeps its distance in a battle at sea: it opens the range by what its slowest ship is faster
	/// than the enemy, and is caught by what it is slower. The original's stands where it is
	/// (<c>docs/mechanics/navalcombat.md</c>, section 5.2). A rule of ours.
	/// </summary>
	CarriersKeepDistance,

	/// <summary>
	/// The side whose surface ships are faster on average has a positioning bonus at sea, submarines left out
	/// (<c>docs/mechanics/navalcombat.md</c>, section 5.2). A rule of ours.
	/// </summary>
	SpeedPositioning,

	/// <summary>
	/// Ships fight by their kind at sea: a screen whose torpedoes are spent pulls back, a capital ship holds its own share
	/// of its reach, and enough screens keep a carrier from the enemy's guns and torpedoes
	/// (<c>docs/mechanics/navalcombat.md</c>, section 5.2). A rule of ours.
	/// </summary>
	NavalRoles,

	/// <summary>
	/// A ship loses speed with the strength it has lost (<c>docs/mechanics/navalcombat.md</c>, section 5.2). A rule of ours.
	/// </summary>
	DamageSlowsShips,

	/// <summary>
	/// A battle at sea starts nearer at night, unless radar sees, and in the rain (<c>docs/mechanics/navalcombat.md</c>,
	/// section 5.2). A rule of ours.
	/// </summary>
	SightingSetsDistance,

	/// <summary>
	/// A submarine that won its surprise torpedoes any ship within their range of itself, the target's distance not
	/// counted, while the surprise holds (<c>docs/mechanics/navalcombat.md</c>, section 5.2). A rule of ours.
	/// </summary>
	SubAmbush,

	/// <summary>
	/// The dates of the orders windows are quicker to set: an arrow with Alt, Ctrl or Shift held moves its date by 5, 10 or
	/// 100, the mouse wheel over a date turns the figure under the pointer, and in the air window either clears
	/// "continuous". The original's arrows move by one, and are switched off while "continuous" is ticked
	/// (<c>docs/mechanics/fleetsandair.md</c>, section 4). Changes how a date is chosen, not what an order does with it.
	/// </summary>
	QuickMissionDates,

	/// <summary>
	/// A port strike from carriers the bombed country does not see may take the port by surprise, as a strike on ships at
	/// sea may (<c>docs/mechanics/bombing.md</c>, section 9). The original never rolls it over a port. A rule of ours.
	/// </summary>
	PortStrikeSurprise,
}

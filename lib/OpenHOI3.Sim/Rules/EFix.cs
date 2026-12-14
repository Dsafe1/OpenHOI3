namespace OpenHOI3.Sim.Rules;

/// <summary>
/// A fault of the original's that the enhanced mode mends: on in an enhanced game unless the mod names it as one it does
/// not want (<c>docs/enhanced.md</c>, <i>The shape</i>). One is added here when a candidate of that file is taken up,
/// with its name in <see cref="CFixes"/> and a test for each arm.
/// </summary>
public enum EFix
{
	/// <summary>A minister's <c>decay</c> counts beside the technologies' (<c>docs/mechanics/research.md</c>, section 6).</summary>
	MinisterTechDecay,

	/// <summary>
	/// The simplified terrain map mode colours the sea by its terrain, as it colours the land
	/// (<c>docs/mechanics/mapmodes.md</c>, section 6). Display only: it moves no figure of a game.
	/// </summary>
	SimplifiedTerrainSea,

	/// <summary>
	/// A country-level <c>ic</c> modifier counts, as off-map IC: a country's IC is its provinces' sum and that figure
	/// (<c>docs/mechanics/ic.md</c>, section 3).
	/// </summary>
	OffmapIc,

	/// <summary>
	/// Screens that the original writes once and leaves are written again as the game moves: the province view, the
	/// technology panel, a diplomacy row's threat, name and flag, the list of trades and a fleet's list of what it
	/// carries (<c>docs/enhanced.md</c>, <i>Interface</i>). Display only.
	/// </summary>
	FreshScreens,

	/// <summary>
	/// Closing the in-game menu starts the clock again where the menu stopped it, whichever of its windows was opened
	/// meanwhile (<c>docs/mechanics/ingamemenu.md</c>, section 2).
	/// </summary>
	MenuResumes,

	/// <summary>A tooltip is kept off the left and the top of the screen too (<c>docs/mechanics/tooltips.md</c>, section 8). Display only.</summary>
	TooltipsOnScreen,

	/// <summary>
	/// Figures the original shows wrongly are shown as they are: a fleet's positioning penalty, a share with nothing
	/// needed, a fleet's hourly regain of organisation at sea, tribute sent to a master, a leader's share at the
	/// table's last skill, a terrain's own attrition in the designer's line, and the air's and the navy's supplies, fuel
	/// and need each under its own name in the Statistics' pies of all units, and a consumer goods need below nought
	/// counted as nought in the wasted IC (<c>docs/enhanced.md</c>, <i>Interface</i>). Display only. It wrote attrition times a hundred until 2026-11-27, which was wrong.
	/// </summary>
	ShownFigures,

	/// <summary>
	/// A new unit's number takes the ending of its last two digits: 111th, 112th and 113th, where the original spares
	/// only 11, 12 and 13 (<c>docs/mechanics/builders.md</c>, section 8). Changes the names of units made.
	/// </summary>
	UnitOrdinals,

	/// <summary>
	/// With several air units selected the orders window offers the missions every one of them may fly, as it does
	/// for several fleets; the original offers the first unit's and gives them to all
	/// (<c>docs/mechanics/selection.md</c>, section 6). Changes which orders a player can give at once.
	/// </summary>
	AirOrdersForAll,

	/// <summary>
	/// In a province's history and a file of units, a key whose <c>=</c> is missing takes the word after it as its
	/// value, where the original gives it the value of the pair before (<c>docs/mechanics/clausewitz.md</c>, section
	/// 2). Asked of the folders as a game's files are read.
	/// </summary>
	KeyWithoutEquals,

	/// <summary>
	/// A unit type's figure of more than three decimals is cut to three, as every other figure is, where the original
	/// reads it ten times or more too large (<c>docs/mechanics/units.md</c>, section 2). Asked of the folders as the
	/// unit types and technologies are read.
	/// </summary>
	UnitFigureDecimals,

	/// <summary>
	/// A province's yield of fuel is scaled by its holder's <c>global_fuel</c> and of money by <c>global_money</c>,
	/// which the original has the wrong way round (<c>docs/mechanics/resources.md</c>, section 3).
	/// </summary>
	YieldModifiers,

	/// <summary>
	/// A technology's <c>repair_cost_multiplier</c> for a unit type is added with its other figures, where the
	/// original leaves it out of the sum (<c>docs/mechanics/units.md</c>, section 2). Asked of the folders as the
	/// technologies are read.
	/// </summary>
	TechRepairCost,

	/// <summary>
	/// A leader's <c>dissent_impact</c> scales what dissent costs his unit at sea, in the air and under bombs as it
	/// does on land (<c>docs/mechanics/leaders.md</c>, section 10).
	/// </summary>
	TraitDissentImpact,

	/// <summary>
	/// A raid on a convoy counts the hours its raider's leader banked in it towards his traits, as the end of any
	/// battle does (<c>docs/mechanics/leaders.md</c>, section 11).
	/// </summary>
	RaidTraitHours,

	/// <summary>
	/// A leader's <c>fort_defence</c> counts for a unit defending a province with a fort, where the original reaches
	/// it only for an attacker (<c>docs/mechanics/landcombat.md</c>, section 4).
	/// </summary>
	TraitFortDefence,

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
	/// A historical model that asks for a level above the one held loses to every model that does not, where the
	/// original counts a level too many as it counts one too few (<c>docs/mechanics/units.md</c>, section 5). Display
	/// only: which model a type to build and a brigade are shown as.
	/// </summary>
	HistoricalModelChoice,

	/// <summary>
	/// A queued brigade's <c>historical_model</c> gives a level for every technology of its type, nought for one the
	/// model does not name, so none lands on the technology before it (<c>docs/mechanics/buildqueue.md</c>, section 5).
	/// </summary>
	QueuedHistoricalModel,

	/// <summary>
	/// A finished building waiting to be placed may go in a province whether or not the country has researched it,
	/// every other test of the placing standing (<c>docs/mechanics/buildinglines.md</c>, section 6).
	/// </summary>
	PlaceUnresearchedBuilding,

	/// <summary>
	/// A land leader an order of battle puts on a land unit of his own country takes the rank of that unit's level and
	/// is put in service (<c>docs/mechanics/leaders.md</c>, section 5).
	/// </summary>
	OobLeaderRanks,

	/// <summary>
	/// A leader put in service on the day his history first gives him a rank takes the rank that line names, where the
	/// original gives him rank 1 (<c>docs/mechanics/leaders.md</c>, section 5).
	/// </summary>
	HistoryLeaderRanks,

	/// <summary>
	/// A save keeps each country's candidate events, so a loaded game asks them from its first day, where the
	/// original's has none until its month turns (<c>docs/mechanics/events.md</c>, section 1).
	/// </summary>
	SavedEventCandidates,

	/// <summary>
	/// With Ctrl held, the confirmation of the leader window's "remove all" takes the leaders off the selected units
	/// alone, a command a unit, and off nobody where none of them has one (<c>docs/mechanics/leaders.md</c>,
	/// section 12). Changes which orders a player can give at once.
	/// </summary>
	CtrlUnassignSelected,

	/// <summary>
	/// A tooltip with more lines than the screen is high shows as many as fit and is moved through with Alt and the
	/// wheel or the arrow keys, where the original lets it run off the screen (<c>docs/mechanics/tooltips.md</c>,
	/// section 8). Display only.
	/// </summary>
	TooltipScroll,

	/// <summary>
	/// The AI joins a small air group to another only where no wing of the two together breaks the mix its own split
	/// goes by. The original's merge has no rule for a type that is none of its eight, so with a mod's own air types
	/// it joins a wing to a group - a mod's light bomber to strategic bombers - that the split takes it out of the
	/// hour after, and the two go round for the whole game (<c>docs/mechanics/agents.md</c>, section 5.3).
	/// </summary>
	AirRegroupAgrees,

	/// <summary>
	/// A payment on a debt comes off the debt, the last one being what is left, and the day's figure is at least a
	/// thousandth, so a debt is paid off - where the original never lowers it and never pays one under 18.250
	/// (<c>docs/mechanics/aid.md</c>, section 1).
	/// </summary>
	DebtRepaid,

	/// <summary>
	/// Revoking another's leave to run a debt charges the one who revokes, the creditor, and its message names the
	/// creditor to the debtor - where the original charges the debtor and names him to himself
	/// (<c>docs/mechanics/aid.md</c>, section 1).
	/// </summary>
	DebtRevokeCost,

	/// <summary>
	/// A lend-lease receiver whose share of the day is more than the giver's stockpile pays for is given what it does
	/// pay for, where the original gives it nothing that day (<c>docs/mechanics/aid.md</c>, section 3).
	/// </summary>
	LendLeasePartial,

	/// <summary>
	/// Each side of a land battle picks its tactic with its own leader's aggressiveness, and with none where it has no
	/// leader - where the original gives the attacker's pick the defender's leader's and the defender's nothing
	/// (<c>docs/mechanics/landcombat.md</c>, section 11).
	/// </summary>
	TacticAggressiveness,

	/// <summary>
	/// A ship at sea that takes one of its own side for the enemy shoots at the ship its roll points to, where the
	/// original's walk never stops and ends on the last ship of the side's last fleet
	/// (<c>docs/mechanics/navalcombat.md</c>, section 4).
	/// </summary>
	FriendlyFireTarget,

	/// <summary>
	/// The condition <c>has_combined_arms</c> of a tactic's or a gainable trait's trigger asks what was written after
	/// it, so that <c>= no</c> holds where no unit has combined arms - where the original reads nothing after the key
	/// (<c>docs/mechanics/leaders.md</c>, oddity 17).
	/// </summary>
	CombinedArmsCondition,

	/// <summary>
	/// A strategic redeployment draws its unit's attack delay once, as the unit arrives, and on the way holds it at the
	/// one with no roll in it, so that one cut short still leaves a delay - where the original starts it
	/// afresh every hour of the way with a draw of the generator each time (<c>docs/mechanics/landorders.md</c>,
	/// section 8).
	/// </summary>
	RedeployDelayOnce,

	/// <summary>
	/// Interdiction flies at the province of its list where the most of the enemy is on the move, and with no enemy in
	/// any of them at one of them by a draw, where the original takes the last province its country sees into whoever
	/// is there (<c>docs/mechanics/bombing.md</c>, section 2).
	/// </summary>
	InterdictionTarget,

	/// <summary>
	/// A unit raiding convoys from the air waits at its base until its hours to the next try are no more than the
	/// flight out takes, where the original's flies out again at once and finds its hours not run every other time
	/// (<c>docs/mechanics/navalmissions.md</c>, section 8.1).
	/// </summary>
	AirRaidWaits,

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
	/// The command that sets an occupation policy asks the policy's <c>allow</c>, as the button does, and at a change
	/// of a country's wars the policy it holds towards a country it is not at war with goes back to none - where the
	/// original's command tests nothing and a policy outlives the war and the peace
	/// (<c>docs/mechanics/occupation.md</c>, <i>What looks wrong</i>).
	/// </summary>
	OccupationPolicyChecked,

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
	/// A wing's defence counts in an air battle as a unit's does on land: the whole part of its <c>air_defence</c>, by
	/// what the hour makes of it, is how many shots it can meet that hour, each avoided at the better chance, where the
	/// original works the defence out and reads it nowhere (<c>docs/mechanics/aircombat.md</c>, section 8).
	/// </summary>
	AirDefenceCounts,

	/// <summary>
	/// A message's text on the map lives by the second and not by the frame: as long on every machine as the original's
	/// at sixty frames a second, and still shorter the faster the game runs (<c>docs/mechanics/messages.md</c>, section
	/// 6). Display only.
	/// </summary>
	MapTextByTime,

	/// <summary>
	/// A country in no faction keeps a front against a neighbour whose alignment is far from its own by the real
	/// distance on the triangle, the x and the y difference; the original's test squares the x difference twice and
	/// never reads the y (docs/mechanics/theatres.md, section 4.4).
	/// </summary>
	TheatreAlignmentDistance,

	/// <summary>
	/// The AI's daylight for a mission it flies till sunset is counted from its base's own hour, by how far east the
	/// base lies, as night is told for a battle; the original sets its sunset against the game's one clock, the same
	/// hours from Lisbon to Vladivostok (docs/mechanics/moving.md, section 17.4).
	/// </summary>
	AiAirLocalSunset,

	/// <summary>
	/// The AI's figure for a unit standing in a province beside a country it may fight adds its attack and movement on
	/// that neighbour's ground, the best of several such neighbours; the original reads the province's own terrain a
	/// second time (docs/mechanics/moving.md, section 11.3).
	/// </summary>
	AiTerrainNeighbour,

	/// <summary>
	/// The AI's rating of a unit as a garrison is its brigades' score alone, so what a unit is decides it and its
	/// losses do not; the original multiplies it by two less the unit's mean strength share, so a worn unit rates up to
	/// twice as high and is held back from an attack it would join at full strength (docs/mechanics/moving.md, section
	/// 11.3).
	/// </summary>
	GarrisonRating,

	/// <summary>
	/// A land unit aboard an air unit that is given a way gets off first, as getting off does, and is given none while
	/// its air unit is in the air; the original's march asks nothing of the plane, so the unit walks off still on its
	/// list and pointing at it - as the AI's paradrop planner marches a passenger to its staging base
	/// (docs/mechanics/moving.md, section 9.1; transport.md, section 13.3).
	/// </summary>
	PlanePassengerMarch,

	/// <summary>
	/// The AI's odds of an attack count the toughness of a unit no battle is working out by the defence product the
	/// battle weighed would give it, made as the odds are asked; the original reads the product the unit's last battle
	/// hour left - nought for a unit that has never fought or was just loaded, stale for one whose battle is over. A
	/// unit in a battle keeps the battle's (docs/mechanics/moving.md, section 11.4).
	/// </summary>
	AiOddsFreshDefence,

	/// <summary>
	/// Taking back an allied objective strikes the asked country's record once no one is left in it, as the asker's own
	/// side does; the original strikes it while others are still in it - their askings lost on that side - and keeps it,
	/// empty, once none are, so the asked player's outliner, alert and map marker go on showing it
	/// (docs/mechanics/provinceview.md, section 6).
	/// </summary>
	AlliedObjectiveWithdraw,

	/// <summary>
	/// A country's tag spelled like one of the original's own words - <c>PHI</c> and <c>PAN</c>, read as <c>phi</c> and
	/// <c>pan</c> - is the country where a script names a scope, so <c>PHI = { ... }</c> runs; the original never takes such
	/// a word for a tag there, and the block does nothing (docs/mechanics/script.md, section 7). Asked of the folders as the
	/// script is read.
	/// </summary>
	TagsSpelledLikeWords,

	/// <summary>
	/// A tooltip that lists what makes up a province's figure lists its buildings too - each at what works of it, which
	/// the original adds to the province's modifier and never names - and the resource figure's ends with what its
	/// modifiers come to (docs/mechanics/provinceview.md, section 7). Display only.
	/// </summary>
	BuildingContributions,

	/// <summary>
	/// An air reserve that moves its unit to another airfield costs the unit half its wings' organisation on arrival, as
	/// a change of base does; the original's reserve moves it for nothing (docs/mechanics/fleetsandair.md, section 5.1).
	/// </summary>
	AirReserveRebase,

	/// <summary>
	/// The AI gives an air group of multi-role wings and nothing its missions go by an intercept, as it gives a group of
	/// interceptors; the original's sorting of its groups has no place for one, and it flies nothing
	/// (docs/mechanics/moving.md, section 17.4).
	/// </summary>
	MultiRoleIntercepts,

	/// <summary>
	/// A message's popup is kept on the screen: one whose place would cross the right or the bottom edge is moved back by
	/// what it crosses, where the original sets it at the screen's size less 10 and leaves nearly all of it off the screen;
	/// and one with more text than the screen is high shows the lines that fit and says how many it leaves out, where the
	/// original's grows past the screen, is put off it, and still takes Enter and Escape
	/// (<c>docs/mechanics/messages.md</c>, section 4). Display only.
	/// </summary>
	PopupsOnScreen,

	/// <summary>
	/// The AI's line ships what it cannot walk: a division it would send or pull to a short position in an area of the
	/// theatre cut off by land is given the area's sealift target and left to the sealift, only as many as the area's
	/// harbours can feed, and each area's sealift need is at least what its positions want. The original fills an area only
	/// up to its need while the line fills its positions only by land, so an area cut off by land - Germany's East Prussia
	/// behind the Polish corridor - stays short (docs/mechanics/moving.md, sections 7.3 and 15).
	/// </summary>
	SealiftLineNeed,

	/// <summary>
	/// A land unit standing at sea with no fleet or plane carrying it, going nowhere and in no battle, is taken out of the
	/// game in the day's pass. The original leaves it there for good: a file an event loads may put units at sea with a
	/// way ashore that is then shut - BlackICE's Dutch East Indies landing against a Netherlands still at peace - and
	/// they stand on the water, out of supply, to the end (docs/mechanics/transport.md, section 5).
	/// </summary>
	StrandedAtSea,

	/// <summary>
	/// A theatre short of divisions is given them from any distance: the donor's pick measures how far each candidate stands
	/// from the taker's fronts without a cap, and the farthest scores half the nearest rather than nought; a division that
	/// cannot walk to the taker's headquarters is given only where it weighs no more than all the country's transports
	/// carry - BlackICE's garrison detachments weigh 9020 against a transport ship's 120. The original
	/// caps the distance at 1000 and scores the farthest nought, so nothing further than 1000 from the fronts is ever given
	/// and an overseas theatre - France's Indochina against a rising - stays short for good
	/// (docs/mechanics/agents.md, section 10.2).
	/// </summary>
	BalanceAnyDistance,

	/// <summary>
	/// Once a day, every province a country the AI runs owns and the rebels hold is answered again as though just lost: its
	/// agents send units in by the plain way, an empty province wanting one brigade, and a unit already bound for enemy land
	/// left on its way. A province of one level of infrastructure is still never answered: no land unit may enter it. The
	/// original answers a rising only at the moment it takes the province, so units busy then, or retaking another province
	/// first, are never sent again - France's Indochina left two provinces to the rebels for thirteen months
	/// (docs/mechanics/moving.md, section 7.7).
	/// </summary>
	RebelsAnsweredDaily,

	/// <summary>
	/// The AI's sealift ships a unit on land only where all the country's transports together can lift it. The original
	/// lists any unit with a target for the sea, so one heavier than every transport - BlackICE's garrison detachment weighs
	/// 9020 against a ship's 120 - stays listed for good, and its theatre, shipping troops of its own, lends its transports
	/// to no other: France's Mediterranean theatre kept all but three of its transports from Indochina for a Corsican
	/// fortress division (docs/mechanics/moving.md, section 15; agents.md, section 10.4).
	/// </summary>
	SealiftLiftable,

	/// <summary>
	/// A rising never frees a country of itself: a rebel faction's month never grants its independence. The original, once
	/// the land wanted has been held its <c>defect_delay</c>, frees the country fifteen times in a hundred each month, with
	/// a revolutionary war on each owner - BlackICE's Indochina freed from France in July 1937 - which the user found makes
	/// no sense for the period. A mod's <c>release_vassal = REB</c> still frees one (docs/mechanics/rebels.md, section 12).
	/// </summary>
	NoRebelIndependence,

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
	/// A neighbour threatens the country, for the AI's land, by the country's own fear of it - its <c>threat</c> of the
	/// neighbour, with its antagonism where the original adds that - and only where the neighbour antagonises it back and is
	/// no friend of it. The original reads the neighbour's fear of the country instead: so a cold theatre's second chance
	/// takes a whole front against any small neighbour that fears it - Britain's Home Command lining the Irish border with
	/// fifty divisions - and a province beside such a neighbour counts its forts as near. Read in both places, the area of
	/// operations and the worth of a province (docs/mechanics/agents.md, sections 7.6 and 8.2).
	/// </summary>
	HostileThreat,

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
	/// The daily recall of land units left in a friend's land leaves alone one the AI is moving by sea: a unit holding a
	/// sealift target, where the country has transports at all, and a unit of an invasion's land force. The original
	/// recalls them like any other, so the recall and the sealift - or an invasion's gathering - send one unit two ways turn
	/// about, each order throwing away what the other's march had walked: fourteen American marine divisions stood at Stoke
	/// from September to November 1941, sent to Liverpool each evening and to Sunderland each noon, the first legs 57 and
	/// 107 hours. A trespasser is recalled as before (docs/mechanics/moving.md, section 13).
	/// </summary>
	RecallSparesShipped,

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
	/// Each <c>unit_deployment</c> block of a <c>load_oob</c> file takes numbers of its own, where a file writes one
	/// block many times over with the same pairs - BlackICE's <c>AI_CAG_buildup</c> files one air group twenty times:
	/// twenty units, wings and deployments, each its own number, that a command, the playthrough record and the Wiki
	/// can tell apart. With the original's rules a pair is numbered once for the whole file, so every copy holds the
	/// first's numbers, as in the original every copy holds the file's own pair (docs/mechanics/units.md, "A file of
	/// units as a game runs").
	/// </summary>
	OobBlockNumbers,

	/// <summary>
	/// The daily distribution of air units does not take a unit holding a tactical bomber to a war candidate's theatre
	/// that the plans' wants would give it back from the next day: the war-candidate move is passed over where the
	/// current theatre's want of the listed types the unit holds, less what the pass has moved to it, is more than 1 above
	/// the candidate's. The original asks the one move nothing of the other, so such a unit is handed between the two
	/// every day, and rebased each time, for as long as the candidate stands - a rising in France sending its bombers
	/// between Paris and Besançon, or France and Dakar (docs/mechanics/agents.md, section 10.3).
	/// </summary>
	BombersSettle,
}

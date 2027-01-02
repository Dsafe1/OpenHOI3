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
	/// counted as nought in the wasted IC (<c>docs/enhanced.md</c>, <i>Interface</i>). Display only. It wrote attrition times a hundred for a while, which was wrong.
	/// </summary>
	ShownFigures,

	/// <summary>
	/// A new unit's number takes the ending of its last two digits: 111th, 112th and 113th, where the original spares
	/// only 11, 12 and 13 (<c>docs/mechanics/builders.md</c>, section 8). Changes the names of units made.
	/// </summary>
	UnitOrdinals,

	/// <summary>
	/// With several air units selected the orders window greys a mission one of them would have no row for by itself, as
	/// it does for several fleets; the original greys one out of a unit's reach or that it may not take as it stands, but
	/// not one its wings cannot fly (<c>docs/mechanics/selection.md</c>, section 6). Changes which orders a player can give at once.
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
	/// A save keeps the events waiting for a person's answer, so their windows come up again after a load, where the
	/// original's are gone and never answered; one open for a country nobody plays any more is answered by the AI
	/// (<c>docs/mechanics/events.md</c>, section 7).
	/// </summary>
	SavedOpenEvents,

	/// <summary>
	/// A save keeps the name <c>change_province_name</c> gave a province. The original's loader takes a province's
	/// <c>name</c> and its writer writes none, so there the old name is back after a load
	/// (<c>docs/mechanics/effects.md</c>, section 5).
	/// </summary>
	SavedProvinceNames,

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
	/// The command that sets an occupation policy asks the policy's <c>allow</c>, as the button does, and at a change
	/// of a country's wars the policy it holds towards a country it is not at war with goes back to none - where the
	/// original's command tests nothing and a policy outlives the war and the peace
	/// (<c>docs/mechanics/occupation.md</c>, <i>What looks wrong</i>).
	/// </summary>
	OccupationPolicyChecked,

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
	/// A neighbour threatens the country, for the AI's land, by the country's own fear of it - its <c>threat</c> of the
	/// neighbour, with its antagonism where the original adds that - and only where the neighbour antagonises it back and is
	/// no friend of it. The original reads the neighbour's fear of the country instead: so a cold theatre's second chance
	/// takes a whole front against any small neighbour that fears it - Britain's Home Command lining the Irish border with
	/// fifty divisions - and a province beside such a neighbour counts its forts as near. Read in both places, the area of
	/// operations and the worth of a province (docs/mechanics/agents.md, sections 7.6 and 8.2).
	/// </summary>
	HostileThreat,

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

	/// <summary>
	/// A building effect never leaves a level below nought: <c>industry = -20</c> on a province with three levels leaves
	/// none, where the original adds the figure to what is built with no floor and holds, and saves, seventeen below
	/// nought - built and working both. A level below nought counts as it stands wherever a building's level is added
	/// up, and for infrastructure of one level or none the province is in no supply area. BlackICE's atomic bomb events
	/// take twenty levels off every building of the province (docs/mechanics/effects.md, section 5).
	/// </summary>
	BuildingEffectFloor,

	/// <summary>
	/// Every line of a build queue is priced again each day, at the end of the day's production share, so what a line
	/// costs and takes follows the country as it is - a practical that has decayed or grown, a technology or a minister
	/// that changes the cost. The original prices a line again only when it is queued, on a day any line of the queue
	/// is finished, for the next unit of a series, at a new game and on a change of law, so a small queue keeps a price
	/// that is months old (docs/mechanics/buildqueue.md, section 2).
	/// </summary>
	QueuePricesCurrent,

	/// <summary>
	/// The AI's odds of an attack count hits as a battle does: the shots the other side's defence meets land at
	/// <c>BASE_CHANCE_TO_AVOID_HIT</c>, those past it at <c>CHANCE_TO_AVOID_HIT_AT_NO_DEF</c>, and what a unit's
	/// attack is worth is the battle's own terms multiplied, each leaving a hundredth at the least, where the original adds
	/// them up and a tank division's bonuses outweigh a fort. The original takes the mean toughness as a per cent off the damage
	/// with nothing holding it: at a hundred the AI reads no damage at all and odds of 50, and over it, with a fort that takes
	/// the attack below nought, two minuses make a plus and every unit more reads better. BlackICE's figures, some nine
	/// times the base game's, are past a hundred: a million men lost at the Maginot Line in seven months
	/// (docs/mechanics/moving.md, section 11.4).
	/// </summary>
	AiOddsAsBattle,

	/// <summary>
	/// A land unit may attack out of the land of a friend that is not in the war - a member of its faction, an ally, its
	/// overlord or its puppet - whether or not it has military access there too. The original refuses the step to a
	/// country with access through such a friend and allows it to one without, so an agreement that adds nothing between
	/// members of a faction closes a border to them. A country that merely gives access, and is no friend, is still not
	/// attacked out of (docs/mechanics/movement.md, section 3).
	/// </summary>
	AlliedAccessAttacks,

	/// <summary>
	/// A ship may be moved between fleets though its type is not buildable, and the AI does not split a fleet on loan. The
	/// original refuses both moves but has the AI make the new fleet first, which stays empty, is disbanded and is made
	/// again at the next pass (docs/mechanics/agents.md, section 5.2; reorganise.md, section 4).
	/// </summary>
	UnbuildableShipsTransfer,

	/// <summary>
	/// The alert that countries may be invited to the player's faction passes over a puppet, which the diplomacy screen
	/// refuses to invite. The original's alert asks every other test of the invitation and not that one, so it names a
	/// country whose row is greyed. Display only (docs/mechanics/alerts.md, section 2).
	/// </summary>
	InviteAlertPuppets,

	/// <summary>
	/// A battle plan's text being placed goes from the map when the battle plans window is closed or another tab is shown.
	/// The original hides the window and leaves the text where the mouse was until its next update. Display only
	/// (docs/mechanics/battleplans.md, section 13).
	/// </summary>
	PlacedTextLetGo,

	/// <summary>
	/// Land in no area - one level of infrastructure or none, where no land unit may stand - is never handed to the rebels
	/// for the ground they hold around it, and what they hold of it goes back once they hold none of that ground: to its
	/// owner, or to the owner's enemy where only that enemy holds ground beside it. The original hands it to them within
	/// the hour of a rising beside it and has no way to take it back (docs/mechanics/war.md, section 11).
	/// </summary>
	RebelsLeaveStrandedLand,

	/// <summary>
	/// A low-pressure zone with its share of fronts alive retires its oldest to bear the next, so that small fronts
	/// that circle near home for years do not hold the zone back. In the original a front of under four provinces dies
	/// only far from home, and its wide arc lets it turn back on itself, so on BlackICE's map the Icelandic, Aleutian
	/// and North Sea zones each keep eight such fronts from their first months on and bear no more: the North Sea's
	/// fronts cross it in a tenth of January's hours in the first year and in under a hundredth after
	/// (docs/mechanics/weather.md, section 3).
	/// </summary>
	StuckFronts,

	/// <summary>
	/// A weather front crosses the map's left and right edge as it crosses any other border: which way a neighbour lies
	/// is taken by the short way round the map. The original takes it the long way, so to a front going east every
	/// neighbour over the date line lies west of it, and next to none crosses (docs/mechanics/weather.md, section 3).
	/// </summary>
	DateLineFronts,

	/// <summary>
	/// The production sliders a player's slider automation sets are weighed once every country has traded that midnight.
	/// The original weighs them at the end of the player's own country's turn, before the later countries trade with it, so
	/// the supplies those take are left out and the share comes out below the need the screen shows. The AI's countries
	/// keep the original's order (docs/mechanics/ministers.md, section 5).
	/// </summary>
	SlidersAfterTrade,

	/// <summary>
	/// Shift and a right click on a province an air mission's point or region already lists takes it, or its region, off the
	/// mission again, as it does for a circle and a cone; the original only ever adds there
	/// (docs/mechanics/aircombat.md, section 2).
	/// </summary>
	AirAreaToggle,

	/// <summary>
	/// The ledger's page of ships sunk lists only ships that were: one that left the game afloat - taken out by an event to
	/// be refitted, disbanded, or gone with an annexed country's fleet - is left off it, and one
	/// lost with its whole fleet, with nowhere to fall back to or no port left, is kept. The original lists every ship
	/// that has left the game. Display only: the list itself, its save and what script counts of it are the original's
	/// (docs/mechanics/statistics.md).
	/// </summary>
	LedgerOnlySunk,
}

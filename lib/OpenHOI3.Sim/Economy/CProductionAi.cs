using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Economy;

/// <summary>
/// The AI's production, for the countries nobody plays: a production minister that works once a day in an hour of its
/// country's own, making its desperation again three days a month and running the install's Lua
/// <c>ProductionMinister_Tick</c>, which orders convoys, units and buildings; and at the end of every such country's
/// day the Lua's <c>BalanceProductionSliders</c>, which sets its six shares. See <c>docs/mechanics/ministers.md</c>,
/// sections 4 and 5.
/// </summary>
public static class CProductionAi
{
	/// <summary>The production minister's place in the day: its country's number plus five.</summary>
	private const int HourOffset = 5;

	/// <summary>The desperation is made again on every fourteenth day of the month, counting the 1st as nought.</summary>
	private const int DesperationEvery = 14;

	/// <summary>A line whose day is paid this far is never moved.</summary>
	private const long WellPaid = 980;

	/// <summary>Over this desperation, a land line due within this many days goes to the front.</summary>
	private const long Desperate = 600;
	private const long SoonDays = 120;

	/// <summary>
	/// The hour's work of every production minister, in the countries' order, as the tech minister's (<see
	/// cref="CResearchAi.RunHourly"/>), in its hour <c>(number + 5) mod 24</c>.
	/// </summary>
	public static void RunHourly(CGameState state)
	{
		if (state.IsBeingMade)
		{
			return;
		}
		// The countdowns and the desperation whether or not there are scripts to run: a game without Lua counts them too.
		List<CCountry> due = Due(state);
		// The hour's countries' scripts side by side, as the original's AI pass runs them (ministers.md, *Ours*).
		state.AiScripts?.RunSideBySide(state, due, Salt, (scripts, country) => scripts.RunProduction(state, country));
	}

	/// <summary>
	/// The first half of the hour's work: every minister's countdown, and the countries whose scripts run this hour, each
	/// one's desperation seen to - which <see cref="RunHourly"/> then runs, or <see cref="RunAside"/>.
	/// </summary>
	public static List<CCountry> Due(CGameState state)
	{
		int hour = (int)(state.TotalHours % CGameState.HoursPerDay);
		var due = new List<CCountry>();
		foreach (CCountry country in state.Countries)
		{
			if (!CResearchAi.Works(state, country, country.ProductionCountdown, Settings.EAutomation.Production))
			{
				continue;
			}
			if (--country.ProductionCountdown > 0)
			{
				continue;
			}
			country.ProductionCountdown = 1;
			if (CResearchAi.Hour(country, HourOffset) == hour)
			{
				Prepare(state, country);
				due.Add(country);
			}
		}
		return due;
	}

	/// <summary>
	/// The hour's countries' scripts on the caller's thread, beside the unit pass, where the scripts may run aside
	/// (<see cref="Ai.IAiScripts.RunAside"/>): answers what is left to do on the game's thread after.
	/// </summary>
	public static System.Action RunAside(CGameState state, Ai.IAiScripts scripts, List<CCountry> due)
	{
		return scripts.RunAside(state, due, Salt, (on, country) => on.RunProduction(state, country));
	}

	/// <summary>Which minister a run of the production minister is, for the seed of its own generator on a worker.</summary>
	private const uint Salt = 4;

	/// <summary>The minister's day: its desperation where due, then the script.</summary>
	public static void Work(CGameState state, CCountry country)
	{
		Prepare(state, country);
		state.AiScripts?.RunProduction(state, country);
	}

	/// <summary>Its desperation, where due, before the script.</summary>
	private static void Prepare(CGameState state, CCountry country)
	{
		if (country.MinisterDesperation < 0 || (state.Date.Day - 1) % DesperationEvery == 0)
		{
			country.MinisterDesperation = (int)CDesperation.Of(state, country);
		}
	}

	/// <summary>
	/// At the end of every country's day, for each that owns land and is not the rebels - the two days a new game runs
	/// first among them: the AI's sliders where the AI runs its production, and then, where it gives lend-lease to anyone,
	/// the share of it, a failure of the first leaving the second; and a played country's own sliders at the player's
	/// slider automation level, where production is his and the level is above nought (ministers.md, section 5).
	/// </summary>
	public static void BalanceDaily(CGameState state)
	{
		foreach (CCountry country in state.Countries)
		{
			BalanceCountry(state, country);
		}
	}

	/// <summary>
	/// One country's sliders, at the end of its own day: what the later countries' days trade with it is not counted yet,
	/// as the original's call stands last in each country's daily pass (<c>reversing/findings/FINDINGS-liveread.md</c>,
	/// section 141). A player's slider automation waits for them in an enhanced game (<see cref="WeighedAfterTrade"/>).
	/// </summary>
	public static void BalanceCountry(CGameState state, CCountry country)
	{
		if (state.AiScripts is not { } scripts
			|| country.AiPaused || country.Tag.Value == "REB" || COwnedCounts.Of(state).Count(country.Tag) == 0)
		{
			return;
		}
		if (!Settings.CAutomation.AiRuns(state, country, Settings.EAutomation.Production))
		{
			BalancePlayer(state, country);
		}
		else if (scripts.BalanceProductionSliders(state, country) && country.LendLeaseGiving.Count > 0)
		{
			scripts.BalanceLendLeaseSliders(state, country);
		}
	}

	/// <summary>
	/// Whether the country's sliders wait until every country has traded, the enhanced fix
	/// <see cref="Rules.EFix.SlidersAfterTrade"/>: those a player's slider automation sets. Asked of the game's state alone,
	/// so that a playback and a machine that follows, which run no script, ask it with the same answer.
	/// </summary>
	public static bool WeighedAfterTrade(CGameState state, CCountry country)
	{
		return state.Rules.Has(Rules.EFix.SlidersAfterTrade)
			&& !Settings.CAutomation.AiRuns(state, country, Settings.EAutomation.Production)
			&& state.AutomationOf(country.Tag).Sliders > 0;
	}

	/// <summary>
	/// A played country's sliders at the player's slider automation level, where production is his and the level is above
	/// nought: the level, and his lend-lease share as it stands, never below nought, handed to the script with the needs.
	/// </summary>
	private static void BalancePlayer(CGameState state, CCountry country)
	{
		int level = state.AutomationOf(country.Tag).Sliders;
		if (level <= 0 || state.AiScripts is not { } scripts
			|| Settings.CAutomation.AiRuns(state, country, Settings.EAutomation.Production))
		{
			return;
		}
		float lendLease = country.ProductionShares[(int)EProductionCategory.LendLease].Raw / (float)CFixed15.Scale;
		scripts.BalanceProductionSliders(state, country, level, lendLease > 0 ? lendLease : 0f);
	}

	/// <summary>
	/// The sliders of a played country set by its player's slider automation now, between hours: what the production
	/// screen's arrow does the moment it sets a level above nought (<see cref="CSetSliderAutomationCommand"/>). The
	/// script posts the shares, which run at the next drain of the queue - the frame after, in play - so they are set
	/// with the clock stopped too. It is a decision of the AI's called from the game's own pass, so it is kept
	/// as one for a replay and for a machine that follows another's game (<c>docs/replay.md</c>, section 3).
	/// </summary>
	public static void BalancePlayerNow(CGameState state, CCountry country)
	{
		Replay.CAiEntry.Prepare(state);
		if (state.Replay is { } replay)
		{
			replay.RunCalledStep(state, "CProductionAi.BalancePlayers", game => BalancePlayer(game, country));
		}
		else
		{
			BalancePlayer(state, country);
		}
	}

	/// <summary>
	/// <c>PrioritizeBuildQueue</c>: over the queue head to tail, a line paid less than 0.980 of its day goes to the front
	/// where it is transports and the country has fewer than half the transports it needs, or where it is land, the
	/// minister's desperation is over 0.6 and it is due within 120 days - a line paid nothing counting as due. Each move
	/// is posted, so those moved at once end at the front in the reverse of their order.
	/// </summary>
	public static void PrioritizeBuildQueue(CGameState state, CCountry country)
	{
		foreach (CConstruction line in country.Constructions)
		{
			if (line.Status.Raw >= WellPaid)
			{
				continue;
			}
			bool move;
			if (line.IsConvoy)
			{
				move = !line.IsEscorts && country.Transports * 2 < country.TransportsNeeded;
			}
			else if (line.IsUnit && country.MinisterDesperation > Desperate && line.Brigades.Count > 0
				&& line.Brigades[0].Type.Branch == EUnitBranch.Land)
			{
				long days = line.Status.Raw == 0 ? -1
					: (line.Duration.Raw - line.Progress.Raw) * CFixedPoint.Scale / line.Status.Raw;
				move = days / CFixedPoint.Scale < SoonDays;
			}
			else
			{
				move = false;
			}
			if (move)
			{
				state.Outbox.Add(new CMoveConstructionCommand(country.Tag, line.Id, EQueueMove.First));
			}
		}
	}

	/// <summary>The ships of transports, or of escorts, the queue's convoy lines are still to deliver: ten an item, times what is left of each run.</summary>
	public static int ShipsUnderConstruction(CGameState state, CCountry country, bool escorts)
	{
		long each = state.Defines[CConvoyLines.Section, CConvoyLines.SizeDefine].Raw / CFixedPoint.Scale;
		long ships = 0;
		foreach (CConstruction line in country.Constructions)
		{
			if (line.IsConvoy && line.IsEscorts == escorts)
			{
				ships += each * line.Size;
			}
		}
		return (int)ships;
	}

	/// <summary>
	/// The brigades of each type the queue's military lines are still to deliver: each line's brigades times its size.
	/// </summary>
	public static Dictionary<CSubUnitType, int> InProduction(CCountry country)
	{
		var counts = new Dictionary<CSubUnitType, int>();
		foreach (CConstruction line in country.Constructions)
		{
			if (!line.IsUnit)
			{
				continue;
			}
			foreach (CBrigadeOrder order in line.Brigades)
			{
				counts[order.Type] = counts.GetValueOrDefault(order.Type) + line.Size;
			}
		}
		return counts;
	}

	/// <summary>The brigades of each type the country has: in every unit it has, and in every unit waiting to be placed.</summary>
	public static Dictionary<CSubUnitType, int> Deployed(CCountry country)
	{
		var counts = new Dictionary<CSubUnitType, int>();
		foreach (CUnit unit in country.Deployments)
		{
			Count(counts, unit);
		}
		foreach (CUnit unit in country.AllUnits())
		{
			Count(counts, unit);
		}
		return counts;
	}

	private static void Count(Dictionary<CSubUnitType, int> counts, CUnit unit)
	{
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			counts[brigade.Type] = counts.GetValueOrDefault(brigade.Type) + 1;
		}
	}

	/// <summary>
	/// The brigades, ships and wings of each type the country's theatres are short of: every agent's headquarters' want
	/// less what it has by group (<see cref="Agents.CPlanWants.GroupDifference"/>), added agent by agent and held at
	/// nought or more after each - so one theatre's surplus takes from the need gathered before it and from none after.
	/// The transport ship that stands for the named type is left out where every area the country holds is landlocked.
	/// The original's third count for the production script, made in <c>CEU3AI::UpdateSubUnitCounts</c>. See
	/// <c>docs/mechanics/ministers.md</c>, section 4. Where the ministers' scripts run beside the unit pass, which changes
	/// the agents read here, they are answered what was read before the pass began (<see cref="ReadTheatreNeeds"/>) - what
	/// they read in turn, the ministers coming before the pass. Only the due ministers' countries are read then: a country
	/// not read is asked for in a throw, as reading it would read the agents while the pass writes them. Reading every
	/// country's before the pass instead cost 14.3 ms an hour on BlackICE's 1960 save, against 0.9 ms for the due ones
	/// (<c>docs/performance.md</c>, section 28), and a script is handed only its own country's AI.
	/// </summary>
	public static Dictionary<CSubUnitType, int> TheatreNeeds(CGameState state, CCountry country)
	{
		if (state.TheatreNeedsRead is { } read)
		{
			return read.TryGetValue(country, out Dictionary<CSubUnitType, int>? needsRead)
				? needsRead
				// Kept as well as thrown: thrown through the Lua it would be a script's failure, reported and gone on from.
				: throw state.RefuseBeside(new System.InvalidOperationException($"the theatres' needs of {country.Tag} asked "
					+ "beside the unit pass, where only the due ministers' countries' were read before it (CTick.RunMinistersBesideUnits)"));
		}
		return TheatreNeedsNow(state, country);
	}

	/// <summary>
	/// Every due minister's country's <see cref="TheatreNeeds"/>, read before the ministers' scripts and the unit pass run
	/// side by side, and answered to the scripts until <see cref="CGameState.TheatreNeedsRead"/> is let go.
	/// </summary>
	public static void ReadTheatreNeeds(CGameState state, IEnumerable<CCountry> countries)
	{
		var read = new Dictionary<CCountry, Dictionary<CSubUnitType, int>>();
		foreach (CCountry country in countries)
		{
			if (!read.ContainsKey(country))
			{
				// Nothing where no agent has a headquarters, as the count's own walk finds.
				read[country] = country.UnitAi.Agents.Exists(agent => agent.Unit is not null)
					? TheatreNeedsNow(state, country)
					: new Dictionary<CSubUnitType, int>();
			}
		}
		state.TheatreNeedsRead = read;
	}

	private static Dictionary<CSubUnitType, int> TheatreNeedsNow(CGameState state, CCountry country)
	{
		bool landlocked = true;
		foreach (Supply.CSupplyArea area in Supply.CSupplyNetworks.Refresh(state).Areas)
		{
			if (area.Controller == country.Tag && !area.IsLandlocked)
			{
				landlocked = false;
				break;
			}
		}
		CSubUnitType? leftOut = landlocked ? CNamedTypes.Find(state, ENamedType.TransportShip) : null;
		var needs = new Dictionary<CSubUnitType, int>();
		foreach (Agents.CAgent agent in country.UnitAi.Agents)
		{
			if (agent.Unit is not { } headquarters)
			{
				continue;
			}
			int[] difference = Agents.CPlanWants.GroupDifference(state, headquarters);
			foreach (CSubUnitType type in state.SubUnitTypes.Values)
			{
				if (ReferenceEquals(type, leftOut) || type.DatabaseIndex >= difference.Length)
				{
					continue;
				}
				needs[type] = System.Math.Max(needs.GetValueOrDefault(type) + difference[type.DatabaseIndex], 0);
			}
		}
		return needs;
	}
}

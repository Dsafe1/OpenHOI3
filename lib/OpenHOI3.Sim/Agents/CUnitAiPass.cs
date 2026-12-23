using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// Each country's AI pass over its units, every hour once a game runs: the gate that waits for its theatres'
/// headquarters, its agents' hours, and for a country the AI runs, agents made and bound, the orphans attached, the
/// powers and objectives at its hour and the stances. The unit half of the original's <c>ProcessAI</c>. See
/// <c>docs/mechanics/agents.md</c>, section 2.
/// </summary>
public static class CUnitAiPass
{
	public static void RunHourly(CGameState state) => RunHourly(state, finishLater: null);

	/// <summary>
	/// The same, where <paramref name="finishLater"/> is given the countries' runs to finish - what each posted put on the
	/// queue, the numbers each took given out (<see cref="Ai.CAiRun.Finish"/>) - in place of finishing them here: the
	/// ministers' scripts running beside the pass, whose posts go on the queue first (<c>CTick</c>; ministers.md, *Ours*).
	/// </summary>
	public static void RunHourly(CGameState state, List<Ai.CAiRun>? finishLater)
	{
		if (state.IsBeingMade)
		{
			return;
		}
		int hour = (int)(state.TotalHours % CGameState.HoursPerDay);
		var revolting = new HashSet<CCountryTag>();
		foreach (Provinces.CProvince province in state.Provinces)
		{
			if (province.Owner is { } owner && province.Controller?.Value == Revolts.CRebelFactions.Rebels)
			{
				revolting.Add(owner);
			}
		}
		// The original runs the countries' passes side by side, and a small country's is done before most of a great power's
		// orders are given; so what one pass reads of another country's units is where the AI had them bound as the hour
		// began - but for Germany's, given before the worker threads' countries count (ShowOrdersOfTheHour).
		foreach (CCountry country in state.Countries)
		{
			foreach (Units.CUnit unit in country.AllUnits())
			{
				unit.AiBoundAtHour = unit.AiBound;
			}
		}
		var firsts = new List<Ai.CAiRun>();
		var others = new List<Ai.CAiRun>();
		foreach (CCountry country in state.Countries)
		{
			country.UnitAi.InRevolt = revolting.Contains(country.Tag);
			if (country.AiPaused || country.Tag.Value == Revolts.CRebelFactions.Rebels || country.Strategy.TheatresDirty
				|| (Countries.COwnedCounts.Of(state).Count(country.Tag) == 0 && !country.InExile))
			{
				continue;
			}
			(country.Index > FirstOnMainThread ? others : firsts).Add(new Ai.CAiRun(state, country, Salt));
		}
		if (firsts.Count + others.Count == 0)
		{
			return;
		}
		// What a pass asks for that is made on first use, and would be made by the first to ask, is made before them all.
		_ = state.Positions;
		Supply.CSupplyNetworks.Refresh(state);
		// The count of controlled provinces, which the plans ask through the surrender progress: counted again by whoever
		// asks first after a province changed hands, and two passes counting at once broke it.
		_ = state.ControlledCount(default);
		// Who is at war with whom, worked out again where a war's side changed since the last ask (Wars.CWarPairs).
		Wars.CWarPairs.Of(state);
		// The provinces each country is kept out of by a mod's quiet fronts (moving.md, section 11.7).
		CQuietFronts.Refresh(state);
		// And those a mod's prepared fronts have each country line up against (moving.md, section 11.8).
		CPreparedFronts.Refresh(state);
		Action<CGameState, CCountry> pass = (s, c) => Run(s, c, hour);
		foreach (Ai.CAiRun run in others)
		{
			run.ReadsAsGiven = firsts;
		}
		// The land of faction members at peace that a prepared front is lined up in, open for the length of the passes.
		Dictionary<Supply.CSupplyArea, Supply.CSupplyGroup?>? opened = CHostLands.Open(state);
		try
		{
			if (state.AiInTurn || state.AiTrace is not null || state.SharedAiRandom.Feed is not null || firsts.Count + others.Count == 1)
			{
				RunInTurn(firsts, others, pass, firstsLate: state.AiFirstLate);
			}
			else
			{
				RunSideBySide(firsts, others, pass);
			}
		}
		finally
		{
			CHostLands.Close(state, opened);
		}
		// What each posted, and the numbers each took, in the countries' order.
		if (finishLater is not null)
		{
			finishLater.AddRange(firsts);
			finishLater.AddRange(others);
			return;
		}
		foreach (Ai.CAiRun run in firsts)
		{
			run.Finish();
		}
		foreach (Ai.CAiRun run in others)
		{
			run.Finish();
		}
	}

	/// <summary>The salt of the unit pass's runs' generators (<see cref="Ai.CAiRun"/>).</summary>
	private const uint Salt = 0x554E4954;

	/// <summary>How many threads at most run the countries side by side: as many as are worth it (section 2, *Ours*).</summary>
	private const int Workers = 8;

	/// <summary>
	/// The passes of the main thread's first countries, one after another, each one's orders of the hour shown to the rest
	/// as its pass ends (<see cref="ShowOrdersOfTheHour"/>) - and the runs waiting for them let go, whether it ended well
	/// or not.
	/// </summary>
	private static void RunFirsts(List<Ai.CAiRun> firsts, Action<CGameState, CCountry> pass)
	{
		try
		{
			foreach (Ai.CAiRun run in firsts)
			{
				run.Run(pass);
				ShowOrdersOfTheHour(run.Country);
				run.OrdersGiven();
			}
		}
		finally
		{
			// A pass that threw leaves nobody waiting, for it or for those after it.
			foreach (Ai.CAiRun run in firsts)
			{
				run.OrdersGiven();
			}
		}
	}

	/// <summary>
	/// The passes one after another on the game's own thread: the main thread's first countries', then the rest in the
	/// countries' order. With <paramref name="firstsLate"/> the first countries' are made as late as they can be - when a
	/// pass first reads one of their orders, or after all the rest - which should come out the same, hash for hash: a check
	/// that nothing but those orders is read of a pass that is still running. They are then made on a thread of their own,
	/// the waiting pass's scratch lists being its thread's.
	/// </summary>
	private static void RunInTurn(List<Ai.CAiRun> firsts, List<Ai.CAiRun> others, Action<CGameState, CCountry> pass, bool firstsLate)
	{
		if (!firstsLate)
		{
			RunFirsts(firsts, pass);
			foreach (Ai.CAiRun run in others)
			{
				run.Run(pass);
			}
			return;
		}
		bool made = false;
		void Make()
		{
			if (!made)
			{
				made = true;
				System.Threading.Tasks.Task.Run(() => RunFirsts(firsts, pass)).GetAwaiter().GetResult();
			}
		}
		foreach (Ai.CAiRun run in firsts)
		{
			run.GivesOrders(Make);
		}
		foreach (Ai.CAiRun run in others)
		{
			run.Run(pass);
		}
		Make();
	}

	/// <summary>
	/// The countries' passes side by side, as the original's: the main thread's first countries' on the game's thread, every
	/// other's on worker threads beside them. Each reads the world as the hour's passes found it, but for where the first
	/// countries' units are bound, which a pass waits for (<see cref="Ai.CAiRun.AwaitOrdersOf"/>) and so reads as given; and
	/// what each posts is put on the queue in the countries' order once all are done - so it comes out as their passes in
	/// turn would (<c>docs/mechanics/agents.md</c>, section 12). A thread that waits starts another in its place, so
	/// the first countries' allies waiting for them do not hold the rest up. What the game's thread waits for is the
	/// passes, each taken once by whichever thread is free: a thread that comes to it late finds none left.
	/// </summary>
	private static void RunSideBySide(List<Ai.CAiRun> firsts, List<Ai.CAiRun> others, Action<CGameState, CCountry> pass)
	{
		int next = -1;
		int over = 0;
		System.Runtime.ExceptionServices.ExceptionDispatchInfo? failed = null;
		var allOver = new System.Threading.ManualResetEventSlim(others.Count == 0);
		void Pull()
		{
			for (int at; (at = System.Threading.Interlocked.Increment(ref next)) < others.Count;)
			{
				try
				{
					// After a pass has thrown the rest are not made, only counted.
					if (System.Threading.Volatile.Read(ref failed) is null)
					{
						others[at].Run(pass);
					}
				}
				catch (Exception exception)
				{
					System.Threading.Interlocked.CompareExchange(ref failed,
						System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception), null);
				}
				finally
				{
					if (System.Threading.Interlocked.Increment(ref over) == others.Count)
					{
						allOver.Set();
					}
				}
			}
		}
		void Start()
		{
			if (System.Threading.Volatile.Read(ref next) < others.Count - 1)
			{
				System.Threading.ThreadPool.UnsafeQueueUserWorkItem(_ => Pull(), null);
			}
		}
		foreach (Ai.CAiRun run in firsts)
		{
			run.GivesOrders(Start);
		}
		for (int worker = 1; worker < Workers && worker <= others.Count; worker++)
		{
			System.Threading.ThreadPool.UnsafeQueueUserWorkItem(_ => Pull(), null);
		}
		try
		{
			RunFirsts(firsts, pass);
		}
		catch (Exception exception)
		{
			System.Threading.Interlocked.CompareExchange(ref failed,
				System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception), null);
		}
		Pull();
		allOver.Wait();
		failed?.Throw();
	}

	/// <summary>
	/// The list's first countries, REB and Germany, the original's main thread runs before the worker threads are under way;
	/// the main thread's other three, Britain, the Soviet Union and the United States, begin after nearly every worker's
	/// country (<c>reversing/findings/FINDINGS-liveread.md</c>, sections 111 and 143).
	/// </summary>
	private const int FirstOnMainThread = 1;

	/// <summary>
	/// After a country's pass: whether the later countries' passes read the orders it gave this hour, or where its units
	/// were bound as the hour began. The first countries of the original's main thread give theirs while the worker
	/// threads' countries are still to count, so those are read as given; every other country's are read as the hour began,
	/// its pass running side by side with the rest (<c>docs/mechanics/moving.md</c>, section 7.3).
	/// </summary>
	public static void ShowOrdersOfTheHour(CCountry country)
	{
		if (country.Index > FirstOnMainThread)
		{
			return;
		}
		foreach (Units.CUnit unit in country.AllUnits())
		{
			unit.AiBoundAtHour = unit.AiBound;
		}
	}

	/// <summary>
	/// Every country the AI runs given its agents, before a loaded game's first pass: in the running original they are
	/// there when that pass begins (<c>docs/mechanics/savegame.md</c>, section 2).
	/// </summary>
	public static void MakeAgentsOfLoad(CGameState state)
	{
		// The theatres' fronts are made again first: a save written straight after entering has them in another order, which
		// is the order the positions of one score come in (FINDINGS-liveread.md, section 18).
		foreach (CCountry country in state.Countries)
		{
			if (country.Strategy.Theatres.Count > 0)
			{
				Theatres.CTheatreRefresh.FrontsOfLoad(state, country);
			}
		}
		foreach (CCountry country in state.Countries)
		{
			if (state.Played.Contains(country.Tag))
			{
				country.UnitAi.RunsUnits = false;
			}
			if (!country.UnitAi.RunsUnits || country.AiPaused || country.Tag.Value == Revolts.CRebelFactions.Rebels
				|| (Countries.COwnedCounts.Of(state).Count(country.Tag) == 0 && !country.InExile))
			{
				continue;
			}
			// Made and not bound: the first pass ticks them with no unit and binds them after, so each runs its land block in
			// the second (FINDINGS-liveread.md, section 39).
			CAgents.CreateForTheatres(state, country, bind: false);
		}
	}

	/// <summary>
	/// Every country's pass forgotten, for a loaded game's second pass before its first hour: the running original makes
	/// two, at the one hour (<c>CTick.RunSecondOfLoad</c>).
	/// </summary>
	public static void ForgetLastPass(CGameState state)
	{
		foreach (CCountry country in state.Countries)
		{
			country.UnitAi.LastPassHour = -1;
		}
	}

	/// <summary>
	/// A country's pass, with what it works out once kept for it alone (<see cref="CUnitAiPassKept"/>): made as it begins
	/// and dropped as it ends, whether it ends well or not, so no pass reads a figure kept by another or by an earlier hour.
	/// </summary>
	private static void Run(CGameState state, CCountry country, int hour)
	{
		CUnitAi ai = country.UnitAi;
		ai.Kept = new CUnitAiPassKept(country, state.CheckKept);
		try
		{
			RunKept(state, country, hour);
		}
		finally
		{
			ai.Kept = null;
		}
	}

	private static void RunKept(CGameState state, CCountry country, int hour)
	{
		CUnitAi ai = country.UnitAi;
		if (ai.LastPassHour == state.TotalHours)
		{
			return;
		}
		ai.LastPassHour = state.TotalHours;
		if (state.Played.Contains(country.Tag))
		{
			ai.RunsUnits = false;
		}
		CAgents.Prune(state, country);
		if (ai.Waiting)
		{
			bool ready = true;
			foreach (Theatres.CTheatre theatre in country.Strategy.Theatres)
			{
				if (Theatres.CTheatres.Headquarters(state, theatre) is null)
				{
					ready = false;
					break;
				}
			}
			if (ready)
			{
				// Every unit put under the theatre it stands in, and the pass ends (agents.md, section 2.1).
				CTheatreSort.Sort(state, country);
				ai.Waiting = false;
				return;
			}
		}
		foreach (Units.CUnit unit in country.AllUnits())
		{
			unit.AiBound = -1;
		}
		CQuietFronts.CallBack(state, country);
		CPreparedFronts.LeadOut(state, country);
		int number = country.Index + 1;
		if (hour == number % CGameState.HoursPerDay)
		{
			CAgentProfile.Time(state, "the sea targets", () => CSeaTargets.Assign(state, country));
		}
		foreach (CAgent agent in ai.Agents.ToArray())
		{
			CAgentTick.Run(state, country, agent);
		}
		foreach (CInvasion invasion in ai.Invasions.ToArray())
		{
			CAgentProfile.Time(state, "the invasions", () => CInvasionTick.Run(state, country, invasion));
		}
		CInvasionPlanner.Prune(state, country);
		if (hour == 1 && state.Date.Day == 1)
		{
			ai.FailedAreas.Clear();
		}
		if (!ai.RunsUnits)
		{
			// On even hours every agent of the played country ranks the areas of its own objectives and plans invasions with
			// its own units, one agent after another over the areas standing invasions took before any of them
			// (moving.md, section 16).
			if (hour % 2 == 0)
			{
				HashSet<Supply.CSupplyArea> invaded = CInvasionPlanner.BeingInvaded(state, country);
				foreach (CAgent agent in ai.Agents.ToArray())
				{
					CAgentProfile.Time(state, "the invasion plans", () =>
					{
						CInvasionPlanner.Rank(state, country, agent);
						CInvasionPlanner.Plan(state, country, agent, invaded);
					});
				}
			}
			// A headquarters its player has handed to the AI since the last pass is taken up (agents.md, section 1).
			CAgents.Adopt(state, country);
			return;
		}
		CAgents.CreateForTheatres(state, country);
		CAgents.BindAndAttachOrphans(state, country);
		if (hour == number % CGameState.HoursPerDay)
		{
			// A pride of the fleet where it has none, before the balancing (brigadecard.md, section 4.1).
			CPrideChoice.Choose(state, country);
			// The day's powers are worked out in the balancing, which waits for the pass to have run once.
			if (ai.UnitPassDone)
			{
				CAgentProfile.Time(state, "the balancing", () => CTheatreBalance.Run(state, country));
			}
			// An enhanced game's fix rebels_answered_daily: the country's land the rebels hold answered again, as though just
			// lost (moving.md, section 7.7).
			if (ai.UnitPassDone && state.Rules.Has(Rules.EFix.RebelsAnsweredDaily))
			{
				CAgentProfile.Time(state, "the rebels again", () => CProvinceLost.AnswerRebelHeld(state, country));
			}
			CPlanObjectives.RebuildPriorityProvinces(state, country);
			CWeakEnemyPorts.Rebuild(state, country);
			foreach (CAgent agent in ai.Agents)
			{
				CPlanObjectives.Generate(state, country, agent);
			}
			CAgentProfile.Time(state, "the invasion plans", () =>
			{
				CInvasionPlanner.Rank(state, country);
				CInvasionPlanner.Plan(state, country);
			});
		}
		if (hour == (number + 8) % CGameState.HoursPerDay)
		{
			CAgentProfile.Time(state, "the transports", () => CFleetMovers.Gather(state, country));
			CAgentProfile.Time(state, "the leaders", () => CLeaderPass.Run(state, country));
		}
		if (!ai.UnitPassDone || hour == (number + 16) % CGameState.HoursPerDay)
		{
			CAgentProfile.Time(state, "the recall", () => CStrandedRecall.Run(state, country));
		}
		if (hour == (number + 16) % CGameState.HoursPerDay)
		{
			CAgentProfile.Time(state, "the promotions", () => CLeaderPromotion.Run(state, country));
			CAgentProfile.Time(state, "the fleet movers", () => CFleetMovers.Distribute(state, country));
			CAirDistribution.Run(state, country);
		}
		CAgentProfile.Time(state, "the stances", () => CPlanStances.Update(state, country, force: hour == (number + 16) % CGameState.HoursPerDay));
		ai.UnitPassDone = true;
	}
}

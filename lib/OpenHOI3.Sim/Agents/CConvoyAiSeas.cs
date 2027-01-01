using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// Which seas an AI's country has its convoys keep out of, worked out from nothing at each look. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 9, b and c:
///
///     the lanes its convoys would best keep to are found (<see cref="CConvoyAiLanes"/>), and the dangerous seas they go
///     through beside those marked <c>avoid</c>, where the danger spared is worth more ships than the longer ways take;
///     a sea that has cost many ships and that resources alone still have to go through: <c>never</c>, while the country
///     has enough of what they bring.
/// </summary>
public static class CConvoyAiSeas
{
	/// <summary>The danger from which a sea is worth going round, in the <c>military</c> defines.</summary>
	public const string AvoidDefine = "OPENHOI_CONVOY_AI_AVOID";

	/// <summary>How many transports more a country sends for each it reckons to spare.</summary>
	public const string RiskDefine = "OPENHOI_CONVOY_AI_RISK";

	/// <summary>The ships lost in one sea from which a run for resources through it is given up.</summary>
	public const string GiveUpDefine = "OPENHOI_CONVOY_AI_GIVE_UP";

	/// <summary>The danger down to which a mark made stays.</summary>
	public const string KeepDefine = "OPENHOI_CONVOY_AI_KEEP";

	private const long Avoid = 300 * CFixedPoint.Scale;
	private const long Keep = 30 * CFixedPoint.Scale;
	private const long Risk = CFixedPoint.Scale / 2;
	private const long GiveUp = 10 * CFixedPoint.Scale;

	/// <summary>What is not worth a mark, in thousandths of a transport.</summary>
	private const long LeastGain = 250;

	/// <summary>The marks are weighed by the convoys of this number that want most ships, over so many turns: what a look may cost.</summary>
	private const int MostWeighed = 48;
	private const int MostTurns = 3;

	/// <summary>A way is reckoned no shorter than this, and a transport that is not there as so many.</summary>
	private const int ShortestWay = 10;
	private const int ForOneMissing = 4;

	/// <summary>A sea marked is opened again for a lane only where that spares as many times the danger that marked it.</summary>
	private const int ToOpenAgain = 5;

	/// <summary>A province more weighs at most so many times as much where ships are short.</summary>
	private const int MostForShort = 3;

	/// <summary>The days a stockpile has to last for a run for resources to be given up, and for it to stay so.</summary>
	private const int DaysToGiveUp = 90;
	private const int DaysToStay = 45;

	internal static CConvoyAiPlan Decide(CGameState state, CSupplyNetwork network, CCountry country, Dictionary<int, int> known)
	{
		var plan = new CConvoyAiPlan(country, new SortedDictionary<int, ESeaMark>());
		// What a player marked stands, in peace too, and the rest is worked out round it.
		foreach (int sea in country.SeaMarksByHand)
		{
			plan.Marks[sea] = country.SeaMarks[sea];
		}
		if (known.Count == 0)
		{
			return plan;
		}
		AvoidSeas(state, network, country, known, plan);
		GiveUpSeas(state, network, country, known, plan);
		return plan;
	}

	private static void AvoidSeas(CGameState state, CSupplyNetwork network, CCountry country, Dictionary<int, int> known, CConvoyAiPlan plan)
	{
		long limit = Math.Max(CConvoyDanger.Figure(state, AvoidDefine, Avoid) / CFixedPoint.Scale, 1);
		long keep = Math.Max(CConvoyDanger.Figure(state, KeepDefine, Keep) / CFixedPoint.Scale, 1);
		long risk = Math.Max(CConvoyDanger.Figure(state, RiskDefine, Risk), 1);

		// What a province more costs each ship of a convoy: one over the provinces of its way, as a convoy wants ships by its
		// length. Put in the danger's own measure, by what a danger is worth.
		long provinces = 0;
		int ways = 0;
		foreach (List<int>? way in plan.Ways.Values)
		{
			provinces += way?.Count ?? 0;
			ways += way is null ? 0 : 1;
		}
		long ofAProvince = CFixedPoint.Scale * CFixedPoint.Scale / Math.Max(provinces / Math.Max(ways, 1), ShortestWay) / risk;
		// Where the ships do not go round, a longer way is paid for by a convoy that stands: dearer by as much as they are short.
		if (country.TransportsNeeded > country.TransportsAtSharing)
		{
			ofAProvince = Math.Min(ofAProvince * country.TransportsNeeded / Math.Max(country.TransportsAtSharing, 1), ofAProvince * MostForShort);
		}
		var keepTo = new CConvoyAiLanes(state, network, country, known, country.SeaMarks, ofAProvince, limit * ToOpenAgain);
		HashSet<int> lanes = keepTo.Seas;
		// The way a convoy would take by some marks: from its harbour, or where none is clear from there by its lane's - and
		// through what a player would only have avoided where nothing is clear.
		List<int>? Round(CConvoy convoy, SortedDictionary<int, ESeaMark> by)
		{
			List<int> now = plan.Ways[convoy]!;
			return CConvoyRoute.Find(state, now[0], now[^1], country.Tag, by)
				?? (keepTo.HomeOf(convoy) is > 0 and int port
					? CConvoyRoute.Find(state, convoy.IsSupply ? port : now[0], convoy.IsSupply ? now[^1] : port, country.Tag, by) : null)
				?? (country.SeaMarksByHand.Count > 0 ? CConvoyWays.Find(state, now[0], now[^1], country.Tag, by) : null);
		}

		// A mark made stays until hardly anything is known of the danger there any more - a tenth of what it took to make it
		// is two months and a half with no ship lost - or until a lane is clearly better through that sea.
		foreach ((int sea, ESeaMark mark) in country.SeaMarks)
		{
			if (mark == ESeaMark.Avoid && !country.SeaMarksByHand.Contains(sea) && known.GetValueOrDefault(sea) >= keep && !lanes.Contains(sea))
			{
				plan.Marks[sea] = mark;
			}
		}

		// The dangerous seas the convoys go through though no lane does, and then those they would go through instead.
		bool IsNew(int sea) => known.GetValueOrDefault(sea) >= limit && !lanes.Contains(sea);
		var marks = new SortedDictionary<int, ESeaMark>(plan.Marks);
		var found = new SortedSet<int>();
		foreach (List<int>? way in plan.Ways.Values)
		{
			found.UnionWith(way?.Where(sea => IsNew(sea) && !marks.ContainsKey(sea)) ?? Array.Empty<int>());
		}
		if (found.Count == 0)
		{
			return;
		}
		List<CConvoy> largest = country.Convoys.Where(convoy => plan.Ways[convoy] is not null)
			.OrderByDescending(convoy => CConvoyRules.DesiredTransports(state, convoy, plan.Ways[convoy]!.Count)).ThenBy(convoy => convoy.Id).Take(MostWeighed).ToList();
		var turned = new Dictionary<CConvoy, List<int>>();
		for (int turn = 0; turn < MostTurns && found.Count > 0; turn++)
		{
			foreach (int sea in found)
			{
				marks[sea] = ESeaMark.Avoid;
			}
			found.Clear();
			foreach (CConvoy convoy in largest)
			{
				List<int> now = turned.GetValueOrDefault(convoy) ?? plan.Ways[convoy]!;
				if (now.Exists(marks.ContainsKey) && Round(convoy, marks) is { } round)
				{
					turned[convoy] = round;
					found.UnionWith(round.Where(sea => IsNew(sea) && !marks.ContainsKey(sea)));
				}
			}
		}

		// A convoy sent round the world for little has its own way opened again, for all.
		long Worth(CConvoy convoy, List<int> round) => CConvoyRules.DesiredTransports(state, convoy, plan.Ways[convoy]!.Count)
			* (CConvoyDanger.Exposure(known, plan.Ways[convoy]!) - CConvoyDanger.Exposure(known, round));
		int Added(CConvoy convoy, List<int> round) => CConvoyRules.DesiredTransports(state, convoy, round.Count)
			- CConvoyRules.DesiredTransports(state, convoy, plan.Ways[convoy]!.Count);
		for (int turn = 0; turn < MostTurns; turn++)
		{
			var open = new HashSet<int>();
			foreach ((CConvoy convoy, List<int> round) in turned)
			{
				if (Added(convoy, round) > 0 && Worth(convoy, round) * risk / CFixedPoint.Scale < Added(convoy, round) * CFixedPoint.Scale)
				{
					open.UnionWith(plan.Ways[convoy]!.Where(sea => marks.ContainsKey(sea) && !plan.Marks.ContainsKey(sea)));
				}
			}
			if (open.Count == 0)
			{
				break;
			}
			foreach (int sea in open)
			{
				marks.Remove(sea);
			}
			foreach (CConvoy convoy in turned.Keys.ToList())
			{
				List<int> now = plan.Ways[convoy]!;
				if (now.Exists(marks.ContainsKey) && Round(convoy, marks) is { } round)
				{
					turned[convoy] = round;
				}
				else
				{
					turned.Remove(convoy);
				}
			}
		}

		long gain = 0;
		long more = 0;
		long longer = 0;
		foreach ((CConvoy convoy, List<int> round) in turned)
		{
			int added = Added(convoy, round);
			gain += Worth(convoy, round);
			more += added;
			longer += Math.Max(added, 0);
		}
		// Where there are none free, a convoy that wants one more is emptied in the day's sharing out and waits for its turn.
		long missing = Math.Max(longer - country.Transports, 0);
		long cost = (Math.Max(more, 0) + missing * ForOneMissing) * CFixedPoint.Scale;
		long worth = gain * risk / CFixedPoint.Scale;
		bool made = turned.Count > 0 && worth >= LeastGain && worth > cost;
		Tell(state, country, $"{marks.Count - plan.Marks.Count} seas beside {plan.Marks.Count} marked: {turned.Count} of the {largest.Count} largest convoys turned, "
			+ $"{gain} thousandths of a ship spared, {more} transports more, {missing} of them missing: {(made ? "marked" : "left")}");
		if (!made)
		{
			return;
		}
		foreach ((int sea, ESeaMark mark) in marks)
		{
			plan.Marks[sea] = mark;
		}
		foreach ((CConvoy convoy, List<int> round) in turned)
		{
			plan.Ways[convoy] = round;
		}
	}

	/// <summary>What was weighed and what came of it, to whoever follows a country's AI (<see cref="CGameState.AiTrace"/>).</summary>
	private static void Tell(CGameState state, CCountry country, string what)
	{
		if (state.AiTrace is { } trace && trace.Country == country.Tag)
		{
			trace.Write("  convoys: " + what);
		}
	}

	/// <summary>
	/// Seas given up: where many ships were lost, and nothing but runs for resources goes through, each of them with no way
	/// from any harbour but by that sea and for goods the country has enough of. A supply convoy through such a sea keeps it
	/// open, whatever it costs, and so does one a player made his own. A sea given up already is judged by the convoys that
	/// stand for it, as they would sail were it open.
	/// </summary>
	private static void GiveUpSeas(CGameState state, CSupplyNetwork network, CCountry country, Dictionary<int, int> known, CConvoyAiPlan plan)
	{
		long limit = CConvoyDanger.Figure(state, GiveUpDefine, GiveUp) * CConvoyDanger.Figure(state, CConvoyDanger.SunkDefine, CConvoyDanger.Sunk)
			/ CFixedPoint.Scale / CFixedPoint.Scale;
		bool IsGiven(int sea) => country.SeaMarks.GetValueOrDefault(sea) == ESeaMark.Never && !country.SeaMarksByHand.Contains(sea);
		List<int> dangerous = known.Where(pair => pair.Value >= (IsGiven(pair.Key) ? limit / 2 : limit) && plan.Marks.GetValueOrDefault(pair.Key) != ESeaMark.Never)
			.Select(pair => pair.Key).Order().ToList();
		if (dangerous.Count == 0)
		{
			return;
		}
		// The ways with nothing given up: a convoy that stands has the one it would take, all those seas open at once, as
		// several in a row may be what it stands for.
		bool anyGiven = country.SeaMarks.Keys.Any(IsGiven);
		var ways = new Dictionary<CConvoy, List<int>?>();
		foreach (CConvoy convoy in country.Convoys)
		{
			ways[convoy] = plan.Ways[convoy] ?? (anyGiven ? CConvoyHarbours.By(state, network, country, convoy, plan.Marks).Way : null);
		}
		// A way through seas only avoided is one.
		var shut = new SortedDictionary<int, ESeaMark>();
		foreach ((int sea, ESeaMark mark) in plan.Marks)
		{
			if (mark == ESeaMark.Never)
			{
				shut[sea] = mark;
			}
		}
		foreach (int sea in dangerous)
		{
			List<CConvoy> through = country.Convoys.Where(convoy => ways[convoy] is { } way && way.Contains(sea)).ToList();
			if (through.Count == 0)
			{
				continue;
			}
			int days = IsGiven(sea) ? DaysToStay : DaysToGiveUp;
			shut[sea] = ESeaMark.Never;
			if (through.TrueForAll(convoy => !convoy.IsSupply && !(convoy.IsByHand && COwnConvoys.IsOwn(state, convoy))
				&& HasEnough(state, country, convoy, days) && CConvoyHarbours.By(state, network, country, convoy, shut).Way is null))
			{
				plan.Marks[sea] = ESeaMark.Never;
			}
			else
			{
				shut.Remove(sea);
			}
		}
	}

	/// <summary>Whether the country has of each good a convoy brings what it uses in so many days.</summary>
	private static bool HasEnough(CGameState state, CCountry country, CConvoy convoy, int days)
	{
		if (state.Stockpile(country) is not { } pool)
		{
			return false;
		}
		for (int goods = 0; goods < CGoodsPool.Count; goods++)
		{
			if (convoy.Carries[goods] && pool[(EGoods)goods].Raw < country.Usage[(EGoods)goods].Raw * days)
			{
				return false;
			}
		}
		return true;
	}
}

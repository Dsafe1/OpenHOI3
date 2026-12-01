using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// Where and with what the AI invades: the enemy's coastal areas it can reach ranked by what they hold and how far they
/// lie, those touching its own land or out of reach failed for the month; then, area by area, a force sized from the
/// enemy's units there, a landing picked, spare fit divisions nearest by sea and transports and escorts enough to carry
/// and cover them, made into an invasion; and invasions whose area dropped out of the ranking given up. The original's
/// <c>CEU3AI_RankInvasionAreas</c>, <c>CEU3AI_MayInvadeArea</c>, <c>CEU3AI::PlanAmphibiousInvasion</c> and
/// <c>CEU3AI_PruneInvasions</c>. See <c>docs/mechanics/moving.md</c>, section 16.
/// </summary>
public static class CInvasionPlanner
{
	private const long Whole = 1000;

	private const int Kept = 10;

	private const long NearRange = 2000;

	private const long FarRange = 5000;

	private const long PortRadius = 160_000;

	private const long SupplyMargin = 2000;

	private const long ReadyOrganisation = 800;

	private const long ReadyStrength = 750;

	// ---- the ranking

	/// <summary>
	/// The areas to invade ranked afresh. With an agent - the played country's, one at a time - the candidates are the
	/// areas of its plan's objectives and one touching the country's land is not failed for it (moving.md, section 16).
	/// </summary>
	public static void Rank(CGameState state, CCountry country, CAgent? agent = null)
	{
		CUnitAi ai = country.UnitAi;
		ai.RankedAreas.Clear();
		if (CSealift.SumCapacity(country) < 4 * InfantryWeight(state))
		{
			Trace(state, country, $"invasions: lift {CSealift.SumCapacity(country)} under four infantry brigades' {4 * InfantryWeight(state)}");
			return;
		}
		if (agent is not null && agent.Unit is null)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		CSupplyArea? capitalArea = network.AreaOf(country.ActingCapital);
		bool capitalThreatened = capitalArea is not null && CAreaHostility.TouchesHostileArea(state, capitalArea);
		long range = capitalThreatened ? NearRange : FarRange;
		var reach = new List<CSupplyArea>();
		foreach (CSupplyArea area in network.Areas)
		{
			if (area.Controller == country.Tag
				|| (!capitalThreatened && CCountryLists.FightingTogether(state, country.Tag, area.Controller)))
			{
				reach.Add(area);
			}
		}
		var scored = new List<(CSupplyArea Area, long Score)>();
		var staging = new List<CSupplyArea>();
		Trace(state, country, $"invasions: capital's area {capitalArea?.Provinces[0]} touching a hostile area {capitalThreatened}, range {range}, {reach.Count} areas to reach from");
		List<(CCountry Holder, CSupplyArea Area)> candidates = agent is null
			? EnemyAreas(state, country, network, capitalThreatened)
			: ObjectiveAreas(state, country, network, agent);
		foreach ((CCountry holder, CSupplyArea area) in candidates)
		{
			// Its neighbours first, which gather the staging areas whether or not it is failed already.
			bool touches = Touches(state, country, network, holder, area, capitalArea, staging);
			if (ai.FailedAreas.Contains(area))
			{
				continue;
			}
			// An area touching the country's land is failed for the AI's own planning, not for an agent's.
			if ((touches && agent is null) || !MayInvade(state, country, area) || !Reachable(state, country, area, reach, range))
			{
				ai.FailedAreas.Add(area);
				continue;
			}
			long score = Score(state, country, network, holder, area, capitalArea);
			Trace(state, country, $"  invasion candidate {area.Provinces[0]} of {holder.Tag} ({area.Provinces.Count} provinces): {score}");
			Insert(scored, area, score);
		}
		foreach ((CSupplyArea area, long score) in scored.Take(Kept))
		{
			ai.RankedAreas.Add((area, score));
		}
		AddStaging(state, country, network, capitalArea, staging);
		// The final cut: from the tail, while more than one is left, those under a tenth of the head's score.
		if (ai.RankedAreas.Count > 1)
		{
			long floor = ai.RankedAreas[0].Score / 10;
			while (ai.RankedAreas.Count > 1 && ai.RankedAreas[^1].Score < floor)
			{
				ai.RankedAreas.RemoveAt(ai.RankedAreas.Count - 1);
			}
		}
		Trace(state, country, $"invasions ranked: {string.Join(", ", ai.RankedAreas.Select(entry => $"{entry.Area.Provinces[0]}={entry.Score}"))}; failed {ai.FailedAreas.Count}");
	}

	/// <summary>
	/// The AI's own candidates: every coastal area of each of its enemies, by the enemies' order and the network's - but
	/// Germany with its capital's area threatened looks only at Norway, Sweden, Finland and Denmark, and a member of a faction
	/// at war with one never at Finland nor at Romania's, Bulgaria's or Yugoslavia's capital area.
	/// </summary>
	private static List<(CCountry, CSupplyArea)> EnemyAreas(CGameState state, CCountry country, CSupplyNetwork network,
		bool capitalThreatened)
	{
		var list = new List<(CCountry, CSupplyArea)>();
		foreach (CCountry enemy in CCountryLists.Enemies(state, country))
		{
			if (country.Tag.Value == "GER" && capitalThreatened && enemy.Tag.Value is not ("NOR" or "SWE" or "FIN" or "DEN"))
			{
				continue;
			}
			if (country.Faction.Length > 0 && enemy.Faction.Length > 0 && enemy.Tag.Value == "FIN")
			{
				continue;
			}
			foreach (CSupplyArea area in network.Areas)
			{
				if (area.Controller != enemy.Tag || area.IsLandlocked)
				{
					continue;
				}
				if (country.Faction.Length > 0 && enemy.Faction.Length > 0 && enemy.Tag.Value is "ROM" or "BUL" or "YUG"
					&& ReferenceEquals(area, network.AreaOf(enemy.ActingCapital)))
				{
					continue;
				}
				list.Add((enemy, area));
			}
		}
		return list;
	}

	/// <summary>
	/// An agent's candidates: the areas of its plan's objectives, in their order and each once - not the country's own, held
	/// by a friend or an enemy, not landlocked and holding none of the agent's front provinces.
	/// </summary>
	private static List<(CCountry, CSupplyArea)> ObjectiveAreas(CGameState state, CCountry country, CSupplyNetwork network,
		CAgent agent)
	{
		var list = new List<(CCountry, CSupplyArea)>();
		if (agent.Unit is not { } unit)
		{
			return list;
		}
		foreach (CObjective objective in unit.Plan.Objectives)
		{
			if (objective.Province <= 0 || objective.Province >= state.Provinces.Count)
			{
				continue;
			}
			CProvince province = state.Province(objective.Province);
			if (network.AreaOf(province.Id) is not { } area || province.Controller is not { } holderTag || holderTag == country.Tag)
			{
				continue;
			}
			if (!CCountryLists.IsFriend(state, country, holderTag, withAccess: false)
				&& !Movement.CMovementRules.IsEnemyIn(state, country.Tag, holderTag, province.Id))
			{
				continue;
			}
			if (list.Exists(entry => ReferenceEquals(entry.Item2, area)) || area.IsLandlocked
				|| agent.FrontProvinces.Exists(front => ReferenceEquals(network.AreaOf(front), area))
				|| state.Country(area.Controller) is not { } holder)
			{
				continue;
			}
			list.Add((holder, area));
		}
		return list;
	}

	/// <summary>
	/// A line of the planner's, for a tool's trace and the AI debugger's journal, where it keeps one for the country - the
	/// country's, not an agent's (docs/aidebug.md, section 5).
	/// </summary>
	private static void Trace(CGameState state, CCountry country, string line)
	{
		if (state.AiTrace is { } trace && trace.Country == country.Tag)
		{
			trace.Write("  " + line);
		}
		Journal.CAiJournal.Of(state, country)?.Write(new Journal.CJournalNote(state.TotalHours, 0, "invasion planner", line.Trim()));
	}

	/// <summary>
	/// Whether a candidate area touches us, gathering staging areas on the way: a neighbour with a port that is ours touches
	/// us, and goes on the staging list unless it is our capital's area; and, where the candidate is its holder's capital
	/// area, a neighbour with a port held by a friend of ours at war with that holder - not played, of our faction where
	/// both have one, not in our capital's group of areas, our subject or (we not Japan) nobody's subject and not Japan,
	/// Poland or Denmark - touches us and is a staging area too (<c>docs/mechanics/moving.md</c>, section 16).
	/// </summary>
	private static bool Touches(CGameState state, CCountry country, CSupplyNetwork network, CCountry holder, CSupplyArea area,
		CSupplyArea? capitalArea, List<CSupplyArea> staging)
	{
		bool touches = false;
		bool holdersCapital = ReferenceEquals(area, network.AreaOf(holder.ActingCapital));
		foreach (CSupplyArea beside in area.Neighbours)
		{
			if (beside.IsLandlocked)
			{
				continue;
			}
			if (beside.Controller == country.Tag)
			{
				touches = true;
				if (!ReferenceEquals(beside, capitalArea) && !staging.Contains(beside))
				{
					staging.Add(beside);
				}
				continue;
			}
			if (!holdersCapital || beside.Controller == holder.Tag || state.Country(beside.Controller) is not { } friend
				|| beside.Provinces.Count == 0)
			{
				continue;
			}
			if (!CCountryLists.IsFriend(state, country, friend.Tag, withAccess: false)
				|| !Movement.CMovementRules.IsEnemyIn(state, friend.Tag, holder.Tag, beside.Provinces[0])
				|| state.Played.Contains(friend.Tag)
				|| (country.Faction.Length > 0 && friend.Faction.Length > 0 && friend.Faction != country.Faction)
				|| (beside.RegionGroup is not null && ReferenceEquals(beside.RegionGroup, capitalArea?.RegionGroup)))
			{
				continue;
			}
			bool subject = friend.Overlord == country.Tag
				|| (country.Tag.Value != "JAP" && friend.Tag.Value is not ("JAP" or "POL" or "DEN") && friend.Overlord is null);
			if (!subject)
			{
				continue;
			}
			touches = true;
			if (!staging.Contains(beside))
			{
				staging.Add(beside);
			}
		}
		return touches;
	}

	/// <summary>
	/// The staging areas, added after the cut to ten: first the areas of the priority provinces held by a country on our
	/// side or fighting beside us and not our enemy; then each not failed, its sea route open from our capital's area (or
	/// it is failed), and one of our own only with 40 provinces of enemy-held land beside it (25 where one is its holder's
	/// capital area), scored 500 - 10500 for a priority area - and a draw on the AI's generator below a fifth of that, less
	/// 5 a province, doubled for its holder's capital area, in single precision and rounded half to even; distance nought
	/// (<c>docs/mechanics/moving.md</c>, section 16; <c>reversing/findings/FINDINGS-liveread.md</c>, section 89).
	/// </summary>
	private static void AddStaging(CGameState state, CCountry country, CSupplyNetwork network, CSupplyArea? capitalArea,
		List<CSupplyArea> staging)
	{
		CUnitAi ai = country.UnitAi;
		var priority = new List<CSupplyArea>();
		foreach (int id in ai.PriorityProvinces)
		{
			if (network.AreaOf(id) is { } area && !priority.Contains(area))
			{
				priority.Add(area);
			}
		}
		foreach (CSupplyArea area in priority)
		{
			CCountryTag holder = area.Controller;
			if (area.Provinces.Count == 0 || holder.Value == Revolts.CRebelFactions.Rebels || state.Country(holder) is null)
			{
				continue;
			}
			if ((IsSameSide(state, country, holder)
					|| (CCountryLists.FightingTogether(state, country.Tag, holder) && !CCountryLists.IsEnemy(state, country, holder)))
				&& !staging.Contains(area))
			{
				staging.Add(area);
			}
		}
		foreach (CSupplyArea area in staging)
		{
			if (ai.FailedAreas.Contains(area))
			{
				continue;
			}
			bool open = capitalArea is not null
				? CSealiftPickers.SeaRouteOpen(state, country, capitalArea, area)
				: !state.IsAtWar(country.Tag);
			if (!open)
			{
				ai.FailedAreas.Add(area);
				continue;
			}
			if (area.Controller == country.Tag && !BesideEnoughEnemyLand(state, country, network, area))
			{
				continue;
			}
			float s = priority.Contains(area) ? 10500f : 500f;
			long k = System.Math.Max(RoundEven((float)(s / 5.0)), 5);
			s = (float)(s + (double)(state.AiRandom.Next(country.Tag) % k));
			s = (float)(s - (double)(5 * area.Provinces.Count));
			if (state.Country(area.Controller) is { } holder && ReferenceEquals(network.AreaOf(holder.ActingCapital), area))
			{
				s = (float)(s * 2.0);
			}
			long score = RoundEven(s);
			Trace(state, country, $"staging area {area.Provinces[0]} ({area.Controller}, {area.Provinces.Count} provinces): {score}");
			int at = ai.RankedAreas.Count;
			while (at > 0 && ai.RankedAreas[at - 1].Score < score)
			{
				at--;
			}
			ai.RankedAreas.Insert(at, (area, score));
		}
	}

	/// <summary>One of our own areas staged from only with 40 provinces of enemy-held land beside it, 25 where one is its holder's capital area.</summary>
	private static bool BesideEnoughEnemyLand(CGameState state, CCountry country, CSupplyNetwork network, CSupplyArea area)
	{
		int provinces = 0;
		bool capital = false;
		foreach (CSupplyArea beside in area.Neighbours)
		{
			if (beside.Controller == country.Tag || beside.Provinces.Count == 0
				|| !Movement.CMovementRules.IsEnemyIn(state, country.Tag, beside.Controller, beside.Provinces[0]))
			{
				continue;
			}
			provinces += beside.Provinces.Count;
			if (state.Country(beside.Controller) is { } holder && ReferenceEquals(network.AreaOf(holder.ActingCapital), beside))
			{
				capital = true;
			}
		}
		return provinces >= (capital ? 25 : 40);
	}

	/// <summary>
	/// The original's <c>CCountry::IsSameSide</c>: not the rebels; itself, or one the other's overlord, or the two under one
	/// overlord.
	/// </summary>
	private static bool IsSameSide(CGameState state, CCountry country, CCountryTag tag)
	{
		if (tag.Value == Revolts.CRebelFactions.Rebels)
		{
			return false;
		}
		if (tag == country.Tag || country.Overlord == tag)
		{
			return true;
		}
		CCountry? other = state.Country(tag);
		return other?.Overlord == country.Tag || (country.Overlord is { } overlord && other?.Overlord == overlord);
	}

	/// <summary>Into a list kept by descending score, an equal score after its equals.</summary>
	private static void Insert(List<(CSupplyArea Area, long Score)> list, CSupplyArea area, long score)
	{
		int at = list.Count;
		while (at > 0 && list[at - 1].Score < score)
		{
			at--;
		}
		list.Insert(at, (area, score));
	}

	/// <summary>A single-precision figure rounded as the original's <c>fistp</c> rounds it: to the nearest, half to even.</summary>
	private static long RoundEven(float value)
	{
		return (long)System.Math.Round((double)value, System.MidpointRounding.ToEven);
	}

	/// <summary>
	/// Some port of the area reaches a port of the land the country may sail from, under the range, by an open sea - a port
	/// in a friend's area only where one of the country's own ports reaches it under the range, or it is in Britain's
	/// capital area (FINDINGS-moving.md, E, step 5; FINDINGS-liveread.md, section 105).
	/// </summary>
	private static bool Reachable(CGameState state, CCountry country, CSupplyArea area, List<CSupplyArea> reach, long range)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		CSupplyArea? britain = state.Country(new CCountryTag("ENG")) is { } england ? network.AreaOf(england.ActingCapital) : null;
		foreach (int port in area.Ports)
		{
			foreach (CSupplyArea from in reach)
			{
				bool friends = from.Controller != country.Tag && !ReferenceEquals(from, britain);
				foreach (int home in from.Ports)
				{
					if (Reaches(state, country, port, home, range) && (!friends || OwnReach(state, country, reach, home, range)))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	/// <summary>Under the range by sea, the original's whole distance strictly below it, and by an open sea.</summary>
	private static bool Reaches(CGameState state, CCountry country, int from, int to, long range)
	{
		long distance = CSeaTargets.Sea(state, from, to);
		return distance >= 0 && distance < range && CSealiftPickers.IsSeaRouteOpen(state, country, from, to);
	}

	/// <summary>Whether one of the country's own ports reaches that port under the range.</summary>
	private static bool OwnReach(CGameState state, CCountry country, List<CSupplyArea> reach, int port, long range)
	{
		foreach (CSupplyArea own in reach)
		{
			if (own.Controller != country.Tag)
			{
				continue;
			}
			foreach (int home in own.Ports)
			{
				if (Reaches(state, country, home, port, range))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>The area's worth: its provinces' bases, points and resources, its capital or its smallness; a draw; over its distance.</summary>
	private static long Score(CGameState state, CCountry country, CSupplyNetwork network, CCountry enemy, CSupplyArea area,
		CSupplyArea? capitalArea)
	{
		CBuilding? naval = CTheatreFigures.NavalBase(state);
		long ports = 0;
		foreach (int port in area.Ports)
		{
			ports += naval is null ? 0 : state.Province(port).BuildingMaxLevel(naval).Raw / Whole;
		}
		// Single precision throughout, each step worked in double and kept as a float, as the original's.
		bool small = area.Provinces.Count < 5 && area.Neighbours.Count == 0;
		float f = 1f;
		if (area.Provinces.Exists(country.UnitAi.PriorityProvinces.Contains))
		{
			f = 100001f;
		}
		else if (ports >= 1 && small)
		{
			f = country.Tag.Value == "GER" && state.Date.Year < 1944 ? -99f : (float)(ports * 10.0 + 50.0 + 1.0);
		}
		else if (ReferenceEquals(area, network.AreaOf(enemy.ActingCapital)))
		{
			f = (float)(System.Math.Min(area.Provinces.Count, 100) + 1.0);
			if (enemy.Overlord is not null)
			{
				f = (float)(f * 0.5);
			}
		}
		bool sovietsBeaten = SovietsBeaten(state);
		string us = country.Tag.Value;
		string them = enemy.Tag.Value;
		if (them == "GER" && sovietsBeaten && Agreements.COfferRules.IsMajor(country)
			&& ReferenceEquals(area, network.AreaOf(enemy.ActingCapital)))
		{
			f = (float)(f + 900.0);
		}
		if (us == "USA" && them == "JAP" && !sovietsBeaten)
		{
			f = (float)(f + 200.0);
			if (small)
			{
				f = (float)(f + 600.0);
			}
		}
		if (us == "JAP")
		{
			if (them == "USA" && small)
			{
				f = (float)(f + 600.0);
			}
			if (them == "HOL")
			{
				f = (float)(f + 200.0);
			}
			if (them == "PHI")
			{
				f = (float)(f + 100.0);
			}
		}
		float g = 0f;
		if (us is "ENG" or "USA")
		{
			if (Blocker(state, CSealiftPickers.GibraltarBlocker) is { } gibraltar && ReferenceEquals(network.AreaOf(gibraltar), area))
			{
				g = 120f;
			}
			if (Blocker(state, CSealiftPickers.SuezBlocker) is { } suez && ReferenceEquals(network.AreaOf(suez), area))
			{
				g = (float)(g + 120.0);
			}
		}
		// The first 60 provinces; the count walked stops at 61, and a sum over 40 or more is shared by its whole twenties.
		int walked = 0;
		foreach (int id in area.Provinces)
		{
			if (++walked > 60)
			{
				break;
			}
			CProvince p = state.Province(id);
			g = (float)(g + (double)(8 * (naval is null ? 0 : p.BuildingMaxLevel(naval).Raw / Whole)));
			if (p.Points > 0)
			{
				g = (float)(g + 40.0);
			}
			if (YieldsResource(p))
			{
				g = (float)(g + 30.0);
			}
			if (p.StrategicResource.Length > 0)
			{
				g = (float)(g + 40.0);
			}
			if (p.Owner == country.Tag)
			{
				g = (float)(g + 5.0);
			}
		}
		int twenties = walked / 20;
		if (twenties > 1)
		{
			g = (float)(g / (double)twenties);
		}
		float total = (float)((double)g + f);
		long k = RoundEven((float)(total / 5.0));
		if (k <= 5)
		{
			k = 5;
		}
		float score = (float)((double)(state.AiRandom.Next(country.Tag) % k) + total);
		if (capitalArea is not null)
		{
			long distance = PortDistance(state, area, capitalArea) / 200;
			if (distance > 0)
			{
				score = (float)(score / (double)distance);
			}
		}
		return RoundEven(score);
	}

	/// <summary>The Soviet Union owning land and past 300 of surrender or under 90 manpower: what turns the AI's eyes on Berlin.</summary>
	private static bool SovietsBeaten(CGameState state)
	{
		if (state.Country(new CCountryTag("SOV")) is not { } soviets || CCountryFacts.Of(state).OwnedCount(soviets.Tag) <= 0)
		{
			return false;
		}
		return Wars.CSurrender.Progress(state, soviets) > 300 || (float)((double)(float)soviets.Manpower.Raw / 1000.0) < 90f;
	}

	/// <summary>A province yielding crude oil, metal, energy or rare materials now.</summary>
	private static bool YieldsResource(CProvince province)
	{
		return province.CurrentProducing[Economy.EGoods.CrudeOil].Raw != 0 || province.CurrentProducing[Economy.EGoods.Metal].Raw != 0
			|| province.CurrentProducing[Economy.EGoods.Energy].Raw != 0 || province.CurrentProducing[Economy.EGoods.RareMaterials].Raw != 0;
	}

	private static int? Blocker(CGameState state, string name)
	{
		if (!state.Defines.Has(Movement.CMovementRules.MapSection, name))
		{
			return null;
		}
		int id = (int)(state.Defines[Movement.CMovementRules.MapSection, name].Raw / Whole);
		return id > 0 && id < state.Provinces.Count ? id : null;
	}


	private static long PortDistance(CGameState state, CSupplyArea a, CSupplyArea b)
	{
		long least = 1_000_000;
		foreach (int one in a.Ports)
		{
			foreach (int other in b.Ports)
			{
				least = System.Math.Min(least, CMapDistance.Between(state.Province(one), state.Province(other), state.MapWidth));
			}
		}
		return least;
	}

	/// <summary>The province whose area Britain is kept out of while Germany holds it: Oslo, by its number.</summary>
	public const int BrakedProvince = 812;

	/// <summary>The key of the type whose unlocking lets the Allies land where they are kept out.</summary>
	public static string AssaultShip => CNamedTypes.Key(ENamedType.AssaultShip);

	/// <summary>
	/// Whether the country may invade an area at all: its own land always; a faction member not its leader not without
	/// transports, nor - where the AI runs its units - under 50 IC. And the Allies' brake: a member of the faction keyed
	/// <c>allies</c> is kept out of the area of the acting capital of a great power of a faction other than Japan, and
	/// Britain out of Oslo's area too while Germany holds it, until the country has the use of the assault ship or a
	/// neighbour of the holder's fights it. The original's <c>CEU3AI_MayInvadeArea</c>; the tags, the province and the
	/// type's key are its own. See <c>docs/mechanics/moving.md</c>, section 16.
	/// </summary>
	public static bool MayInvade(CGameState state, CCountry country, CSupplyArea area)
	{
		if (area.Provinces.Count > 0 && state.Province(area.Provinces[0]).Owner == country.Tag)
		{
			return true;
		}
		List<CCountry> members = CCountryLists.FactionMembers(state, country.Faction);
		if (members.Count > 0 && !ReferenceEquals(members[0], country))
		{
			// The IC is asked only where the AI runs the country's units: a played country's agents are not held to it.
			if ((country.TotalIc < 50 && country.UnitAi.RunsUnits) || CSealift.SumCapacity(country) <= 0)
			{
				return false;
			}
		}
		if (state.Country(area.Controller) is not { } holder || !Ai.CWarTargets.Prunes(holder) || holder.Faction.Length == 0
			|| holder.Tag.Value == "JAP" || country.Faction != "allies")
		{
			return true;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		bool capital = ReferenceEquals(network.AreaOf(holder.ActingCapital), area);
		bool oslo = country.Tag.Value == "ENG" && area.Controller.Value == "GER"
			&& ReferenceEquals(network.AreaOf(BrakedProvince), area);
		if (!capital && !oslo)
		{
			return true;
		}
		if (CNamedTypes.Find(state, ENamedType.AssaultShip) is { } ship
			&& CUnitAvailability.IsUnlocked(state, country, ship) && CUnitAvailability.IsUsableBy(country, ship))
		{
			return true;
		}
		foreach (CCountry other in CCountryLists.Neighbours(state, holder))
		{
			if (!ReferenceEquals(other, country) && !other.InExile && CCountryLists.AtWar(state, other.Tag, holder.Tag))
			{
				return true;
			}
		}
		return false;
	}

	// ---- the planning

	/// <summary>
	/// The areas the country's standing invasions are bound for, as the pruning leaves them: worked out once in an hour's
	/// pass and handed to every planning that follows it, which only reads it (moving.md, section 16).
	/// </summary>
	public static HashSet<CSupplyArea> BeingInvaded(CGameState state, CCountry country)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var invaded = new HashSet<CSupplyArea>();
		foreach (CInvasion invasion in country.UnitAi.Invasions)
		{
			if (network.AreaOf(invasion.Objective) is { } area)
			{
				invaded.Add(area);
			}
		}
		return invaded;
	}

	/// <summary>
	/// Invasions made of the ranked areas. With an agent - the played country's - only units under it are taken, there is
	/// no cap, a division that would take the troops past the lift is given twice its distance where the AI's own planning
	/// passes it over, and the agent keeps the transports and brigades its invasions were short (moving.md, section 16).
	/// </summary>
	public static void Plan(CGameState state, CCountry country, CAgent? agent = null, IReadOnlySet<CSupplyArea>? beingInvaded = null)
	{
		CUnitAi ai = country.UnitAi;
		int cap = country.Tag.Value switch { "JAP" => 8, "USA" => 4, _ => 2 };
		if (agent is null ? !ai.RunsUnits : agent.Unit is null)
		{
			return;
		}
		bool heldBack = HeldBackByPreparedWar(state, country);
		if ((agent is null && (ai.Invasions.Count >= cap || ai.RankedAreas.Count == 0)) || heldBack)
		{
			Trace(state, country, $"invasions planned none: {ai.Invasions.Count} of {cap}, {ai.RankedAreas.Count} ranked, held back by a prepared war {heldBack}");
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		// Read only: what the planning makes here is not added to it (FINDINGS-invasion.md; the planner never writes the list).
		var invaded = new HashSet<CSupplyArea>(beingInvaded ?? BeingInvaded(state, country));
		if (agent is null && ai.RankedAreas.TrueForAll(entry => invaded.Contains(entry.Area)))
		{
			return;
		}
		if (agent is not null)
		{
			agent.InvasionBrigadeNeed = 0;
			agent.InvasionTransportNeed = 0;
		}
		List<CUnit> divisions = Divisions(state, country, network, agent);
		if (divisions.Count == 0)
		{
			Trace(state, country, "invasions planned none: no division free");
			return;
		}
		var fleets = new List<CUnit>();
		long lift = 0;
		foreach (CUnit fleet in country.UnitsInOrder())
		{
			if (fleet.Kind == EUnitKind.Navy && !fleet.IsRemoved && fleet.Invasion is null && fleet.Passengers.Count == 0
				&& (agent is null || ReferenceEquals(CAgentUnits.NearestAgent(fleet), agent)))
			{
				fleets.Add(fleet);
				lift += CTransport.Capacity(fleet);
			}
		}
		long reference = 4 * InfantryWeight(state);
		foreach ((CSupplyArea area, long _) in ai.RankedAreas)
		{
			if ((agent is null && ai.Invasions.Count >= cap) || lift < reference)
			{
				break;
			}
			if (invaded.Contains(area) || Skipped(state, country, area, agent))
			{
				continue;
			}
			bool enemyHeld = CCountryLists.IsEnemy(state, country, area.Controller);
			bool special = IsSpecial(state, country, area);
			// The original's enemy area: an enemy's and not one of the three special areas, which are a friend's in every
			// step below whoever holds them.
			bool hostile = enemyHeld && !special;
			int n;
			long supply = 0;
			if (hostile)
			{
				n = System.Math.Max(CAreaEnemies.Count(state, country, area), 1);
				Trace(state, country, $"invasion of {area.Provinces[0]}: enemies {n}, lift {lift}, divisions free {divisions.Count}");
				if (n * reference > 2 * lift || divisions.Count < n)
				{
					continue;
				}
			}
			else
			{
				n = Reinforcement(state, country, network, area, special, out supply);
				Trace(state, country, $"reinforcement of {area.Provinces[0]}{(special ? " (special)" : "")}: wanted {n}, supply there {supply}, lift {lift}, divisions free {divisions.Count}");
				if (n < 1)
				{
					continue;
				}
			}
			int landing = hostile || area.Ports.Count == 0 ? CLandingPicker.Pick(state, country, area, null) : NearestPort(state, country, area);
			if (landing <= 0)
			{
				Trace(state, country, "  no landing");
				continue;
			}
			long capacity = hostile || area.Ports.Count == 0 ? Capacity(state, area, landing) : PortsCapacity(state, area);
			// Tripled at an enemy great power's capital for the picking; the tests after it ask the untripled figure.
			int wanted = n;
			if (hostile && state.Country(area.Controller) is { } holder && Ai.CWarTargets.Prunes(holder)
				&& ReferenceEquals(network.AreaOf(holder.ActingCapital), area))
			{
				wanted *= 3;
			}
			var picked = new List<CUnit>();
			long weight = 0;
			long smallest = long.MaxValue;
			while (picked.Count < wanted && supply <= capacity + SupplyMargin * Whole)
			{
				CUnit? best = NearestDivision(state, country, network, divisions, picked, area, landing, lift - weight, hostile,
					agent is not null);
				if (best is null)
				{
					break;
				}
				picked.Add(best);
				supply += Supply(best);
				long mine = CTransport.Weight(best);
				weight += mine;
				smallest = System.Math.Min(smallest, mine);
			}
			Trace(state, country, $"  landing {landing}, capacity {capacity}, picked {picked.Count} of {wanted} [{string.Join("; ", picked.Select(unit => unit.Name))}], weight {weight}");
			// More troops than the lift: the agent keeps the transports short; twice the lift, the area is passed over.
			bool tooHeavy = false;
			if (hostile && weight > lift)
			{
				if (agent is not null && TransportCapacity(state) is > 0 and var perShip)
				{
					agent.InvasionTransportNeed += (int)((weight - lift) / perShip + 1);
				}
				tooHeavy = weight > 2 * lift;
			}
			// Too few picked: the agent keeps the brigades short, and the area is passed over.
			if (picked.Count < 1 || (hostile && picked.Count < n))
			{
				if (agent is not null)
				{
					agent.InvasionBrigadeNeed += n - picked.Count;
				}
				continue;
			}
			if (tooHeavy)
			{
				continue;
			}
			(List<CUnit> transports, List<CUnit> escorts) = Fleets(state, fleets, landing, weight);
			long chosen = transports.Sum(CTransport.Capacity);
			Trace(state, country, $"  transports {transports.Count} carrying {chosen}, escorts {escorts.Count}");
			if (transports.Count == 0 || chosen < smallest)
			{
				continue;
			}
			var invasion = new CInvasion(country.Tag, landing);
			foreach (CUnit unit in picked)
			{
				invasion.Add(unit);
				divisions.Remove(unit);
			}
			foreach (CUnit fleet in transports.Concat(escorts))
			{
				invasion.Add(fleet);
				fleets.Remove(fleet);
			}
			ai.Invasions.Add(invasion);
		}
	}

	/// <summary>
	/// Whether a war the country prepares holds its invasions back: while it prepares any, each neighbour it prepares war on
	/// stops the planning unless the country is a great power and the neighbour is not - a major or more than 100 IC, as
	/// the pruning asks - and until a month after the war was first prepared. A war prepared on a country not beside it
	/// stops nothing (moving.md, section 16; read on the listing 2026-11-28).
	/// </summary>
	public static bool HeldBackByPreparedWar(CGameState state, CCountry country)
	{
		if (!Ai.CWarTargets.IsPreparingWar(state, country))
		{
			return false;
		}
		foreach (CCountry neighbour in CCountryLists.Neighbours(state, country))
		{
			if (!Ai.CWarTargets.IsPreparingWarWith(state, country, neighbour.Tag))
			{
				continue;
			}
			if (!Ai.CWarTargets.Prunes(country) || Ai.CWarTargets.Prunes(neighbour))
			{
				return true;
			}
			if (Ai.CWarTargets.Find(country, neighbour.Tag) is { } entry
				&& Agreements.COfferRules.AddMonths(entry.Hour, 1) > state.TotalHours)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>What one transport ship carries, whole, or nought where the type is not there.</summary>
	private static long TransportCapacity(CGameState state)
	{
		return CNamedTypes.Find(state, ENamedType.TransportShip) is { } transport
			? transport.Stats[CTransport.TransportCapability].Raw / Whole
			: 0;
	}

	/// <summary>
	/// The original's <c>COwnerArea_IsWellPorted</c>: its ports' naval bases' working levels, summed, over its provinces, more
	/// than half a level a province.
	/// </summary>
	private static bool IsWellPorted(CGameState state, CSupplyArea area)
	{
		if (area.Provinces.Count == 0 || CTheatreFigures.NavalBase(state) is not { } naval)
		{
			return false;
		}
		long levels = 0;
		foreach (int port in area.Ports)
		{
			levels += state.Province(port).BuildingLevel(naval).Raw;
		}
		return levels / area.Provinces.Count > 500;
	}

	/// <summary>
	/// Britain and its dominions up to 1941 treat the areas of Paris, Brugge and Amsterdam as a friend's to reinforce,
	/// whoever holds them, five divisions at most.
	/// </summary>
	private static bool IsSpecial(CGameState state, CCountry country, CSupplyArea area)
	{
		return country.Tag.Value is "ENG" or "NZL" or "CAN" or "SAF" or "AST" && state.Date.Year <= 1941
			&& (area.Provinces.Contains(Paris) || area.Provinces.Contains(Brugge) || area.Provinces.Contains(Amsterdam));
	}

	private const int Paris = 2613;
	private const int Brugge = 2137;
	private const int Amsterdam = 1910;

	/// <summary>
	/// How many divisions a friend's area - or a special one - wants sent: one, and one for each enemy land unit in the enemy
	/// areas beside it, less one for each land unit of ours that is no headquarters already in its group of areas, each we
	/// lent its holder there and each of our invasions' bound for it; at most 5 for a special area, 20 otherwise. The
	/// supplies those units of ours use are what the force's supplies start from.
	/// </summary>
	private static int Reinforcement(CGameState state, CCountry country, CSupplyNetwork network, CSupplyArea area, bool special,
		out long supply)
	{
		supply = 0;
		int n = 1;
		foreach (CSupplyArea beside in area.Neighbours)
		{
			if (CCountryLists.IsEnemy(state, country, beside.Controller))
			{
				n += CAreaEnemies.Count(state, country, beside, uncapped: true);
			}
		}
		CSupplyGroup? group = area.RegionGroup;
		foreach (CUnit unit in country.UnitsInOrder())
		{
			if (unit.IsRemoved || !CTheatres.IsLand(unit) || CArmyRole.Of(unit) == CArmyRole.Headquarters)
			{
				continue;
			}
			bool there = group is not null && ReferenceEquals(network.AreaOf(unit.Location)?.RegionGroup, group);
			bool bound = unit.Invasion is { } invasion && group is not null
				&& ReferenceEquals(network.AreaOf(invasion.Objective)?.RegionGroup, group);
			if (there || bound)
			{
				n--;
				supply += Supply(unit);
			}
		}
		if (state.Country(area.Controller) is { } holder && holder.Tag != country.Tag)
		{
			foreach (CUnit unit in holder.UnitsInOrder())
			{
				if (!unit.IsRemoved && CTheatres.IsLand(unit) && unit.Lender == country.Tag && group is not null
					&& ReferenceEquals(network.AreaOf(unit.Location)?.RegionGroup, group))
				{
					n--;
					supply += Supply(unit);
				}
			}
		}
		return System.Math.Min(n, special ? 5 : 20);
	}

	/// <summary>
	/// A friend's area is landed at its port nearest our true capital, the distance times 3000 over the working level of
	/// its naval base - the plain distance at none; the first of equals.
	/// </summary>
	private static int NearestPort(CGameState state, CCountry country, CSupplyArea area)
	{
		CBuilding? naval = CTheatreFigures.NavalBase(state);
		CProvince? capital = country.Capital > 0 ? state.Province(country.Capital) : null;
		int best = 0;
		double least = double.MaxValue;
		foreach (int port in area.Ports)
		{
			CProvince p = state.Province(port);
			double distance = capital is null ? 0 : CMapDistance.Between(capital, p, state.MapWidth);
			long level = naval is null ? 0 : p.BuildingLevel(naval).Raw / Whole;
			double score = level > 0 ? distance * 3000 / level : distance;
			if (score < least)
			{
				least = score;
				best = port;
			}
		}
		return best;
	}

	/// <summary>What a friend's area's ports land in a day between them.</summary>
	private static long PortsCapacity(CGameState state, CSupplyArea area)
	{
		long capacity = 0;
		foreach (int port in area.Ports)
		{
			capacity += CConvoyRules.PortCapacity(state, state.Province(port));
		}
		return capacity;
	}

	/// <summary>The year rules: Britain's dominions before 1942, Germany's London before 1943 - that one not for an agent.</summary>
	private static bool Skipped(CGameState state, CCountry country, CSupplyArea area, CAgent? agent)
	{
		int year = state.Date.Year;
		if (country.Tag.Value is "NZL" or "CAN" or "SAF" or "AST" && year < 1942)
		{
			return true;
		}
		return agent is null && country.Tag.Value == "GER" && year <= 1942 && area.Provinces.Contains(1964);
	}

	/// <summary>What the landing and the area's ports within reach of it can land in a day.</summary>
	private static long Capacity(CGameState state, CSupplyArea area, int landing)
	{
		CProvince beach = state.Province(landing);
		long capacity = CConvoyRules.PortCapacity(state, beach);
		foreach (int port in area.Ports)
		{
			long squared = CMapDistance.Squared(beach, state.Province(port), state.MapWidth);
			if (squared >= PortRadius)
			{
				continue;
			}
			long share = (PortRadius - squared) * Whole / PortRadius;
			capacity += (share * CConvoyRules.PortCapacity(state, state.Province(port)) / Whole + Whole / 2) / Whole * Whole;
		}
		return capacity;
	}

	/// <summary>
	/// The divisions fit and spare enough to be taken: two brigades, ashore, ready, from land with more than it needs - and,
	/// with an agent given, only its own.
	/// </summary>
	private static List<CUnit> Divisions(CGameState state, CCountry country, CSupplyNetwork network, CAgent? given)
	{
		var list = new List<CUnit>();
		CSupplyArea? capitalArea = network.AreaOf(country.ActingCapital);
		// The count and the need are kept for the area of the unit before alone, made again with this unit's agent
		// whenever the area changes; those taken from the area so far are counted off each time (FINDINGS-liveread.md,
		// section 100).
		CSupplyArea? lastArea = null;
		long have = 0;
		long need = 0;
		foreach (CUnit unit in country.UnitsInOrder())
		{
			if (unit.Kind != EUnitKind.Division || unit.IsRemoved || unit.SubUnits.Count < 2 || unit.Transport is not null
				|| unit.Invasion is not null || CAgentUnits.NearestAgent(unit) is not { } agent
				|| (given is not null && !ReferenceEquals(agent, given))
				|| network.AreaOf(unit.Location) is not { } area || area.IsLandlocked)
			{
				continue;
			}
			if (!ReferenceEquals(area, capitalArea) && area.RegionGroup is { } group && CAreaHostility.GroupBordersEnemy(state, group))
			{
				continue;
			}
			int role = CArmyRole.Of(unit);
			if (role is CArmyRole.Garrison or CArmyRole.Airborne)
			{
				continue;
			}
			CUnitShares.Of(state, unit, out long strength, out long organisation);
			if (organisation < ReadyOrganisation || strength < ReadyStrength)
			{
				continue;
			}
			if (!ReferenceEquals(area, lastArea))
			{
				lastArea = area;
				need = CPlanPowers.NeedOf(state, country, agent, area);
				have = 0;
				foreach (CUnit other in agent.Land)
				{
					if (other.Kind == EUnitKind.Division && ReferenceEquals(network.AreaOf(other.Location), area))
					{
						have++;
					}
				}
			}
			long left = have;
			foreach (CUnit taken in list)
			{
				if (ReferenceEquals(network.AreaOf(taken.Location), area))
				{
					left--;
				}
			}
			// The need halved in the capital's area, unless it borders hostile land or is well ported.
			left -= ReferenceEquals(area, capitalArea) && !CAreaHostility.TouchesHostileArea(state, area) && !IsWellPorted(state, area)
				? need / 2 : need;
			if (left > 0 || role == CArmyRole.Marine)
			{
				list.Add(unit);
			}
		}
		return list;
	}

	private static CUnit? NearestDivision(CGameState state, CCountry country, CSupplyNetwork network, List<CUnit> divisions,
		List<CUnit> picked, CSupplyArea target, int landing, long liftLeft, bool hostile, bool withAgent)
	{
		CUnit? best = null;
		long least = long.MaxValue;
		foreach (CUnit unit in divisions)
		{
			if (picked.Contains(unit) || network.AreaOf(unit.Location) is not { } own || own.Ports.Count == 0)
			{
				continue;
			}
			int role = CArmyRole.Of(unit);
			// Armour and garrisons stay out of a landing on enemy ground, and go to a friend's.
			if ((hostile && role is CArmyRole.Armour or CArmyRole.Garrison)
				|| ReferenceEquals(network.AreaOf(CAgentUnits.DestinationOrPlace(unit))?.RegionGroup, target.RegionGroup))
			{
				continue;
			}
			// Past the lift: the AI's own planning passes the division over, an agent's counts it at twice its distance.
			long factor = 1;
			if (CTransport.Weight(unit) > liftLeft)
			{
				if (!withAgent)
				{
					continue;
				}
				factor = 2;
			}
			long distance = CSeaTargets.Sea(state, own.Ports[0], landing);
			if (distance < 0)
			{
				continue;
			}
			long key = distance * Whole;
			key = role == CArmyRole.Marine ? key / 2 : role == CArmyRole.Fast ? key * 2 : key;
			key *= factor;
			if (key < least)
			{
				least = key;
				best = unit;
			}
		}
		return best;
	}

	/// <summary>Transports until they carry the troops and escorts until their power is half the troops' weight, the nearest of each a round.</summary>
	private static (List<CUnit>, List<CUnit>) Fleets(CGameState state, List<CUnit> fleets, int landing, long weight)
	{
		var transports = new List<CUnit>();
		var escorts = new List<CUnit>();
		long lift = 0;
		long power = 0;
		long wanted = weight * Whole / 2;
		while (lift < weight || power < wanted)
		{
			CUnit? transport = null;
			CUnit? escort = null;
			long nearestTransport = long.MaxValue;
			long nearestEscort = long.MaxValue;
			foreach (CUnit fleet in fleets)
			{
				if (transports.Contains(fleet) || escorts.Contains(fleet) || !Fit(state, fleet))
				{
					continue;
				}
				long distance = CSeaTargets.Sea(state, fleet.Location, landing);
				if (distance < 0)
				{
					continue;
				}
				long d = distance + 500;
				CShipCensus census = CShipCensus.Of(fleet);
				if (census.Transports > 0)
				{
					if (lift < weight && d < nearestTransport)
					{
						nearestTransport = d;
						transport = fleet;
					}
				}
				else if (power < wanted)
				{
					long key = census.Submarines > 0 ? d * 100 : census.Carriers > 0 ? d / 3 : census.Capitals > 0 ? d / 2 : d;
					if (key < nearestEscort)
					{
						nearestEscort = key;
						escort = fleet;
					}
				}
			}
			if (transport is null && escort is null)
			{
				break;
			}
			if (transport is not null)
			{
				transports.Add(transport);
				lift += CTransport.Capacity(transport);
				power += CUnitPower.Of(transport);
			}
			if (escort is not null)
			{
				escorts.Add(escort);
				power += CUnitPower.Of(escort);
			}
		}
		return (transports, escorts);
	}

	private static bool Fit(CGameState state, CUnit fleet)
	{
		foreach (CSubUnit ship in fleet.SubUnits)
		{
			if (CFleetRegroup.StrengthShare(state, ship) < ReadyStrength || CFleetRegroup.OrganisationShare(state, ship) < ReadyOrganisation)
			{
				return false;
			}
		}
		return fleet.SubUnits.Count > 0;
	}

	/// <summary>A unit's supplies a day, in thousandths.</summary>
	private static long Supply(CUnit unit)
	{
		long sum = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			sum += brigade.Stats[CUnitSupply.SupplyStatistic].Raw;
		}
		return sum;
	}

	/// <summary>An infantry brigade's weight aboard, the measure of the lift the AI wants before it invades at all.</summary>
	private static long InfantryWeight(CGameState state)
	{
		return CNamedTypes.Find(state, ENamedType.InfantryBrigade) is { } infantry
			? infantry.Stats[CSubUnitType.TransportWeight].Raw / Whole
			: 1;
	}

	// ---- the pruning

	/// <summary>
	/// Finished invasions dropped; for a country the AI runs, those whose area is neither ranked nor beside a ranked one; for
	/// the played country, those whose area holds none of its agents' plan objectives.
	/// </summary>
	public static void Prune(CGameState state, CCountry country)
	{
		CUnitAi ai = country.UnitAi;
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		foreach (CInvasion invasion in ai.Invasions.ToArray())
		{
			bool drop = invasion.IsFinished;
			if (!drop)
			{
				CSupplyArea? area = network.AreaOf(invasion.Objective);
				// The AI's own: while its area or one beside it is ranked. The played country's: while one of its agents has
				// a plan objective in that area (FINDINGS-invasion.md; CEU3AI_PruneInvasions).
				drop = area is null || (ai.RunsUnits
					? !ai.RankedAreas.Exists(entry => ReferenceEquals(entry.Area, area) || entry.Area.Neighbours.Contains(area))
					: !ai.Agents.Exists(agent => agent.Unit is { } unit
						&& unit.Plan.Objectives.Exists(objective => objective.Province > 0 && objective.Province < state.Provinces.Count
							&& ReferenceEquals(network.AreaOf(objective.Province), area))));
			}
			if (!drop)
			{
				continue;
			}
			foreach (CUnit fleet in invasion.Fleets)
			{
				if (fleet.IsRemoved)
				{
					continue;
				}
				if (state.Province(fleet.Location).IsSea == false)
				{
					foreach (CUnit passenger in fleet.Passengers.ToArray())
					{
						state.Outbox.Add(new Commands.CUnloadUnitCommand(country.Tag, passenger.Id));
					}
				}
				if (fleet.Base > 0)
				{
					state.Outbox.Add(new Commands.CSetUnitOrderCommand(country.Tag, fleet.Id, EUnitOrder.Rebase, fleet.Base));
				}
			}
			invasion.Release();
			ai.Invasions.Remove(invasion);
		}
	}
}

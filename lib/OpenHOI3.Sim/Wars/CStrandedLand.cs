using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// Land in no area handed to the enemy beside it, in each province's hour: an owned province with one level of
/// infrastructure or none, whose holder has no ground of its own or a friend's beside it that keeps it, goes to the enemy
/// that holds the ground around it. See <c>docs/mechanics/war.md</c>, section 11.
/// </summary>
public static class CStrandedLand
{
	/// <summary>
	/// The original's middle of <c>RunHourlyProvincePass</c>. Nothing for the sea, land nobody owns, or a province in a
	/// real area. Otherwise its land neighbours are walked in the order of its ways out, the impassable ones left out:
	/// <list type="bullet">
	/// <item>where any is in a real area, the province goes to the holder of the last such neighbour that is an enemy of
	/// its holder - none where its holder is the rebels - unless one such neighbour's ground is ground its holder may
	/// operate in, its own among it, which keeps it where it is - the original's;</item>
	/// <item>where none is, every hour the original's rule (<see cref="Alone"/>); and once a week, at the hour the
	/// agents' areas are set again (<see cref="IsWeeklyHour"/>), the province and the friends' land in no area joined to
	/// it as one stranded block (<see cref="Stranded"/>), kept where any of it is kept by a real area beside it, and
	/// otherwise handed over whole - which the original does not do (<c>docs/compatibility.md</c>, entry 53).</item>
	/// </list>
	/// The change has its consequences and is peaceful. Answers whether the province changed hands.
	/// </summary>
	public static bool Run(CGameState state, CProvince province)
	{
		if (province.IsSea || province.Owner is null || state.Country(province.Controller) is not { } holder)
		{
			return false;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		if (network.AreaOf(province.Id) is not null)
		{
			return false;
		}
		if (BesideArea(state, network, holder, province, out CCountryTag? taker))
		{
			if (taker is not { } to)
			{
				return false;
			}
			CProvinceHands.SetController(state, province, to, consequences: true, peaceful: true);
			return province.Controller == to;
		}
		if (state.Profile is not { } profile)
		{
			return IsWeeklyHour(state) ? Stranded(state, network, holder, province) : Alone(state, holder, province);
		}
		long start = System.Diagnostics.Stopwatch.GetTimestamp();
		bool weekly = IsWeeklyHour(state);
		bool changed = weekly ? Stranded(state, network, holder, province) : Alone(state, holder, province);
		profile.Add(weekly ? BlocksPart : AlonePart, System.Diagnostics.Stopwatch.GetTimestamp() - start);
		return changed;
	}

	/// <summary>The profile's parts: the week's walk of the blocks, and the original's look at land alone every hour.</summary>
	private const string BlocksPart = CTickProfile.PartPrefix + "the stranded blocks walked";
	private const string AlonePart = CTickProfile.PartPrefix + "the stranded land looked at alone";

	/// <summary>
	/// The hour the blocks are looked at: hour 1 of a day of the year divisible by 7, counted from nought on 1 January -
	/// the original's own week, at which each agent's area is set again (<c>docs/mechanics/agents.md</c>, section 3).
	/// Of the date alone, so the same after a load.
	/// </summary>
	public static bool IsWeeklyHour(CGameState state)
	{
		CDate date = state.Date;
		int dayOfYear = date.DayNumber - new CDate(date.Year, 1, 1).DayNumber;
		return state.TotalHours % CGameState.HoursPerDay == 1 && dayOfYear % 7 == 0;
	}

	/// <summary>
	/// The original's rule for a province in no area with no land neighbour in a real area, every hour: its land
	/// neighbours walked in the order of its ways out, the impassable ones left out, it stays where one is held by its
	/// holder's side or a country fighting beside it that is no enemy, and goes to the enemy holding the first of them
	/// where every enemy among them is that one - at the first enemy that is not, it stays. Its consequences, peaceful.
	/// </summary>
	private static bool Alone(CGameState state, CCountry holder, CProvince province)
	{
		CCountryTag? first = null;
		bool any = false;
		CCountryTag? taker = null;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable)
			{
				continue;
			}
			CProvince neighbour = state.Province(edge.To);
			if (neighbour.IsSea)
			{
				continue;
			}
			CCountryTag? tag = neighbour.Controller;
			if (!any)
			{
				first = tag;
				any = true;
			}
			if (!CRebelFactions.IsRebels(tag) && state.Country(tag) is { } other && IsFriend(state, holder, other))
			{
				return false;
			}
			if (CMovementRules.IsEnemy(state, holder.Tag, tag))
			{
				if (tag != first)
				{
					return false;
				}
				taker = tag;
			}
		}
		if (taker is not { } to)
		{
			return false;
		}
		CProvinceHands.SetController(state, province, to, consequences: true, peaceful: true);
		return province.Controller == to;
	}

	/// <summary>
	/// The original's walk for a province in no area with a land neighbour in a real area: answers whether it has one,
	/// and the enemy it goes to - the holder of the last such neighbour that is an enemy of its holder, none where its
	/// holder is the rebels, and none where one such neighbour's ground is ground its holder may operate in.
	/// </summary>
	private static bool BesideArea(CGameState state, CSupplyNetwork network, CCountry holder, CProvince province,
		out CCountryTag? taker)
	{
		taker = null;
		bool beside = false;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable)
			{
				continue;
			}
			CProvince neighbour = state.Province(edge.To);
			if (neighbour.IsSea || network.AreaOf(neighbour.Id) is null)
			{
				continue;
			}
			beside = true;
			if (state.Country(neighbour.Controller) is { } other && CSupplyRelations.CanOperateIn(state, holder, other))
			{
				taker = null;
				return true;
			}
			if (CMovementRules.IsEnemy(state, holder.Tag, neighbour.Controller) && !CRebelFactions.IsRebels(holder.Tag))
			{
				taker = neighbour.Controller;
			}
		}
		return beside;
	}

	/// <summary>
	/// A province in no area with no land neighbour in a real area. **Its block** is found by a walk from it, breadth first,
	/// each province's ways out in their order, the impassable ones and the sea left out: a neighbour held by its holder's
	/// side - its own among it - or by a country fighting beside it that is no enemy is a friend's, and a friend's
	/// neighbour with no land neighbour in a real area joins the block and is walked in turn. **The block is kept** where
	/// a friend's neighbour has a land neighbour in a real area and would stay by that walk (<see cref="BesideArea"/>,
	/// for its own holder); a friend's neighbour that would go keeps nothing and is passed over. Every other neighbour of
	/// the block is outside it, each once, in the order met. Of those, where the enemies of the holder are one country,
	/// it takes the block if it holds the first; **where they are two or more, the one holding the most takes it, ties to
	/// the one met first**. The order is the walk's from the block's lowest-numbered province - the first the hour reaches
	/// - wherever the walk began, so every province of a block held by one country is answered alike. Taken, every
	/// province of the block whose holder the taker is an enemy of goes to it at once, in the walk's order, so a block
	/// never parts by the order the hour reaches its provinces. With no friend beside it the block is the province alone
	/// and this is the original's rule but for two or more enemies, where the original keeps the province for good
	/// (<c>docs/compatibility.md</c>, entry 53). Answers whether the province changed hands.
	/// </summary>
	private static bool Stranded(CGameState state, CSupplyNetwork network, CCountry holder, CProvince province)
	{
		if (!Walk(state, network, holder, province, out List<CProvince> block, out List<CProvince> outside))
		{
			return false;
		}
		CProvince lowest = province;
		foreach (CProvince member in block)
		{
			if (member.Id < lowest.Id)
			{
				lowest = member;
			}
		}
		if (lowest != province)
		{
			Walk(state, network, holder, lowest, out block, out outside);
		}
		if (Taker(state, holder, outside) is not { } to)
		{
			return false;
		}
		bool changed = false;
		foreach (CProvince taken in block)
		{
			if (CMovementRules.IsEnemy(state, taken.Controller, to))
			{
				CProvinceHands.SetController(state, taken, to, consequences: true, peaceful: true);
				changed |= taken.Controller == to;
			}
		}
		return changed;
	}

	/// <summary>
	/// The walk of <see cref="Stranded"/> from <paramref name="start"/>, friends told by <paramref name="holder"/>: the
	/// block and its neighbours outside it in the order met, or false where a friend's neighbour keeps the block. The
	/// same holder gives the same block, and the same answer, from any of its provinces.
	/// </summary>
	private static bool Walk(CGameState state, CSupplyNetwork network, CCountry holder, CProvince start,
		out List<CProvince> block, out List<CProvince> outside)
	{
		block = new List<CProvince> { start };
		outside = new List<CProvince>();
		var met = new HashSet<int> { start.Id };
		for (int i = 0; i < block.Count; i++)
		{
			foreach (CProvinceEdge edge in block[i].Edges)
			{
				if (edge.Kind == EProvinceEdgeKind.Impassable)
				{
					continue;
				}
				CProvince neighbour = state.Province(edge.To);
				if (neighbour.IsSea || !met.Add(neighbour.Id))
				{
					continue;
				}
				CCountryTag? tag = neighbour.Controller;
				if (!CRebelFactions.IsRebels(tag) && state.Country(tag) is { } other && IsFriend(state, holder, other))
				{
					if (!BesideArea(state, network, other, neighbour, out CCountryTag? taker))
					{
						block.Add(neighbour);
					}
					else if (taker is null)
					{
						return false;
					}
					continue;
				}
				outside.Add(neighbour);
			}
		}
		return true;
	}

	/// <summary>Ground the holder's side holds, its own among it, or a country's fighting beside it that is no enemy.</summary>
	private static bool IsFriend(CGameState state, CCountry holder, CCountry other) =>
		CSupplyRelations.IsSameSide(holder, other)
		|| CSupplyRelations.IsFightingWith(state, holder, other) && !CMovementRules.IsEnemy(state, holder.Tag, other.Tag);

	/// <summary>
	/// Who takes a stranded block, of the neighbours outside it in the order met: where one country holds the enemy
	/// neighbours, that one if it holds the first of them, as the original's; where two or more do, the one holding the
	/// most, ties to the one met first.
	/// </summary>
	private static CCountryTag? Taker(CGameState state, CCountry holder, List<CProvince> outside)
	{
		CCountryTag? first = outside.Count > 0 ? outside[0].Controller : null;
		var enemies = new List<CCountryTag>();
		var held = new List<int>();
		foreach (CProvince neighbour in outside)
		{
			if (neighbour.Controller is { } enemy && CMovementRules.IsEnemy(state, holder.Tag, enemy))
			{
				int at = enemies.IndexOf(enemy);
				if (at < 0)
				{
					enemies.Add(enemy);
					held.Add(1);
				}
				else
				{
					held[at]++;
				}
			}
		}
		if (enemies.Count == 0)
		{
			return null;
		}
		if (enemies.Count == 1)
		{
			return enemies[0] == first ? enemies[0] : null;
		}
		int most = 0;
		for (int i = 1; i < enemies.Count; i++)
		{
			if (held[i] > held[most])
			{
				most = i;
			}
		}
		return enemies[most];
	}
}

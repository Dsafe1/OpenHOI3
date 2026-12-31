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
	/// <item>where none is, every hour the original's rule (<see cref="Alone"/>); and, in an enhanced game whose mod
	/// names the choice <see cref="Rules.EChoice.StrandedLandBlocks"/>, once a week, at the hour the agents' areas are set again
	/// (<see cref="Agents.CAgentWeek.IsWeeklyHour"/>), where that rule keeps it, the province and the friends' land in no area joined to it
	/// as one stranded block (<see cref="Stranded"/>), kept where its side's ground in an area keeps any of it, and
	/// otherwise handed over whole to an enemy whose land beside it is anchored - which the original does not do.</item>
	/// </list>
	/// Under an enhanced game's fix <see cref="Rules.EFix.RebelsLeaveStrandedLand"/> the rebels' ground beside it is passed
	/// over by both rules, so none goes to them, and what they hold goes back (<see cref="FromRebels"/>).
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
		if (CRebelFactions.IsRebels(holder.Tag) && state.Rules.Has(Rules.EFix.RebelsLeaveStrandedLand))
		{
			return FromRebels(state, network, province);
		}
		if (BesideArea(state, network, holder, province, out _, out CCountryTag? taker))
		{
			if (taker is not { } to)
			{
				return false;
			}
			CProvinceHands.SetController(state, province, to, consequences: true, peaceful: true);
			return province.Controller == to;
		}
		long start = System.Diagnostics.Stopwatch.GetTimestamp();
		bool changed = Alone(state, holder, province);
		long looked = System.Diagnostics.Stopwatch.GetTimestamp();
		state.Profile?.Add(AlonePart, looked - start);
		if (changed || !Agents.CAgentWeek.IsWeeklyHour(state) || !state.Rules.Chooses(Rules.EChoice.StrandedLandBlocks))
		{
			return changed;
		}
		changed = Stranded(state, network, holder, province);
		state.Profile?.Add(BlocksPart, System.Diagnostics.Stopwatch.GetTimestamp() - looked);
		return changed;
	}

	/// <summary>
	/// The fix's: a province in no area the rebels hold stays theirs while they hold a land neighbour in a real area, or a
	/// land unit of theirs stands in it. Otherwise it goes back as if its owner had held it all along: to the owner's enemy
	/// the original's rule would hand it to beside an area, and else to its owner - never to a neighbour at war with
	/// neither, though the rebels are everybody's enemy. Answers whether the province changed hands.
	/// </summary>
	private static bool FromRebels(CGameState state, CSupplyNetwork network, CProvince province)
	{
		if (state.Country(province.Owner) is not { } owner || CRebelFactions.IsRebels(owner.Tag))
		{
			return false;
		}
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind != EProvinceEdgeKind.Impassable && CRebelFactions.IsRebels(state.Province(edge.To).Controller)
				&& network.AreaOf(edge.To) is not null)
			{
				return false;
			}
		}
		foreach (Units.CUnit unit in state.Positions.Of(province.Id))
		{
			if (CMovementRules.IsLandUnit(unit) && CRebelFactions.IsRebels(unit.Owner))
			{
				return false;
			}
		}
		BesideArea(state, network, owner, province, out _, out CCountryTag? taker);
		CCountryTag to = taker ?? owner.Tag;
		CProvinceHands.SetController(state, province, to, consequences: true, peaceful: true);
		return province.Controller == to;
	}

	/// <summary>Whether the rebels' ground is passed over: the fix's, where the original hands them the land beside it.</summary>
	private static bool PassesOver(CGameState state, CCountryTag? tag) =>
		CRebelFactions.IsRebels(tag) && state.Rules.Has(Rules.EFix.RebelsLeaveStrandedLand);

	/// <summary>The profile's parts: the week's walk of the blocks, and the original's look at land alone every hour.</summary>
	private const string BlocksPart = CTickProfile.PartPrefix + "the stranded blocks walked";
	private const string AlonePart = CTickProfile.PartPrefix + "the stranded land looked at alone";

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
			if (PassesOver(state, tag))
			{
				continue;
			}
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
	/// holder is the rebels, and none where one such neighbour's ground is ground its holder may operate in, which is
	/// <paramref name="kept"/>. Beside an area with neither - a neutral's ground, or the rebels holding it - it stays
	/// too, but nothing of its side's keeps it.
	/// </summary>
	private static bool BesideArea(CGameState state, CSupplyNetwork network, CCountry holder, CProvince province,
		out bool kept, out CCountryTag? taker)
	{
		kept = false;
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
				kept = true;
				taker = null;
				return true;
			}
			if (CMovementRules.IsEnemy(state, holder.Tag, neighbour.Controller) && !CRebelFactions.IsRebels(holder.Tag)
				&& !PassesOver(state, neighbour.Controller))
			{
				taker = neighbour.Controller;
			}
		}
		return beside;
	}

	/// <summary>
	/// A province in no area with no land neighbour in a real area, which the original's rule keeps, at the week's hour.
	/// **Its block** is found by a walk from it, breadth first, each province's ways out in their order, the impassable
	/// ones and the sea left out: a neighbour held by its holder's side - its own among it - or by a country fighting
	/// beside it that is no enemy is a friend's. A friend's neighbour **keeps the block** where it has a land neighbour in
	/// a real area that its own holder may operate in (<see cref="BesideArea"/>'s kept); where it has one held by an
	/// enemy of its holder, it would go by the original's rule, keeps nothing and is passed over; and otherwise - none, or
	/// only a neutral's - it joins the block and is walked in turn. Every other neighbour of the block is outside it,
	/// each once, in the order met. **An enemy's province outside counts only where it is anchored**
	/// (<see cref="Anchored"/>): kept by its own side's ground in an area, or joined to such through its side's land in no
	/// area - so two blocks stranded against each other leave each other where they are. Of the counted, where the
	/// enemies are one country, it takes the block if it holds the first; **where they are two or more, the one holding
	/// the most takes it, ties to the one met first**. The order is the walk's from the block's lowest-numbered province -
	/// the first the hour reaches - wherever the walk began, so every province of a block held by one country is
	/// answered alike. Taken, every province of the block whose holder the taker is an enemy of goes to it at once, in
	/// the walk's order, so a block never parts by the order the hour reaches its provinces. The enhanced game's choice
	/// <see cref="Rules.EChoice.StrandedLandBlocks"/> alone. Answers whether the province changed hands.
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
		if (Taker(state, network, holder, outside) is not { } to)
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
	/// same holder gives the same block, and the same answer, from any of its provinces. The start is taken into the
	/// block as it is.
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
					BesideArea(state, network, other, neighbour, out bool kept, out CCountryTag? taker);
					if (kept)
					{
						return false;
					}
					if (taker is null)
					{
						block.Add(neighbour);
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
	/// Who takes a stranded block, of the neighbours outside it in the order met, an enemy's that is not anchored left
	/// out as if it were not there: where one country holds the enemy neighbours, that one if it holds the first of
	/// them, as the original's; where two or more do, the one holding the most, ties to the one met first.
	/// </summary>
	private static CCountryTag? Taker(CGameState state, CSupplyNetwork network, CCountry holder, List<CProvince> outside)
	{
		var anchored = new Dictionary<int, bool>();
		CCountryTag? first = null;
		bool any = false;
		var enemies = new List<CCountryTag>();
		var held = new List<int>();
		foreach (CProvince neighbour in outside)
		{
			bool enemyHeld = neighbour.Controller is { } tag && CMovementRules.IsEnemy(state, holder.Tag, tag);
			if (enemyHeld && !Anchored(state, network, neighbour, anchored))
			{
				continue;
			}
			if (!any)
			{
				first = neighbour.Controller;
				any = true;
			}
			if (enemyHeld && neighbour.Controller is { } enemy)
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

	/// <summary>
	/// Whether an enemy's province beside a block is **anchored**, for its own holder: kept by ground in an area its
	/// holder may operate in beside it, or, beside none - or only a neutral's - joined through its side's land in no area
	/// to a province so kept (the same walk as <see cref="Walk"/>'s, from it). One beside an enemy's ground in an area
	/// would go by the original's rule and is not; nor is the rebels'. Every province the walk takes in answers alike,
	/// kept in <paramref name="known"/> for the rest of the block's look.
	/// </summary>
	private static bool Anchored(CGameState state, CSupplyNetwork network, CProvince province, Dictionary<int, bool> known)
	{
		if (known.TryGetValue(province.Id, out bool was))
		{
			return was;
		}
		if (CRebelFactions.IsRebels(province.Controller) || state.Country(province.Controller) is not { } holder)
		{
			return known[province.Id] = false;
		}
		BesideArea(state, network, holder, province, out bool kept, out CCountryTag? taker);
		if (kept || taker is not null)
		{
			return known[province.Id] = kept;
		}
		bool anchored = !Walk(state, network, holder, province, out List<CProvince> block, out _);
		foreach (CProvince member in block)
		{
			if (member.Controller == province.Controller)
			{
				known[member.Id] = anchored;
			}
		}
		return anchored;
	}
}

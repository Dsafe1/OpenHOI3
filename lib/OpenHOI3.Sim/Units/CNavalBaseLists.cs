using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// Each country's naval bases (<see cref="CFleetBase.NavalBases"/>) - the provinces it controls with a naval base built,
/// in the order of its list of the provinces it controls - every country's made at once from the provinces with a naval
/// base built, and kept while the map has not moved. A fleet with no base asked for them at the end of each of its hours,
/// its faction's members' too, and each ask walked the country's provinces; at war, where provinces change hands between
/// one fleet's hour and the next, that was a walk of the map for every member of a faction of fifty.
///
/// What they are made of, and what moves each, all of which make them again:
/// <list type="bullet">
/// <item>who controls a province - a change of hands in play, a battle's, a peace's, an effect's, a surrender's, a return
/// of occupied land, a naval base captured among them - which <see cref="CGameState.ControlChanges"/> counts;</item>
/// <item>a province's place in its controller's list (<see cref="CProvince.ControlOrder"/>), which moves in play only
/// with its controller, and which a save's load sets afresh - and drops these with the controlled lists
/// (<c>CSaveLoader</c>);</item>
/// <item>a naval base's built level - built, finished by a building line, given or taken by an effect or the history,
/// destroyed - which <see cref="CProvince.SetBuildingLevel"/> counts in <see cref="CGameState.BuiltChanges"/>: the
/// provinces with a base built are gathered again only then.</item>
/// </list>
/// A base damaged or repaired is not among them: what is built counts, not what works (<see cref="CMovementRules.BuildingLevel"/>).
/// Nor is a fleet's own base, its place or an enemy at its base, which the base check reads afresh. Never saved.
/// </summary>
public sealed class CNavalBaseLists
{
	private static readonly IReadOnlyList<CProvince> None = Array.Empty<CProvince>();

	private readonly Dictionary<CCountryTag, List<CProvince>> _lists = new();

	private CNavalBaseLists(int controlChanges, int builtChanges, List<CProvince> built)
	{
		ControlChanges = controlChanges;
		BuiltChanges = builtChanges;
		Built = built;
	}

	private int ControlChanges { get; }

	private int BuiltChanges { get; }

	/// <summary>Every province with a naval base built, in the order of their numbers: kept while nothing is built or lost.</summary>
	private List<CProvince> Built { get; }

	/// <summary>The country's naval bases in its list's order. Never changed once made: the map moving makes them again.</summary>
	public static IReadOnlyList<CProvince> Of(CGameState state, CCountryTag tag)
	{
		if (state.NavalBaseLists is not { } lists || lists.ControlChanges != state.ControlChanges
			|| lists.BuiltChanges != state.BuiltChanges)
		{
			state.NavalBaseLists = lists = Make(state, state.NavalBaseLists);
		}
		IReadOnlyList<CProvince> kept = lists._lists.TryGetValue(tag, out List<CProvince>? bases) ? bases : None;
		if (state.CheckKept)
		{
			Compare(state, tag, kept);
		}
		return kept;
	}

	/// <summary>
	/// Every country's bases: the provinces with a base built - those of the last lists where nothing has been built or lost
	/// since - each put on its controller's list, and each list put in its places' order, the province's number between
	/// equals, as the controlled lists are (<see cref="CCountryLists.SortByControlOrder"/>): the same as those lists'
	/// provinces with a base, in their order.
	/// </summary>
	private static CNavalBaseLists Make(CGameState state, CNavalBaseLists? last)
	{
		List<CProvince> built;
		if (last is not null && last.BuiltChanges == state.BuiltChanges)
		{
			built = last.Built;
		}
		else
		{
			built = new List<CProvince>();
			foreach (CProvince province in state.Provinces)
			{
				if (IsBase(state, province))
				{
					built.Add(province);
				}
			}
		}
		var lists = new CNavalBaseLists(state.ControlChanges, state.BuiltChanges, built);
		foreach (CProvince province in built)
		{
			if (province.Controller is not { } holder)
			{
				continue;
			}
			if (!lists._lists.TryGetValue(holder, out List<CProvince>? theirs))
			{
				lists._lists[holder] = theirs = new List<CProvince>();
			}
			theirs.Add(province);
		}
		foreach (List<CProvince> theirs in lists._lists.Values)
		{
			CCountryLists.SortByControlOrder(theirs);
		}
		return lists;
	}

	private static bool IsBase(CGameState state, CProvince province)
	{
		return CMovementRules.BuildingLevel(state, province, CMovementRules.NavalBase) > CFixedPoint.Zero;
	}

	/// <summary>The kept list set beside one gathered from the map alone: every province the country controls, in its list's order, with a base built.</summary>
	private static void Compare(CGameState state, CCountryTag tag, IReadOnlyList<CProvince> kept)
	{
		var controlled = new List<CProvince>();
		foreach (CProvince province in state.Provinces)
		{
			if (province.Controller == tag)
			{
				controlled.Add(province);
			}
		}
		CCountryLists.SortByControlOrder(controlled);
		List<CProvince> now = controlled.FindAll(province => IsBase(state, province));
		bool same = kept.Count == now.Count;
		for (int i = 0; same && i < kept.Count; i++)
		{
			same = ReferenceEquals(kept[i], now[i]);
		}
		if (!same)
		{
			var ids = new List<int>();
			foreach (CProvince province in kept)
			{
				ids.Add(province.Id);
			}
			throw new InvalidOperationException($"{tag}'s naval bases kept: {string.Join(" ", ids)}; "
				+ $"worked out again: {string.Join(" ", now.ConvertAll(p => p.Id))}");
		}
	}
}

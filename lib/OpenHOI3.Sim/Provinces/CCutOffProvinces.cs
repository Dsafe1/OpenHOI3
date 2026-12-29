using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Provinces;

/// <summary>
/// An enhanced game's two counts of a province cut off, and the on_actions a mod hangs on them: the days it has been
/// <b>encircled</b> - what the original's <c>on_encirclement</c> means, no depot to draw on in an area with no working
/// port - and the days it has been <b>sieged</b>, no way by land out of it to its holder's or a friend's ground. Each
/// fires on its first day and every <see cref="Every"/> days after. See <c>docs/mechanics/events.md</c>, section 8.2.
/// </summary>
public static class CCutOffProvinces
{
	public const string OnEncircled = "openhoi_on_province_encircled";
	public const string OnSieged = "openhoi_on_province_sieged";

	/// <summary>The conditions of the two counts.</summary>
	public const string DaysEncircled = "openhoi_days_encircled";
	public const string DaysSieged = "openhoi_days_sieged";

	/// <summary>The days from one firing for a province to the next.</summary>
	public const int Every = 7;

	/// <summary>
	/// The day's count of every province, and then the on_actions of those whose day it is, in the provinces' order: all are
	/// counted before the first event runs, so that none sees half a day.
	/// </summary>
	public static void RunDaily(CGameState state)
	{
		if (!state.Rules.Enhanced)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var due = new List<(CProvince Province, string OnAction)>();
		foreach (CProvince province in state.Provinces)
		{
			if (province.Id == 0 || province.IsSea)
			{
				continue;
			}
			// One that changed hands since the last hour's end begins its new holder's count tomorrow.
			bool held = !province.ControllerChanged && province.Controller is { } holder && !CRebelFactions.IsRebels(holder);
			province.DaysEncircled = held && IsEncircled(network, province) ? province.DaysEncircled + 1 : 0;
			province.DaysSieged = held && IsSieged(state, province) ? province.DaysSieged + 1 : 0;
			if (IsDue(province.DaysEncircled))
			{
				due.Add((province, OnEncircled));
			}
			if (IsDue(province.DaysSieged))
			{
				due.Add((province, OnSieged));
			}
		}
		foreach ((CProvince province, string onAction) in due)
		{
			// An event before it in this pass handed it over: its new holder's count begins tomorrow.
			if (province.ControllerChanged)
			{
				continue;
			}
			// The draw is made only where the mod names events, so that a mod without the file plays as it did.
			if (state.OnActions.TryGetValue(onAction, out IReadOnlyList<int>? ids) && ids.Count > 0)
			{
				COnActions.Fire(state, onAction, CEventScope.Start(province.Controller, province.Id,
					fromCountry: Besieger(state, province), randomState: (uint)state.Random.Next()));
			}
		}
	}

	/// <summary>A change of hands ends both counts: what was cut off is its new holder's.</summary>
	public static void Forget(CProvince province)
	{
		province.DaysEncircled = 0;
		province.DaysSieged = 0;
	}

	/// <summary>Whether a count's day is one the on_action fires on: the first, the eighth, the fifteenth.</summary>
	private static bool IsDue(int days) => days > 0 && (days - 1) % Every == 0;

	/// <summary>The original's test for <c>on_encirclement</c>, asked on any day: no depot, in an area with no working port.</summary>
	private static bool IsEncircled(CSupplyNetwork network, CProvince province) =>
		network.DepotOf(province.Id) == 0 && network.AreaOf(province.Id) is { IsLandlocked: true };

	/// <summary>
	/// Whether a province is sieged: an enemy holds land that touches it, and no land beside it - over a strait too - is
	/// its holder's or a friend's, the holder's military access through it counted. Nobody's land and a neutral's are no
	/// way out; the sea is not asked, so a port can be sieged and an island with no land beside it cannot.
	/// </summary>
	public static bool IsSieged(CGameState state, CProvince province)
	{
		if (province.IsSea || province.Controller is not { } holder)
		{
			return false;
		}
		CCountry? garrison = state.Country(holder);
		bool enemy = false;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable || state.Province(edge.To) is not { IsSea: false } beside
				|| beside.Controller is not { } other)
			{
				continue;
			}
			if (other == holder)
			{
				return false;
			}
			if (IsEnemy(state, holder, other))
			{
				enemy |= edge.Kind != EProvinceEdgeKind.Crossing;
			}
			else if (garrison is not null && CCountryLists.IsFriend(state, garrison, other, withAccess: true))
			{
				return false;
			}
		}
		return enemy;
	}

	/// <summary>
	/// FROM: the enemy that holds most of the land beside the province, the first met of equals; none where no enemy's land
	/// touches it.
	/// </summary>
	private static CCountryTag? Besieger(CGameState state, CProvince province)
	{
		if (province.Controller is not { } holder)
		{
			return null;
		}
		var held = new List<(CCountryTag Tag, int Count)>();
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable || state.Province(edge.To) is not { IsSea: false } beside
				|| beside.Controller is not { } other || other == holder || !IsEnemy(state, holder, other))
			{
				continue;
			}
			int at = held.FindIndex(one => one.Tag == other);
			if (at < 0)
			{
				held.Add((other, 1));
			}
			else
			{
				held[at] = (other, held[at].Count + 1);
			}
		}
		CCountryTag? most = null;
		int count = 0;
		foreach ((CCountryTag tag, int provinces) in held)
		{
			if (provinces > count)
			{
				(most, count) = (tag, provinces);
			}
		}
		return most;
	}

	private static bool IsEnemy(CGameState state, CCountryTag holder, CCountryTag other) =>
		CRebelFactions.IsRebels(other) || CCountryLists.AtWar(state, holder, other);
}

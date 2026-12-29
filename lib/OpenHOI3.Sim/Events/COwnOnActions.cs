using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Events;

/// <summary>
/// An enhanced game's on_actions beside the original's thirteen. Unlike those, each fires <b>every</b> event of its list whose
/// trigger holds, in file order. What is lost and taken in an hour is kept as it happens and told at the hour's end, once
/// the units queued to go are gone - so nothing changes in the middle of a battle, and <c>brigade_exist</c> no longer finds
/// what was lost. A game whose files name none keeps nothing and draws nothing. See <c>docs/mechanics/events.md</c>,
/// section 8.1.
/// </summary>
public static class COwnOnActions
{
	public const string UnitLost = "on_unit_lost";
	public const string ProvinceCaptured = "on_province_captured";
	public const string Monthly = "on_monthly";

	public static readonly string[] All = { UnitLost, ProvinceCaptured, Monthly };

	/// <summary>
	/// Whether a unit that goes for a reason was lost: destroyed, sunk, cut off or left with nowhere to be - and not merged,
	/// disbanded, upgraded, taken by a script or gone with its country or its rising.
	/// </summary>
	public static bool IsLoss(EUnitRemoval reason) => reason is EUnitRemoval.NoRetreat or EUnitRemoval.Shattered or EUnitRemoval.Sunk
		or EUnitRemoval.PassengerLost or EUnitRemoval.CutOff or EUnitRemoval.Landless or EUnitRemoval.BaseLost
		or EUnitRemoval.AirLostAwayFromBase or EUnitRemoval.Stranded;

	/// <summary>A unit about to leave the game with everything in it, for a reason.</summary>
	public static void NoteLost(CGameState state, CUnit unit, EUnitRemoval reason)
	{
		if (!IsLoss(reason) || !state.OnActions.ContainsKey(UnitLost))
		{
			return;
		}
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			NoteLost(state, unit, brigade);
		}
	}

	/// <summary>One brigade, ship or wing lost out of its unit. One on loan is its lender's.</summary>
	public static void NoteLost(CGameState state, CUnit unit, CSubUnit brigade)
	{
		if (state.OnActions.ContainsKey(UnitLost))
		{
			state.LostThisHour.Add(new CUnitLoss(brigade.Name, unit.FiguresOwner, unit.Location));
		}
	}

	/// <summary>A province taken by force.</summary>
	public static void NoteCaptured(CGameState state, int province, CCountryTag by, CCountryTag? from)
	{
		if (state.OnActions.ContainsKey(ProvinceCaptured))
		{
			state.CapturedThisHour.Add(new CProvinceCapture(province, by, from));
		}
	}

	/// <summary>The hour's end: the provinces taken told in the order they were, and then the units lost in the order they went.</summary>
	public static void RunHourly(CGameState state)
	{
		if (state.CapturedThisHour.Count > 0)
		{
			CProvinceCapture[] captured = state.CapturedThisHour.ToArray();
			state.CapturedThisHour.Clear();
			foreach (CProvinceCapture each in captured)
			{
				FireEach(state, ProvinceCaptured, Scope(state, each.By, each.Province, each.From));
			}
		}
		if (state.LostThisHour.Count > 0)
		{
			CUnitLoss[] lost = state.LostThisHour.ToArray();
			state.LostThisHour.Clear();
			foreach (CUnitLoss each in lost)
			{
				state.UnitLost = each.Name;
				FireEach(state, UnitLost, Scope(state, each.Owner, each.Province, null));
			}
			state.UnitLost = null;
		}
	}

	/// <summary>The month's turn: for each country that owns a province, in the order they are declared.</summary>
	public static void RunMonthly(CGameState state)
	{
		if (!state.OnActions.ContainsKey(Monthly))
		{
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			if (CCountryLists.OwnedCount(state, country.Tag) > 0)
			{
				FireEach(state, Monthly, Scope(state, country.Tag, 0, null));
			}
		}
	}

	private static CEventScope Scope(CGameState state, CCountryTag country, int province, CCountryTag? from) =>
		CEventScope.Start(country, province, fromCountry: from, randomState: (uint)state.Random.Next());

	/// <summary>
	/// Every event of the list whose trigger holds. The first fires with the seed of the scope given, and each after it with
	/// one of its own: an event's answer sets its chance back to its seed, so one seed for all would roll them all alike.
	/// </summary>
	private static void FireEach(CGameState state, string onAction, CEventScope scope)
	{
		bool fired = false;
		foreach (int id in state.OnActions.GetValueOrDefault(onAction) ?? System.Array.Empty<int>())
		{
			if (state.EventOf(id) is { } picked && CConditions.Holds(state, picked.Trigger, scope))
			{
				CEventFiring.Fire(state, picked, fired
					? CEventScope.Start(scope.Country, scope.Province, scope.FromCountry, randomState: (uint)state.Random.Next())
					: scope);
				fired = true;
			}
		}
	}
}

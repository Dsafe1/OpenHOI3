using System.Collections.Generic;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The depots of the stockpile of units: buildings a mod declares for one service each (<see cref="CBuilding.Stores"/>).
/// A depot serves the country that owned its province when it came to stand there, and no other: whoever takes the
/// province has no use of it, and what is stored in it is lost to an enemy. See <c>docs/mechanics/unitstockpile.md</c>,
/// section 2.
/// </summary>
public static class CUnitDepots
{
	/// <summary>The message to a player whose stored units an enemy has taken with their depot; a mod declares it.</summary>
	public const string LostMessage = "OPENHOI_STOCKPILE_LOST";

	/// <summary>The service a unit is stored by.</summary>
	public static EUnitBranch Service(EUnitKind kind)
	{
		return kind switch
		{
			EUnitKind.Navy => EUnitBranch.Naval,
			EUnitKind.Air => EUnitBranch.Air,
			_ => EUnitBranch.Land,
		};
	}

	/// <summary>The first brigade, ship or wing of a unit that the mod's depots of its service refuse; none where they take it all.</summary>
	public static CSubUnit? Refused(CGameState state, CUnit unit)
	{
		foreach (CBuilding building in state.Buildings)
		{
			if (building.Stores == Service(unit.Kind) && building.Refuses.Count > 0
				&& unit.SubUnits.Find(brigade => building.Refuses.Contains(brigade.Type.Key)) is { } refused)
			{
				return refused;
			}
		}
		return null;
	}

	/// <summary>Whether a depot of that service has been built in the province, whatever is left of it.</summary>
	public static bool IsBuilt(CGameState state, CProvince province, EUnitBranch service)
	{
		foreach (CBuilding building in state.Buildings)
		{
			if (building.Stores == service && province.BuildingMaxLevel(building) > CFixedPoint.Zero)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether a country may store units of a service in a province and take them out: a depot of its own, on land it holds.</summary>
	public static bool MayUse(CGameState state, CCountry country, int province, EUnitBranch service)
	{
		return state.UnitDepots.TryGetValue(province, out CCountryTag made) && made == country.Tag
			&& state.Province(province).Controller == country.Tag && IsBuilt(state, state.Province(province), service);
	}

	/// <summary>The provinces of a country's depots of a service it may use now, by their numbers.</summary>
	public static List<int> Usable(CGameState state, CCountry country, EUnitBranch service)
	{
		var usable = new List<int>();
		foreach (int province in state.UnitDepots.Keys)
		{
			if (MayUse(state, country, province, service))
			{
				usable.Add(province);
			}
		}
		return usable;
	}

	/// <summary>
	/// The record of whose each depot is brought up to date for a province: one new there is its owner's, and one gone is
	/// nobody's. Then what is stored with no depot is put in order (<see cref="Settle"/>).
	/// </summary>
	public static void Changed(CGameState state, CProvince province)
	{
		if (Record(state, province))
		{
			foreach (CCountry country in state.Countries)
			{
				Settle(state, country);
			}
		}
	}

	/// <summary>
	/// The same for every province, as a game starts or is loaded - after the depots the mod's file has stand from the first
	/// hour are put where they belong (<see cref="Stand"/>).
	/// </summary>
	public static void Enter(CGameState state)
	{
		if (!state.Rules.Enhanced || !HasDepots(state))
		{
			return;
		}
		Stand(state);
		foreach (CProvince province in state.Provinces)
		{
			Record(state, province);
		}
		foreach (CCountry country in state.Countries)
		{
			Settle(state, country);
		}
	}

	/// <summary>
	/// The depots of <see cref="CBuilding.Stands"/> built, each in a province its country owns and holds. Only for a country
	/// with none on record, so that a game saved before it had any is given them, and one that has them is left as it is.
	/// </summary>
	private static void Stand(CGameState state)
	{
		var recorded = new HashSet<CCountryTag>(state.UnitDepots.Values);
		foreach (CBuilding building in state.Buildings)
		{
			foreach ((CCountryTag country, int id) in building.Stands)
			{
				if (!recorded.Contains(country) && state.Province(id) is { Id: > 0 } province && province.Owner == country
					&& province.Controller == country && province.BuildingMaxLevel(building) <= CFixedPoint.Zero)
				{
					province.SetBuildingLevel(building, CFixedPoint.One);
				}
			}
		}
	}

	/// <summary>
	/// A province's controller changing, told before it does. To an enemy of the depot's country everything stored there is
	/// lost. Handed over without a war it goes to another depot of its service, or waits where it is.
	/// </summary>
	public static void ControllerChanging(CGameState state, CProvince province, CCountryTag controller)
	{
		if (!state.UnitDepots.TryGetValue(province.Id, out CCountryTag made) || made == controller
			|| state.Country(made) is not { StoredUnits.Count: > 0 } country
			|| !CMovementRules.IsEnemyIn(state, controller, made, province.Id))
		{
			return;
		}
		int lost = country.StoredUnits.RemoveAll(unit => unit.Location == province.Id);
		// What a raid going on there did is nothing beside it, and is not told.
		state.DepotRaids.RemoveAll(raid => !raid.IsOver && raid.Province == province.Id);
		if (lost > 0 && state.Played.Contains(made))
		{
			state.RaisePactMessage(new CPactMessage(LostMessage, "", "", made, controller)
			{
				Told = made,
				Province = province.Id,
				Values = new[] { ("NUM", lost.ToString(System.Globalization.CultureInfo.InvariantCulture)), ("LOCATION", province.Name) },
			});
		}
	}

	/// <summary>The same once it has changed: what is left of a country's in a depot it no longer holds.</summary>
	public static void ControllerChanged(CGameState state, CProvince province)
	{
		if (state.UnitDepots.TryGetValue(province.Id, out CCountryTag made) && state.Country(made) is { } country)
		{
			Settle(state, country);
		}
	}

	/// <summary>
	/// Units stored where their country has no use of a depot of their service go to the first it may use, by its
	/// number; with none they stay as they are, not to be taken out. So a game saved before there were depots has its units in one
	/// as soon as there is one.
	/// </summary>
	private static void Settle(CGameState state, CCountry country)
	{
		foreach (CUnit unit in country.StoredUnits)
		{
			EUnitBranch service = Service(unit.Kind);
			if (!MayUse(state, country, unit.Location, service) && Usable(state, country, service) is { Count: > 0 } usable)
			{
				unit.Location = usable[0];
			}
		}
	}

	private static bool HasDepots(CGameState state)
	{
		foreach (CBuilding building in state.Buildings)
		{
			if (building.Stores is not null)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether a province has a depot or had one on record.</summary>
	private static bool Record(CGameState state, CProvince province)
	{
		bool built = IsBuilt(state, province, EUnitBranch.Land) || IsBuilt(state, province, EUnitBranch.Air)
			|| IsBuilt(state, province, EUnitBranch.Naval);
		if (!built)
		{
			return state.UnitDepots.Remove(province.Id);
		}
		if (province.Owner is { } owner)
		{
			state.UnitDepots.TryAdd(province.Id, owner);
		}
		return true;
	}
}

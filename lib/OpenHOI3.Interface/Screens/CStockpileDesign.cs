using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the stockpile's window is set to: which of the three services it shows, which of its depots, the category the
/// middle list is narrowed to, and the units chosen for deployment, each depot with its own. It reads the country's stockpile
/// as it is each time it is asked, so a unit gone from it is in no list. See <c>docs/mechanics/unitstockpile.md</c>, section 10.
/// </summary>
public sealed class CStockpileDesign
{
	private readonly Func<string, string> _localise;
	private readonly CGameState _state;
	private readonly CCountry _country;
	private readonly Dictionary<EUnitKind, CSubUnitType?> _categories = new();
	private readonly Dictionary<EUnitKind, int> _depots = new();
	private readonly Dictionary<(EUnitKind, int), List<CUnit>> _chosen = new();

	public CStockpileDesign(Func<string, string> localise, CGameState state, CCountry country)
	{
		_localise = localise;
		_state = state;
		_country = country;
	}

	/// <summary>The service shown: divisions for the land's brigades, air or navy.</summary>
	public EUnitKind Kind { get; set; } = EUnitKind.Division;

	/// <summary>Whether a stored unit is of a tab's service: a headquarters is with the land's brigades.</summary>
	private static bool IsOf(CUnit unit, EUnitKind tab) => CUnitDepots.Service(unit.Kind) == CUnitDepots.Service(tab);

	/// <summary>
	/// The provinces the service's depots are in: those the country may use, and then any other where units of it are still
	/// stored, nought for units in none.
	/// </summary>
	public List<int> Depots()
	{
		List<int> depots = CUnitDepots.Usable(_state, _country, CUnitDepots.Service(Kind));
		depots.AddRange(_country.StoredUnits.Where(unit => IsOf(unit, Kind) && !depots.Contains(unit.Location))
			.Select(unit => unit.Location).Distinct().OrderBy(province => province).ToList());
		return depots;
	}

	/// <summary>
	/// The depot shown: the one pressed, or without one the first that has units of the service, which is then kept as if
	/// pressed, so that deploying its last unit does not turn the window to another; the first of all where every one is
	/// empty, and nought with none.
	/// </summary>
	public int Depot
	{
		get
		{
			List<int> depots = Depots();
			if (_depots.TryGetValue(Kind, out int depot) && depots.Contains(depot))
			{
				return depot;
			}
			if (depots.FirstOrDefault(province => CountIn(province) > 0) is not 0 and var filled)
			{
				return _depots[Kind] = filled;
			}
			return depots.FirstOrDefault();
		}
		set => _depots[Kind] = value;
	}

	/// <summary>How many units of the service are stored in a depot, chosen ones with them.</summary>
	public int CountIn(int depot) => _country.StoredUnits.Count(unit => IsOf(unit, Kind) && unit.Location == depot);

	/// <summary>Everything stored of the service in the depot shown.</summary>
	private IEnumerable<CUnit> Stored()
	{
		int depot = Depot;
		return _country.StoredUnits.Where(unit => IsOf(unit, Kind) && unit.Location == depot);
	}

	/// <summary>The type the middle list is narrowed to, or none for all of the service.</summary>
	public CSubUnitType? Category => _categories.GetValueOrDefault(Kind);

	/// <summary>Whether the brigades chosen are wanted as one division, where they may be one.</summary>
	public bool WantsDivision { get; set; } = true;

	/// <summary>A category pressed: the middle list narrowed to it, or all shown again where it was already.</summary>
	public void Choose(CSubUnitType type)
	{
		_categories[Kind] = Category == type ? null : type;
	}

	/// <summary>How many units of a service are stored, chosen ones with them.</summary>
	public int Count(EUnitKind kind) => _country.StoredUnits.Count(unit => IsOf(unit, kind));

	/// <summary>
	/// The left list: every type the depot has of the service by name, with how many the middle list has of it. One whose units
	/// are all chosen stays, with none.
	/// </summary>
	public List<(CSubUnitType Type, int Count)> Categories()
	{
		List<CUnit> chosen = Chosen();
		return Stored().GroupBy(unit => unit.SubUnits[0].Type)
			.Select(group => (Type: group.Key, Count: group.Count(unit => !chosen.Contains(unit))))
			.OrderBy(entry => _localise(entry.Type.Key), StringComparer.Ordinal).ToList();
	}

	/// <summary>The middle list: the depot's units not chosen, of the category pressed or all, by type and then as stored.</summary>
	public List<CUnit> Available()
	{
		List<CUnit> chosen = Chosen();
		if (Category is { } type && !Stored().Any(unit => unit.SubUnits[0].Type == type))
		{
			_categories[Kind] = null;
		}
		return Stored()
			.Where(unit => !chosen.Contains(unit) && (Category is null || unit.SubUnits[0].Type == Category))
			.OrderBy(unit => _localise(unit.SubUnits[0].Type.Key), StringComparer.Ordinal).ToList();
	}

	/// <summary>The right list: the units chosen in the depot, in the order they were, without any no longer stored there.</summary>
	public List<CUnit> Chosen()
	{
		int depot = Depot;
		if (!_chosen.TryGetValue((Kind, depot), out List<CUnit>? chosen))
		{
			_chosen[(Kind, depot)] = chosen = new List<CUnit>();
		}
		chosen.RemoveAll(unit => unit.Location != depot || !_country.StoredUnits.Contains(unit));
		return chosen;
	}

	public void Add(CUnit unit)
	{
		if (!Chosen().Contains(unit))
		{
			Chosen().Add(unit);
		}
	}

	public void Remove(CUnit unit)
	{
		Chosen().Remove(unit);
	}

	/// <summary>The most brigades the country may put in a division.</summary>
	public int MostBrigades => CUnitAvailability.MostBrigades(_state, _country);

	/// <summary>Whether what is chosen may be deployed as one division.</summary>
	public bool MayFormDivision => CUnitStockpile.MayFormDivision(_state, _country, Chosen());

	/// <summary>Whether it will be.</summary>
	public bool AsDivision => WantsDivision && MayFormDivision;

	/// <summary>Whether the depot shown gives out its units now: it is the country's to use, and has the base ships and aircraft need.</summary>
	public bool MayDeploy => Chosen() is { Count: > 0 } chosen && CUnitStockpile.MayTakeOut(_state, _country, chosen);

	/// <summary>The order for what is chosen, or none with nothing chosen.</summary>
	public CTakeStoredUnitsCommand? Order()
	{
		return Chosen().Count == 0 ? null : new CTakeStoredUnitsCommand(_country.Tag, Chosen().Select(unit => unit.Id), AsDivision);
	}

	/// <summary>What the stockpile holds, to tell when it has changed under the window: the depots, and each unit with its place and the strength shown.</summary>
	public string Signature()
	{
		var text = new StringBuilder(MayDeploy ? "+" : "-");
		foreach (int province in _state.UnitDepots.Keys)
		{
			if (CUnitDepots.MayUse(_state, _country, province, CUnitDepots.Service(Kind)))
			{
				text.Append(province.ToString(CultureInfo.InvariantCulture)).Append(';');
			}
		}
		foreach (CUnit unit in _country.StoredUnits)
		{
			text.Append(unit.Id.ToString(CultureInfo.InvariantCulture)).Append('@')
				.Append(unit.Location.ToString(CultureInfo.InvariantCulture)).Append(':')
				.Append(unit.SubUnits[0].Strength.Raw.ToString(CultureInfo.InvariantCulture)).Append(',');
		}
		return text.Append(MostBrigades).Append(';').Append(CUnitStockpile.StrengthLost(_country).Raw).Append(';')
			.Append(CUnitStockpile.ExperienceLost(_country).Raw).ToString();
	}
}

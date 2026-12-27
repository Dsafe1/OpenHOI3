using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the player has ordered placed and the game has not placed yet, which the deploy menu's list leaves out: an order
/// waits for its turn, and in a game between machines for the host. Once it has been asked - run or refused - its unit is
/// forgotten here, so that one refused is listed again. Ours, and nothing the game holds: see
/// <c>docs/mechanics/mapunits.md</c>, section 6.
/// </summary>
public sealed class CSentDeployments
{
	private readonly CCountry _country;

	/// <summary>The numbers of the units and of the buildings, which are counted apart.</summary>
	private readonly HashSet<int> _units = new();
	private readonly HashSet<int> _buildings = new();

	public CSentDeployments(CCountry country)
	{
		_country = country;
	}

	/// <summary>The country's units waiting and not yet sent, in its order.</summary>
	public IReadOnlyList<CUnit> Units => _units.Count == 0 ? _country.Deployments
		: _country.Deployments.Where(unit => !_units.Contains(unit.Id)).ToList();

	/// <summary>The country's buildings waiting and not yet sent, in its order.</summary>
	public IReadOnlyList<CBuildingDeployment> Buildings => _buildings.Count == 0 ? _country.BuildingDeployments
		: _country.BuildingDeployments.Where(building => !_buildings.Contains(building.Id)).ToList();

	/// <summary>An order to place this unit has been posted.</summary>
	public void Send(CUnit unit) => _units.Add(unit.Id);

	/// <summary>An order to place this building has been posted.</summary>
	public void Send(CBuildingDeployment building) => _buildings.Add(building.Id);

	/// <summary>
	/// Whether an order is one that places something of this country's. It reads nothing of the game, so it may be asked
	/// while hours run.
	/// </summary>
	public bool Concerns(CCommand command) => command switch
	{
		CDeployUnitCommand unit => unit.Country.Equals(_country.Tag),
		CDeployBuildingCommand building => building.Country.Equals(_country.Tag),
		_ => false,
	};

	/// <summary>Such an order has been asked, and has run or been refused.</summary>
	public void Asked(CCommand command)
	{
		if (!Concerns(command))
		{
			return;
		}
		if (command is CDeployUnitCommand unit)
		{
			_units.Remove(unit.Unit);
		}
		else if (command is CDeployBuildingCommand building)
		{
			_buildings.Remove(building.Deployment);
		}
	}
}

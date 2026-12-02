using System.Collections.Generic;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An enhanced game's fix <c>sealift_line_need</c>: how many more divisions an area the line would ship to can be fed. An
/// area joined by land to its holder's capital is fed by the supply network and has no limit here; one cut off from it
/// lives on convoys, which land no more of a good in a day than its harbours can (<see cref="CConvoyRules.PortCapacity"/>;
/// convoys.md, section 2) - its industry's supplies are made at home (supply.md, section 15). Its room is that, for supplies
/// and for fuel each, less what every unit drawing on the area asks in a day, less what the country's divisions already on
/// their way there by sea will ask. Made on first asking, for one pass of the line, and only read.
/// See docs/mechanics/moving.md, section 7.3.
/// </summary>
public sealed class CAreaSupplyRoom
{
	private readonly CGameState _state;
	private readonly CCountry _country;
	private readonly CSupplyNetwork _network;
	private readonly Dictionary<CSupplyArea, (long Supplies, long Fuel)> _left = new();

	public CAreaSupplyRoom(CGameState state, CCountry country, CSupplyNetwork network)
	{
		_state = state;
		_country = country;
		_network = network;
	}

	/// <summary>Whether the area can feed the division as well as what it feeds already.</summary>
	public bool Takes(CSupplyArea area, CUnit unit)
	{
		if (!IsCutOff(area))
		{
			return true;
		}
		(long supplies, long fuel) = Left(area);
		return CUnitSupply.SupplyConsumption(_state, _country, unit).Raw <= supplies
			&& CUnitSupply.FuelConsumption(_state, _country, unit).Raw <= fuel;
	}

	/// <summary>The division shipped there: its asking taken off the area's room.</summary>
	public void Take(CSupplyArea area, CUnit unit)
	{
		if (!IsCutOff(area))
		{
			return;
		}
		(long supplies, long fuel) = Left(area);
		_left[area] = (supplies - CUnitSupply.SupplyConsumption(_state, _country, unit).Raw,
			fuel - CUnitSupply.FuelConsumption(_state, _country, unit).Raw);
	}

	/// <summary>The room left, in thousandths of supplies and of fuel a day, for an area cut off; worked out on first asking.</summary>
	public (long Supplies, long Fuel) Left(CSupplyArea area)
	{
		if (_left.TryGetValue(area, out (long Supplies, long Fuel) left))
		{
			return left;
		}
		long landed = 0;
		foreach (int port in area.Ports)
		{
			landed += CConvoyRules.PortCapacity(_state, _state.Province(port));
		}
		long supplies = landed;
		long fuel = landed;
		foreach (CCountry each in _state.Countries)
		{
			foreach (CUnit unit in each.AllUnits())
			{
				if (unit.IsRemoved)
				{
					continue;
				}
				int drawnOn = CSupplyNeed.DrawnOn(_state, each, unit);
				bool here = drawnOn > 0 && ReferenceEquals(_network.AreaOf(drawnOn), area);
				// The country's own on their way there by sea, by the line or the sealift, count as if they were there.
				bool coming = !here && ReferenceEquals(each, _country) && unit.Kind == EUnitKind.Division && unit.SealiftTarget > 0
					&& ReferenceEquals(_network.AreaOf(unit.SealiftTarget), area);
				if (here || coming)
				{
					supplies -= CUnitSupply.SupplyConsumption(_state, each, unit).Raw;
					fuel -= CUnitSupply.FuelConsumption(_state, each, unit).Raw;
				}
			}
		}
		_left[area] = (supplies, fuel);
		if (_state.AiTrace is { } trace && trace.Country == _country.Tag)
		{
			trace.Write($"    sealift room {area.Provinces[0]} ({area.Controller}): harbours land {new CFixedPoint(landed)} a day, " +
				$"left {new CFixedPoint(supplies)} supplies and {new CFixedPoint(fuel)} fuel");
		}
		return (supplies, fuel);
	}

	/// <summary>An area not joined by land to its holder's acting capital, which convoys feed.</summary>
	public bool IsCutOff(CSupplyArea area)
	{
		return _state.Country(area.Controller) is not { } holder || !ReferenceEquals(_network.AreaOf(holder.ActingCapital), area);
	}
}

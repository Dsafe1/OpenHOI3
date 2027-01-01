using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The world the tests of a country's own convoys play in: a home shore with two harbours, a strip of sea, and a shore
/// across it with two: Tsingtao, a depot whose ten levels land 60 a day, and
/// Second beside it, whose two land 12. Over four seas a convoy to Tsingtao wants two transports, over
/// twenty-four nine.
/// </summary>
public abstract class COwnConvoyWorld
{
	protected static readonly CCountryTag Ger = new("GER");
	protected static readonly CCountryTag Pol = new("POL");

	protected static readonly CBuilding Infra = new(0, "infra", 10, CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.1"));
	protected static readonly CBuilding NavalBase = new(1, CSupplyNetworks.NavalBase, 10, "", CFixedPoint.Zero);
	protected static readonly CBuilding Industry = new(2, CSupplyNetworks.Industry, 10, "", CFixedPoint.Zero);

	protected readonly List<CProvince> _provinces = new() { new CProvince(0, "", isSea: false) };
	private readonly Dictionary<int, List<CProvinceEdge>> _edges = new();
	private int _lastSea;

	protected readonly CGameState _state;
	protected readonly CCountry _germany;
	protected readonly int _berlin, _kiel, _hamburg, _tsingtao, _inland, _second, _warsaw;
	protected readonly int[] _seas;

	protected COwnConvoyWorld(int seas = 4, bool chosen = true)
	{
		_seas = Enumerable.Range(1, seas).Select(at => Sea(at * 100)).ToArray();
		Join(_seas);
		int far = seas * 100;
		_berlin = Land(Ger, 0, industry: 5);
		_kiel = Land(Ger, 90, port: 10, onto: _seas[0]);
		_hamburg = Land(Ger, 80, port: 3, onto: _seas[0]);
		Join(_berlin, _kiel);
		Join(_berlin, _hamburg);
		_tsingtao = Land(Ger, far + 10, port: 10, onto: _seas[^1]);
		_inland = Land(Ger, far + 20);
		_second = Land(Ger, far + 30, port: 2, onto: _seas[^1]);
		Join(_tsingtao, _inland, _second);
		_warsaw = Land(Pol, far + 1000);
		foreach (CProvince province in _provinces.Where(province => _edges.ContainsKey(province.Id)))
		{
			province.Edges = _edges[province.Id].ToArray();
		}

		_germany = new CCountry { Tag = Ger, Name = "GER", DefinitionFile = "", Capital = _berlin };
		var poland = new CCountry { Tag = Pol, Name = "POL", DefinitionFile = "", Capital = _warsaw };
		var defines = new CDefines();
		defines.Set(CSupplyFigures.Military, CSupplyFigures.ThroughputImpact, CFixedPoint.Parse("4"));
		defines.Set(CSupplyFigures.Military, CSupplyFigures.OwnedThroughputBonus, CFixedPoint.Parse("2"));
		defines.Set(CSupplyFigures.Military, CSupplyFigures.SupplyTax, CFixedPoint.Parse("0.1"));
		defines.Set(CSupplyFigures.Military, CSupplyFigures.PartisanTax, CFixedPoint.Parse("0.1"));
		defines.Set(CSupplyFigures.Military, CSupplyDay.PoolDays, CFixedPoint.FromInt(15));
		defines.Set(CSupplyFigures.Military, CBaseCrowding.NavalBaseEfficiency, CFixedPoint.FromInt(6));
		defines.Set(CSupplyFigures.WeatherSection, CSupplyFigures.MudTax, CFixedPoint.Parse("0.25"));
		defines.Set(CConvoyRules.EconomySection, CConvoyRules.PathLengthMult, CFixedPoint.Parse("0.33"));
		defines.Set(CConvoyRules.EconomySection, CConvoyRules.TradeWeightMult, CFixedPoint.Parse("0.2"));
		_state = new CGameState(new CDate(1936, 1, 1), _provinces, new List<CCountry> { _germany, poland },
			new[] { Infra, NavalBase, Industry }, defines: defines) { MapWidth = 10000 };
		_state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), chosen ? new[] { EChoice.OwnConvoys } : Array.Empty<EChoice>()));
	}

	private int Sea(int x)
	{
		int id = _provinces.Count;
		_provinces.Add(new CProvince(id, $"S{id}", isSea: true) { SeaIndex = _lastSea++, CentreX = x, CentreY = 100 });
		_edges[id] = new List<CProvinceEdge>();
		return id;
	}

	private int Land(CCountryTag holder, int x, int port = 0, int onto = 0, int industry = 0)
	{
		int id = _provinces.Count;
		var province = new CProvince(id, $"P{id}", isSea: false)
		{
			Owner = holder,
			Controller = holder,
			Span = 10,
			PortSea = onto,
			SeaIndex = port > 0 ? _lastSea++ : -1,
			CentreX = x,
			CentreY = 100,
		};
		province.SetBuildingLevel(Infra, CFixedPoint.FromInt(10));
		province.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(port));
		province.SetBuildingLevel(Industry, CFixedPoint.FromInt(industry));
		province.Modifier.Set(CSupplyFigures.Infrastructure, CFixedPoint.One);
		province.Cores.Add(holder);
		_provinces.Add(province);
		_edges[id] = new List<CProvinceEdge>();
		if (onto != 0)
		{
			Join(id, onto);
		}
		return id;
	}

	private void Join(params int[] chain)
	{
		for (int at = 0; at + 1 < chain.Length; at++)
		{
			_edges[chain[at]].Add(new CProvinceEdge(chain[at + 1], EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(10)));
			_edges[chain[at + 1]].Add(new CProvinceEdge(chain[at], EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(10)));
		}
	}

	// --- what the tests do with the world ---

	protected CConvoy Make(int from, int to, bool supplies, bool own = false, int transports = CConvoy.AsNeeded, int escorts = CConvoy.AsNeeded)
	{
		CConvoy convoy = CConvoyMaker.Create(_state, _germany, from, to, supplies);
		convoy.IsOwn = own;
		convoy.KeepTransports = transports;
		convoy.KeepEscorts = escorts;
		return convoy;
	}

	protected CConvoy Own(int from, int to, bool supplies = true, int transports = CConvoy.AsNeeded, int escorts = CConvoy.AsNeeded) =>
		Make(from, to, supplies, own: true, transports, escorts);

	protected void Share() => CConvoyShips.Distribute(_state, CSupplyNetworks.Refresh(_state), _germany);

	protected void MaintainSupplies() => CSupplyConvoys.Maintain(_state, CSupplyNetworks.Refresh(_state), _germany);

	/// <summary>A day of the convoys as the game's day has it: they sail, cut-off yield is gathered, and the upkeep looks at them.</summary>
	protected void Day()
	{
		_state.SetClock(_state.TotalHours + CGameState.HoursPerDay);
		CConvoyDay.Sail(_state);
		CResources.GatherCutOff(_state);
		CConvoyDay.Maintain(_state);
	}

	protected void Ask(int amount) => _state.Province(_tsingtao).SupplyDrawn[EGoods.Supplies] = CFixedPoint.FromInt(amount);

	protected void Yield(int province, int metal) => _state.Province(province).CurrentProducing[EGoods.Metal] = CFixedPoint.FromInt(metal);

	protected CWar War()
	{
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		_state.Wars.Add(war);
		return war;
	}

	protected int AllTransports => _germany.Transports + _germany.Convoys.Sum(convoy => convoy.Transports);

	protected int AllEscorts => _germany.Escorts + _germany.Convoys.Sum(convoy => convoy.Escorts);
}

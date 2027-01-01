using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A sea laid out province by province for the tests of marked seas and of the danger known: seas and harbours, joined each
/// way with a distance of its own, and the countries round it. <see cref="State"/> makes the game of what was laid out.
/// </summary>
internal sealed class ConvoySeaWorld
{
	public static readonly CCountryTag Eng = new("ENG");
	public static readonly CCountryTag Ger = new("GER");
	public static readonly CCountryTag Usa = new("USA");

	private static readonly CBuilding NavalBase = new(0, CSupplyNetworks.NavalBase, 10, "", CFixedPoint.Zero);
	private static readonly CBuilding AirBase = new(1, CMovementRules.AirBase, 10, "", CFixedPoint.Zero);

	private static readonly CBuilding Infra = new(2, "infra", 10, CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.1"));
	private static readonly CBuilding Industry = new(3, CSupplyNetworks.Industry, 10, "", CFixedPoint.Zero);

	private readonly Dictionary<CCountryTag, int> _capitals = new();
	private readonly List<CProvince> _provinces = new() { new CProvince(0, "", isSea: false) };
	private readonly List<List<CProvinceEdge>> _edges = new() { new List<CProvinceEdge>() };
	private readonly List<CWar> _wars = new();
	private int _lastSea;

	public int Sea(int x, int y = 100, bool lake = false)
	{
		return Add(new CProvince(_provinces.Count, $"S{_provinces.Count}", isSea: true)
		{
			SeaIndex = lake ? -1 : _lastSea++, CentreX = x, CentreY = y,
		});
	}

	/// <summary>Land with a harbour onto a sea, joined to it; of no level it is land alone.</summary>
	public int Port(CCountryTag holder, int onto, int level = 5, int distance = 10)
	{
		var port = new CProvince(_provinces.Count, $"P{_provinces.Count}", isSea: false)
		{
			Owner = holder, Controller = holder, PortSea = level > 0 ? onto : 0, SeaIndex = level > 0 ? _lastSea++ : -1,
			CentreX = _provinces[onto].CentreX, CentreY = _provinces[onto].CentreY,
		};
		port.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(level));
		port.SetBuildingLevel(Infra, CFixedPoint.FromInt(10));
		port.Modifier.Set(CSupplyFigures.Infrastructure, CFixedPoint.One);
		int id = Add(port);
		Join(id, onto, distance);
		return id;
	}

	/// <summary>Makes a harbour its holder's capital, with industry enough for the home block's depot.</summary>
	public void Capital(int port)
	{
		_provinces[port].SetBuildingLevel(Industry, CFixedPoint.FromInt(5));
		_capitals[_provinces[port].Controller!.Value] = port;
	}

	public void Join(int a, int b, int there = 10, int? back = null)
	{
		_edges[a].Add(new CProvinceEdge(b, EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(there)));
		_edges[b].Add(new CProvinceEdge(a, EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(back ?? there)));
	}

	public void War(CCountryTag attacker, CCountryTag defender)
	{
		var war = new CWar("war");
		war.Attackers.Add(attacker);
		war.Defenders.Add(defender);
		_wars.Add(war);
	}

	public CGameState State(params EChoice[] choices)
	{
		for (int id = 0; id < _provinces.Count; id++)
		{
			_provinces[id].Edges = _edges[id].ToArray();
		}
		var countries = new List<CCountry>();
		foreach (CCountryTag tag in new[] { Eng, Ger, Usa })
		{
			countries.Add(new CCountry { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = _capitals.GetValueOrDefault(tag) });
		}
		var defines = new CDefines();
		defines.Set(CConvoyRules.MilitarySection, CBaseCrowding.NavalBaseEfficiency, CFixedPoint.FromInt(6));
		defines.Set(CConvoyRules.EconomySection, CConvoyRules.PathLengthMult, CFixedPoint.Parse("0.33"));
		var state = new CGameState(new CDate(1939, 9, 1), _provinces, countries, new[] { NavalBase, AirBase, Infra, Industry },
			defines: defines, wars: _wars) { MapWidth = 10000 };
		if (choices.Length > 0)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), choices));
		}
		return state;
	}

	/// <summary>A block of land with these harbours, in this order.</summary>
	public static CSupplyArea Home(CCountryTag holder, params int[] ports)
	{
		var area = new CSupplyArea(holder);
		area.Provinces.AddRange(ports);
		area.Ports.AddRange(ports);
		return area;
	}

	public static void Mark(CGameState state, CCountryTag country, ESeaMark mark, params int[] seas)
	{
		foreach (int sea in seas)
		{
			state.Country(country)!.SeaMarks[sea] = mark;
		}
	}

	public static CUnit Fleet(CGameState state, CCountryTag owner, int at)
	{
		var fleet = new CUnit(EUnitKind.Navy, owner) { Id = ++state.LastUnitId, Location = at };
		fleet.SubUnits.Add(new CSubUnit(new CSubUnitType("destroyer", EUnitBranch.Naval)) { Unit = fleet });
		state.Country(owner)!.Units.Add(fleet);
		state.ForgetPositions();
		return fleet;
	}

	/// <summary>
	/// A whole sea of so many by so many provinces, each joined to the eight round it by distances that differ each way,
	/// harbours of Britain's and Germany's strewn over it: the same one for the same seed.
	/// </summary>
	public static (ConvoySeaWorld World, List<int> Seas, List<int> British) WholeMap(int across, int down, int seed)
	{
		var random = new Random(seed);
		var world = new ConvoySeaWorld();
		var seas = new List<int>();
		for (int y = 0; y < down; y++)
		{
			for (int x = 0; x < across; x++)
			{
				seas.Add(world.Sea(x * 40 + random.Next(20), y * 40 + random.Next(20)));
			}
		}
		for (int y = 0; y < down; y++)
		{
			for (int x = 0; x < across; x++)
			{
				foreach ((int dx, int dy) in new[] { (1, 0), (0, 1), (1, 1), (-1, 1) })
				{
					if (x + dx >= 0 && x + dx < across && y + dy < down && random.Next(10) != 0)
					{
						world.Join(seas[y * across + x], seas[(y + dy) * across + x + dx], random.Next(30, 70), random.Next(30, 70));
					}
				}
			}
		}
		var british = new List<int>();
		for (int port = 0; port < 12; port++)
		{
			british.Add(world.Port(Eng, seas[random.Next(seas.Count)], random.Next(1, 10), random.Next(5, 40)));
			world.Port(Ger, seas[random.Next(seas.Count)], random.Next(0, 10), random.Next(5, 40));
		}
		world.War(Eng, Ger);
		return (world, seas, british);
	}

	/// <summary>Raids fought in one sea of fifteen in the last eight days.</summary>
	public static void Raids(CGameState state, List<int> seas, int seed)
	{
		var random = new Random(seed);
		foreach (int sea in seas)
		{
			if (random.Next(15) == 0)
			{
				state.Province(sea).LastConvoyAttackHour = state.TotalHours - 24 * random.Next(0, 9);
			}
		}
	}

	private int Add(CProvince province)
	{
		_provinces.Add(province);
		_edges.Add(new List<CProvinceEdge>());
		return province.Id;
	}
}

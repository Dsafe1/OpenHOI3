using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Whose divisions lost in an encirclement's land are its losses (<c>docs/mechanics/playthrough.md</c>, section 2): on a
/// line of five provinces - Berlin, 2, 3, 4, and Warsaw - Germany at war with Poland, Poland takes 2 and cuts 3 and 4
/// off. A German division lost there is the pocket's; a Polish one lost attacking into it, before or after it counted,
/// is not; a neutral's standing there is.
/// </summary>
public class PlaythroughPocketLossTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Swe = new("SWE");
	private static readonly CBuilding Infra = new(0, "infra", 10, CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.1"));
	private static readonly CBuilding Industry = new(2, CSupplyNetworks.Industry, 10, "", CFixedPoint.Zero);

	private const int Berlin = 1, Cut = 2, Fallen = 3, Last = 4, Warsaw = 5;

	private readonly Dictionary<string, CPlaythroughTable> _tables = new();
	private readonly CPlaythroughTexts _texts = new();

	private CPlaythroughPockets Pockets() => new((name, columns) => _tables[name] = new CPlaythroughTable(name, columns), tag => _texts.Of(tag?.Value));

	private static CProvince Land(int id, CCountryTag holder, int industry = 0)
	{
		var province = new CProvince(id, $"P{id}", isSea: false) { Owner = holder, Controller = holder, Span = 10 };
		province.SetBuildingLevel(Infra, CFixedPoint.FromInt(10));
		province.SetBuildingLevel(Industry, CFixedPoint.FromInt(industry));
		province.Modifier.Set(CSupplyFigures.Infrastructure, new CFixedPoint(1000));
		return province;
	}

	private static CGameState State()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false), Land(Berlin, Ger, industry: 5), Land(Cut, Ger), Land(Fallen, Ger), Land(Last, Ger),
			Land(Warsaw, Pol, industry: 5) };
		for (int id = 1; id < provinces.Count; id++)
		{
			var edges = new List<CProvinceEdge>();
			if (id > 1)
			{
				edges.Add(new CProvinceEdge(id - 1, EProvinceEdgeKind.Plain, 0, CFixedPoint.One));
			}
			if (id + 1 < provinces.Count)
			{
				edges.Add(new CProvinceEdge(id + 1, EProvinceEdgeKind.Plain, 0, CFixedPoint.One));
			}
			provinces[id].Edges = edges.ToArray();
		}
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = Berlin };
		var poland = new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = Warsaw };
		var sweden = new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "" };
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		var defines = new CDefines();
		defines.Set(CSupplyFigures.Military, CSupplyFigures.ThroughputImpact, CFixedPoint.Parse("4"));
		return new CGameState(new CDate(1939, 9, 1), provinces, new[] { germany, poland, sweden }, new[] { Infra, Industry }, defines: defines, wars: new[] { war });
	}

	private static CUnit Division(CGameState state, CCountryTag owner, int province)
	{
		var unit = new CUnit(EUnitKind.Division, owner) { Id = ++state.LastUnitId, Location = province, Name = "Division" };
		state.Country(owner)!.Units.Add(unit);
		return unit;
	}

	private static void Days(CGameState state, CPlaythroughPockets pockets, int days)
	{
		for (int day = 0; day < days; day++)
		{
			state.SetClock(state.TotalHours + CGameState.HoursPerDay);
			pockets.Day(state);
		}
	}

	private static void Lost(CGameState state, CPlaythroughPockets pockets, CUnit unit)
	{
		pockets.UnitRemoved(state, unit, EUnitRemoval.NoRetreat);
		state.Country(unit.Owner)!.Units.Remove(unit);
	}

	[Fact]
	public void Only_the_trapped_sides_divisions_lost_in_its_land_are_the_pockets_losses()
	{
		CGameState state = State();
		CPlaythroughPockets pockets = Pockets();
		Division(state, Ger, Fallen);
		Division(state, Ger, Last);
		pockets.Begin(state);

		// Poland cuts 3 and 4 off; a Polish division that pushed into 4 is lost there before the pocket has lasted.
		state.Province(Cut).Controller = Pol;
		Days(state, pockets, 2);
		CUnit early = Division(state, Pol, Last);
		Lost(state, pockets, early);
		Days(state, pockets, CPlaythroughPockets.LastsDays);
		CPlaythroughPockets.CPocket pocket = Assert.Single(pockets.Open);
		Assert.NotEqual(0, pocket.Number);

		// Once it counts: a Polish division lost in it, a German one that arrived since the last look, and a neutral's.
		CUnit attacker = Division(state, Pol, Fallen), arrived = Division(state, Ger, Last), neutral = Division(state, Swe, Last);
		Lost(state, pockets, attacker);
		Lost(state, pockets, arrived);
		Lost(state, pockets, neutral);

		CPlaythroughTable lost = _tables["pocket_unit"];
		Assert.Equal(new[] { arrived.Id, neutral.Id }, Enumerable.Range(0, lost.Count).Select(row => lost[row, lost.ColumnOf("unit")]));
		Assert.Equal(new[] { "GER", "SWE" }, Enumerable.Range(0, lost.Count).Select(row => _texts.Text(lost[row, lost.ColumnOf("owner")])));
		Assert.False(CPlaythroughPockets.Trapped(state, pocket, Pol));
		Assert.True(CPlaythroughPockets.Trapped(state, pocket, Ger));
	}
}

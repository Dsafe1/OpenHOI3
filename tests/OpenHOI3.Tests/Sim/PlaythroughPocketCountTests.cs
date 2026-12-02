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
/// Which divisions an encirclement holds and loses (<c>docs/mechanics/playthrough.md</c>, section 2), through the day's
/// look on a line of five provinces: Berlin, 2, 3, 4, and Warsaw at the far end, Germany at war with Poland. Poland
/// takes province 2 and cuts 3 and 4 off; a division falling back out of 3 as Poland takes it is still in the pocket.
/// </summary>
public class PlaythroughPocketCountTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Reb = new("REB");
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

	private static CGameState State(out CCountry germany)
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
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = Berlin };
		var poland = new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = Warsaw };
		var rebels = new CCountry { Tag = Reb, Name = "Rebels", DefinitionFile = "" };
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		var defines = new CDefines();
		defines.Set(CSupplyFigures.Military, CSupplyFigures.ThroughputImpact, CFixedPoint.Parse("4"));
		return new CGameState(new CDate(1939, 9, 1), provinces, new[] { germany, poland, rebels }, new[] { Infra, Industry }, defines: defines, wars: new[] { war });
	}

	private static CUnit Division(CGameState state, CCountry country, int province)
	{
		var unit = new CUnit(EUnitKind.Division, country.Tag) { Id = ++state.LastUnitId, Location = province, Name = "Division" };
		country.Units.Add(unit);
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

	private static void Take(CGameState state, int province) => state.Province(province).Controller = Pol;

	[Fact]
	public void A_division_falling_back_out_of_land_the_enemy_has_taken_is_counted_in_the_land_it_is_going_to()
	{
		CGameState state = State(out CCountry germany);
		CUnit unit = Division(state, germany, Fallen);
		Assert.Equal(Fallen, CPlaythroughPockets.Place(state, unit));

		// Moving out of land still its own, or into it: where it stands.
		unit.Path.Add(Last);
		Assert.Equal(Fallen, CPlaythroughPockets.Place(state, unit));

		// The enemy takes the province behind it: it is where it is falling back to.
		Take(state, Fallen);
		Assert.Equal(Last, CPlaythroughPockets.Place(state, unit));

		// Standing still on it, it has nowhere else to be.
		unit.Path.Clear();
		Assert.Equal(Fallen, CPlaythroughPockets.Place(state, unit));
	}

	[Fact]
	public void A_pocket_goes_on_while_its_divisions_fall_back_into_its_last_land_and_is_destroyed_with_them()
	{
		CGameState state = State(out CCountry germany);
		CPlaythroughPockets pockets = Pockets();
		CUnit first = Division(state, germany, Fallen), second = Division(state, germany, Fallen);
		pockets.Begin(state);

		// Poland cuts 3 and 4 off from Berlin: a pocket of two divisions, told once it has lasted a week.
		Take(state, Cut);
		Days(state, pockets, CPlaythroughPockets.LastsDays + 1);
		CPlaythroughPockets.CPocket pocket = Assert.Single(pockets.Open);
		Assert.NotEqual(0, pocket.Number);
		Assert.Equal(new[] { Fallen, Last }, pocket.Provinces.OrderBy(p => p));

		// Beaten in 3, both fall back to 4 and Poland takes 3 behind them: still the pocket's two divisions, in its last land.
		first.Path.Add(Last);
		second.Path.Add(Last);
		Take(state, Fallen);
		Days(state, pockets, 1);
		Assert.Same(pocket, Assert.Single(pockets.Open));
		Assert.Equal(new[] { Last }, pocket.Provinces);
		Assert.Equal(2, pocket.Units.Count);

		// One cut off where it stands, on land no longer the pocket's: lost in it all the same.
		long lostHour = state.TotalHours + 5;
		state.SetClock(lostHour);
		pockets.UnitRemoved(state, first, EUnitRemoval.CutOff);
		germany.Units.Remove(first);
		// The other arrives and is destroyed there.
		second.Location = Last;
		second.Path.Clear();
		Days(state, pockets, 1);
		Assert.Equal(new[] { second.Id }, pocket.Units);
		long lastLook = state.TotalHours;
		pockets.UnitRemoved(state, second, EUnitRemoval.NoRetreat);
		germany.Units.Remove(second);
		Days(state, pockets, 1);

		Assert.Empty(pockets.Open);
		CPlaythroughTable lost = _tables["pocket_unit"], ended = _tables["pocket_ended"], stages = _tables["pocket_province"];
		Assert.Equal(new[] { first.Id, second.Id }, Enumerable.Range(0, lost.Count).Select(row => lost[row, lost.ColumnOf("unit")]));
		Assert.Equal((int)EUnitRemoval.CutOff, lost[0, lost.ColumnOf("reason")]);
		Assert.Equal(lostHour, (long)lost[0, lost.ColumnOf("lost")]);
		Assert.Equal((int)EPocketEnd.Destroyed, ended[0, ended.ColumnOf("outcome")]);
		// Its last land is dated by the last look that found it, with the one division it held then.
		int last = Enumerable.Range(0, stages.Count).Single(row => stages[row, stages.ColumnOf("stage")] == CPlaythroughPockets.StageLast);
		Assert.Equal((Last, lastLook, 1), (stages[last, stages.ColumnOf("province")], (long)stages[last, stages.ColumnOf("at")], stages[last, stages.ColumnOf("divisions")]));
	}

	[Fact]
	public void A_rising_holding_land_it_took_from_a_home_is_no_pocket()
	{
		CGameState state = State(out CCountry germany);
		CPlaythroughPockets pockets = Pockets();
		pockets.Begin(state);

		// Rebels rise in 3 and 4, their division there: land cut out of Germany's home that borders an enemy, held by a
		// division of its holder - and no army cut off.
		state.Province(Fallen).Controller = Reb;
		state.Province(Last).Controller = Reb;
		Division(state, state.Country(Reb)!, Last);
		Days(state, pockets, CPlaythroughPockets.LastsDays + 1);
		Assert.Empty(pockets.Open);
		Assert.Equal(0, _tables["pocket_started"].Count);
	}
}

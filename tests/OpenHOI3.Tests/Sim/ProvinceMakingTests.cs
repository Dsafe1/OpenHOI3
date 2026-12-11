using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What one province made alone keeps for the next (<see cref="CProvinceMaking"/>): a province made with the kept making
/// comes out as one made with its own, after every change the kept making is worked out from - and the kept making is
/// let go after each of them, and kept after anything else. <c>docs/mechanics/modifiers.md</c>, section 3, and
/// <c>docs/performance.md</c>, section 16.
/// </summary>
public class ProvinceMakingTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Fra = new("FRA");

	private static readonly CBuilding Infra = new(0, "infra", 10, "infrastructure", CFixedPoint.Parse("0.1"));
	private static readonly CBuilding Industry = new(1, "industry", 10, "ic", CFixedPoint.One);
	private static readonly CBuilding NavalBase = new(2, "naval_base", 10, "", CFixedPoint.Zero);

	private static CModifier Modifier(string name, string kind, string value)
	{
		var modifier = new CModifier(name);
		modifier.Set(kind, CFixedPoint.Parse(value));
		return modifier;
	}

	private static CProvinceEdge Edge(int to) => new(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero);

	private static CProvince Land(int id, CCountryTag holder, string continent, params int[] edges)
	{
		return Coast(id, holder, continent, portSea: 0, edges);
	}

	private static CProvince Coast(int id, CCountryTag holder, string continent, int portSea, params int[] edges)
	{
		var province = new CProvince(id, $"P{id}", isSea: false)
		{
			Owner = holder, Controller = holder, Continent = continent, PortSea = portSea,
		};
		province.Cores.Add(holder);
		province.SetBuildingLevel(Infra, CFixedPoint.FromInt(5));
		province.Edges = edges.Select(Edge).ToArray();
		return province;
	}

	/// <summary>
	/// Germany at home in the west (1) with land of the east joined to it (7) and an island of the west (5), and a block of its
	/// own in the east - a port (2) on the sea (4) and the land behind it (3) - beside a French province (6) of the east.
	/// </summary>
	private static (CGameState State, CCountry Germany) World()
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 };
		var france = new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = 6 };
		CProvince port = Coast(2, Ger, "east", portSea: 4, 3, 4);
		port.SetBuildingLevel(NavalBase, CFixedPoint.One);
		var provinces = new List<CProvince>
		{
			new(0, "", isSea: false), Land(1, Ger, "west", 7), port, Land(3, Ger, "east", 2, 6),
			new(4, "S4", isSea: true) { Edges = new[] { Edge(2) } }, Land(5, Ger, "west"), Land(6, Fra, "east", 3),
			Land(7, Ger, "east", 1),
		};
		var state = new CGameState(new CDate(1936, 1, 10), provinces, new[] { germany, france }, new[] { Infra, Industry, NavalBase },
			staticModifiers: new[]
			{
				Modifier(CProvinceModifiers.Overseas, "local_manpower_modifier", "-0.75"),
				Modifier(CProvinceModifiers.Blockaded, "local_ic", "-0.5"),
			});
		CProvinceModifiers.Rebuild(state);
		return (state, germany);
	}

	[Fact]
	public void TheCheckOfWhatIsKeptFindsNothingAfterEveryChange()
	{
		// With the check on, every province made sets the kept answers beside ones worked out again and throws where they
		// differ (CGameState.CheckKept): each kind of change in turn, each province made after it.
		(CGameState state, CCountry germany) = World();
		state.CheckKept = true;
		var changes = new System.Action[]
		{
			() => state.Province(2).Blockaded = true,
			() => state.Province(2).SetBuildingLevel(NavalBase, CFixedPoint.Zero),
			() => state.Province(2).SetBuildingLevel(Infra, CFixedPoint.One),
			() => state.Province(3).Controller = Fra,
			() => germany.ActingCapital = 5,
			() => state.Province(3).SetBuildingLevel(Industry, CFixedPoint.FromInt(3)),
		};
		foreach (System.Action change in changes)
		{
			change();
			foreach (CProvince province in state.Provinces)
			{
				CProvinceModifiers.RebuildOne(state, province);
			}
		}
	}

	/// <summary>A province's modifier as made: its sources by name, then every value.</summary>
	private static string Made(CProvince province)
	{
		return string.Join(",", province.ModifierSources.Select(source => source.Modifier.Name)) + " | "
			+ string.Join(",", province.Modifier.Values.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"));
	}

	/// <summary>Every province made with the kept making and again with one of its own: the same each time.</summary>
	private static void KeptIsFresh(CGameState state)
	{
		foreach (CProvince province in state.Provinces)
		{
			CProvinceModifiers.RebuildOne(state, province);
			string kept = Made(province);
			CProvinceModifiers.RebuildOneAfresh(state, province);
			Assert.Equal(Made(province), kept);
		}
	}

	[Fact]
	public void NothingMovedKeepsTheMakingAndAnotherBuildingKeepsItToo()
	{
		(CGameState state, _) = World();
		CProvinceModifiers.RebuildOne(state, state.Province(3));
		CProvinceMaking? kept = state.ProvinceMaking;
		Assert.NotNull(kept);

		CProvinceModifiers.RebuildOne(state, state.Province(2));
		Assert.Same(kept, state.ProvinceMaking);
		state.Province(3).SetBuildingLevel(Industry, CFixedPoint.FromInt(2));
		state.Province(3).EventModifiers.Add(CTimedModifier.Given(state, state.FindStaticModifier(CProvinceModifiers.Overseas)!, 30));
		KeptIsFresh(state);
		Assert.Same(kept, state.ProvinceMaking);
	}

	[Fact]
	public void APortBlockadedLetsTheMakingGo()
	{
		(CGameState state, _) = World();
		KeptIsFresh(state);
		Assert.Equal(CFixedPoint.Zero, state.Province(3).Modifier["local_ic"]);       // its area has an open port
		CProvinceMaking? kept = state.ProvinceMaking;

		state.Province(2).Blockaded = true;
		KeptIsFresh(state);
		Assert.NotSame(kept, state.ProvinceMaking);
		Assert.Equal(CFixedPoint.Parse("-0.5"), state.Province(3).Modifier["local_ic"]);
	}

	[Fact]
	public void ANavalBaseBuiltOrLostLetsTheMakingGo()
	{
		(CGameState state, _) = World();
		KeptIsFresh(state);
		CProvinceMaking? kept = state.ProvinceMaking;

		state.Province(2).SetBuildingLevel(NavalBase, CFixedPoint.Zero);
		KeptIsFresh(state);
		Assert.NotSame(kept, state.ProvinceMaking);
		Assert.Equal(CFixedPoint.Parse("-0.5"), state.Province(3).Modifier["local_ic"]);   // no port left to the area
	}

	[Fact]
	public void RoadsBuiltOrLostLetTheMakingGo()
	{
		(CGameState state, _) = World();
		KeptIsFresh(state);
		CProvinceMaking? kept = state.ProvinceMaking;

		// The port's roads gone: the land behind it is an area of its own, with no port.
		state.Province(2).SetBuildingLevel(Infra, CFixedPoint.One);
		KeptIsFresh(state);
		Assert.NotSame(kept, state.ProvinceMaking);
		Assert.Equal(CFixedPoint.Parse("-0.5"), state.Province(3).Modifier["local_ic"]);
	}

	[Fact]
	public void AChangeOfHandsLetsTheMakingGo()
	{
		(CGameState state, _) = World();
		KeptIsFresh(state);
		CProvinceMaking? kept = state.ProvinceMaking;

		state.Province(2).Controller = Fra;
		KeptIsFresh(state);
		Assert.NotSame(kept, state.ProvinceMaking);
		kept = state.ProvinceMaking;

		state.Province(2).Owner = Fra;
		KeptIsFresh(state);
		Assert.NotSame(kept, state.ProvinceMaking);
	}

	[Fact]
	public void ACapitalMovedIsAskedAgainWithTheMakingKept()
	{
		(CGameState state, CCountry germany) = World();
		KeptIsFresh(state);
		Assert.Equal(CFixedPoint.Zero, state.Province(7).Modifier["local_manpower_modifier"]);   // joined to the capital
		CProvinceMaking? kept = state.ProvinceMaking;

		// The government to the island of the west: the land of the east joined to the old capital is overseas now, with
		// nothing but the capital moved.
		germany.ActingCapital = 5;
		KeptIsFresh(state);
		Assert.Same(kept, state.ProvinceMaking);
		Assert.Equal(CFixedPoint.Parse("-0.75"), state.Province(7).Modifier["local_manpower_modifier"]);
		germany.FollowCapital();
		KeptIsFresh(state);
		Assert.Equal(CFixedPoint.Zero, state.Province(7).Modifier["local_manpower_modifier"]);
	}
}

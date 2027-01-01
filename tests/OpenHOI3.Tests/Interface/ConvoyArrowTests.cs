using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Aid;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The convoy arrows of the supply and naval map modes against <c>docs/mechanics/convoyarrows.md</c>, each figure worked by
/// hand from the rule read out of the original (<c>reversing/findings/FINDINGS-convoyarrows.md</c>).
/// </summary>
public class ConvoyArrowTests
{
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Usa = new("USA");

	/// <summary>A port, two sea zones and another port, west to east along one row; the ports' naval bases beside them.</summary>
	private static (CGameState State, CMapPosition[] Bases) Strait() => World(
		new[] { (100, 100, false), (110, 100, true), (130, 100, true), (140, 100, false) },
		new Dictionary<int, CMapPosition> { [1] = new(102, 98), [4] = new(138, 101) });

	private static (CGameState State, CMapPosition[] Bases) World((int X, int Y, bool Sea)[] provinces, Dictionary<int, CMapPosition> bases)
	{
		var list = new List<CProvince> { new(0, "", isSea: false) };
		for (int id = 1; id <= provinces.Length; id++)
		{
			(int x, int y, bool sea) = provinces[id - 1];
			list.Add(new CProvince(id, "p" + id, isSea: sea) { CentreX = x, CentreY = y, Owner = sea ? null : Eng, Controller = sea ? null : Eng });
		}
		var countries = new[]
		{
			new CCountry { Tag = Eng, Name = "England", DefinitionFile = "" },
			new CCountry { Tag = Fra, Name = "France", DefinitionFile = "" },
			new CCountry { Tag = Usa, Name = "America", DefinitionFile = "" },
		};
		var positions = new CMapPosition[list.Count];
		foreach ((int id, CMapPosition at) in bases)
		{
			positions[id] = at;
		}
		return (new CGameState(new CDate(1936, 1, 1), list.ToArray(), countries), positions);
	}

	private static CConvoy Convoy(CCountryTag owner, int start, int end, IEnumerable<int> path, params EGoods[] carries)
	{
		var convoy = new CConvoy { Id = 1, Owner = owner, Start = start, End = end };
		convoy.Path.AddRange(path);
		foreach (EGoods goods in carries)
		{
			convoy.Carries[(int)goods] = true;
		}
		return convoy;
	}

	[Fact]
	public void AResourceConvoyRunsFromHarbourToHarbourAndAQuarterLegOn()
	{
		(CGameState state, CMapPosition[] bases) = Strait();
		CConvoy convoy = Convoy(Eng, 1, 4, new[] { 2, 3, 4 }, EGoods.Metal, EGoods.Energy);
		List<List<(int X, int Y)>> pieces = CConvoyArrows.Pieces(state, convoy, bases, 1000);
		Assert.Single(pieces);
		// The land ends are their naval bases; 2 = (int)(8 x 0.25) and (int)(1 x 0.25) = 0.
		Assert.Equal(new[] { (102, 98), (110, 100), (130, 100), (138, 101), (140, 101) }, pieces[0]);
		Assert.Equal(CArrowTypes.Move, CConvoyArrows.TypeOf(convoy));
	}

	[Fact]
	public void ASupplyConvoysCentresAreMovedThreeButItsHarboursAreNot()
	{
		(CGameState state, CMapPosition[] bases) = Strait();
		CConvoy convoy = Convoy(Eng, 1, 4, new[] { 2, 3, 4 }, EGoods.Supplies, EGoods.Fuel);
		List<List<(int X, int Y)>> pieces = CConvoyArrows.Pieces(state, convoy, bases, 1000);
		// The last leg runs (133, 103) to (138, 101): 1 = (int)(5 x 0.25), and (int)(-2 x 0.25) = 0, cut towards nought.
		Assert.Equal(new[] { (102, 98), (113, 103), (133, 103), (138, 101), (139, 101) }, pieces[0]);
		Assert.Equal(CArrowTypes.Attack, CConvoyArrows.TypeOf(convoy));
	}

	[Fact]
	public void LendLeaseIsTheInvasionArrowAndTradeTheMarch()
	{
		Assert.Equal(CArrowTypes.Invasion, CConvoyArrows.TypeOf(new CConvoy { Id = 1, Owner = Fra, Start = 1, End = 4, IsLendLease = true, LendLeaseFrom = Eng }));
		CConvoy trade = Convoy(Eng, 1, 4, new int[0], EGoods.Supplies, EGoods.Money);
		trade.IsTrade = true;
		Assert.Equal(CArrowTypes.Move, CConvoyArrows.TypeOf(trade));
	}

	[Fact]
	public void ALegAcrossTheMapsEdgeSplitsTheArrowAndTheSecondPieceStartsBeyondItsEnd()
	{
		(CGameState state, CMapPosition[] bases) = World(
			new[] { (990, 50, false), (998, 50, true), (5, 50, true), (20, 50, false) },
			new Dictionary<int, CMapPosition> { [1] = new(995, 50), [4] = new(15, 50) });
		CConvoy convoy = Convoy(Eng, 1, 4, new[] { 2, 3, 4 }, EGoods.Metal);
		List<List<(int X, int Y)>> pieces = CConvoyArrows.Pieces(state, convoy, bases, 1000);
		Assert.Equal(2, pieces.Count);
		// 998 to 5 is more than half the map: 5 + 1000 = 1005, a quarter of 7 is 1.
		Assert.Equal(new[] { (995, 50), (998, 50), (1005, 50), (1006, 50) }, pieces[0]);
		// The second starts at 5 + 1, a quarter-leg past the leg's end, and runs back through it.
		Assert.Equal(new[] { (6, 50), (5, 50), (15, 50), (17, 50) }, pieces[1]);
	}

	[Fact]
	public void AConvoyWithNoWayHasNoArrowButIsStillWanted()
	{
		(CGameState state, CMapPosition[] bases) = Strait();
		CCountry england = state.Country(Eng)!;
		england.Convoys.Add(Convoy(Eng, 1, 4, new int[0], EGoods.Metal));
		Assert.Empty(CConvoyArrows.Of(state, england, bases, 1000));
		Assert.Equal(1, CConvoyArrows.Wanted(state, england));
	}

	[Fact]
	public void TheGiversLendLeaseConvoysComeAfterItsOwnAndOnlyThoseFromIt()
	{
		(CGameState state, CMapPosition[] bases) = Strait();
		CCountry england = state.Country(Eng)!;
		CCountry france = state.Country(Fra)!;
		england.Convoys.Add(Convoy(Eng, 1, 4, new[] { 2, 3, 4 }, EGoods.Metal));
		england.Convoys.Add(Convoy(Eng, 1, 4, new[] { 2, 3, 4 }, EGoods.Supplies));
		england.LendLeaseGiving.Add(new CLendLeaseGift(Fra));
		CConvoy fromEngland = Convoy(Fra, 4, 1, new[] { 3, 2, 1 });
		var lent = new CConvoy { Id = 2, Owner = Fra, Start = 4, End = 1, IsLendLease = true, LendLeaseFrom = Eng };
		lent.Path.AddRange(new[] { 3, 2, 1 });
		var fromAmerica = new CConvoy { Id = 3, Owner = Fra, Start = 4, End = 1, IsLendLease = true, LendLeaseFrom = Usa };
		fromAmerica.Path.AddRange(new[] { 3, 2, 1 });
		france.Convoys.Add(fromEngland);
		france.Convoys.Add(lent);
		france.Convoys.Add(fromAmerica);

		Assert.Equal(3, CConvoyArrows.Wanted(state, england));
		List<CConvoyArrow> arrows = CConvoyArrows.Of(state, england, bases, 1000);
		Assert.Equal(new[] { CArrowTypes.Move, CArrowTypes.Attack, CArrowTypes.Invasion }, arrows.Select(a => a.Type));
	}

	[Fact]
	public void TheBandRunsFromTheSecondPointToTheOneBeforeTheLast()
	{
		var points = new List<Vector2> { new(0, 0), new(10, 0), new(20, 0), new(30, 0), new(32, 0) };
		List<CArrowSample> band = CArrowBand.Through(points);
		// Two legs drawn, 10 to 20 and 20 to 30, twenty cuts each; the first cut stands at the second point.
		Assert.Equal(2 * CArrowBand.Cuts, band.Count);
		Vector2 first = (band[0].Left + band[0].Right) * 0.5f;
		Assert.Equal(10f, first.X, 3);
		Assert.Equal(0f, first.Y, 3);
		Assert.True(band.All(sample => (sample.Left.X + sample.Right.X) * 0.5f < 30f));
	}

	[Fact]
	public void MakingOrCancellingAConvoyIsAChangeAndTheDaysOwnRemovalIsNot()
	{
		(CGameState state, CMapPosition[] _) = Strait();
		CCountry england = state.Country(Eng)!;
		int before = england.ConvoyChanges;
		CConvoy made = CConvoyMaker.CreateTrade(state, england, 1, 4, new bool[CGoodsPool.Count]);
		Assert.Equal(before + 1, england.ConvoyChanges);

		CConvoyMaker.Remove(england, made);
		Assert.Equal(before + 1, england.ConvoyChanges);

		england.Convoys.Add(new CConvoy { Id = 9, Owner = Eng, Start = 1, End = 4 });
		new CCancelConvoyCommand(Eng, 9).Execute(state);
		Assert.Equal(before + 2, england.ConvoyChanges);
	}
}

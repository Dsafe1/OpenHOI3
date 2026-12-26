using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ledger;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>The Statistics screen's pages and tables, against <c>docs/mechanics/statistics.md</c>.</summary>
public class LedgerTests
{
	private static CLedgerRow Row(string key, CLedgerCell cell) => new(key, new[] { cell });

	private static CLedgerPage Table(params CLedgerRow[] rows) => new("t", new[] { new CLedgerColumn("c") }, rows);

	[Fact]
	public void PagesGoRoundBothWays()
	{
		Assert.Equal(1, CLedgerPages.Step(0, forward: true));
		Assert.Equal(0, CLedgerPages.Step(25, forward: true));
		Assert.Equal(25, CLedgerPages.Step(0, forward: false));
	}

	[Theory]
	[InlineData(21, false)]
	[InlineData(22, true)]
	[InlineData(25, true)]
	public void TheLastFourPagesArePies(int page, bool pies)
	{
		Assert.Equal(pies, CLedgerPages.IsPies(page));
	}

	[Theory]
	[InlineData("soft_attack", "SOFT_ATTACK")]
	[InlineData("max_strength", "MAX_STRENGTH")]
	[InlineData("default_organisation", "DEFAULT_ORG")]
	public void AFiguresColumnIsNamedAsTheBrigadesCardNamesIt(string stat, string key)
	{
		Assert.Equal(key, CLedgerPages.StatKey(stat));
	}

	[Fact]
	public void ATableStartsInTheOrderOfItsRowNames()
	{
		CLedgerPage page = Table(Row("b", CLedgerCell.Int(1)), Row("a", CLedgerCell.Int(2)));
		Assert.Equal(new[] { "a", "b" }, page.Rows.Select(row => row.Key));
	}

	[Fact]
	public void WholeNumbersSortAsNumbersAndNotAsText()
	{
		CLedgerPage page = Table(Row("a", CLedgerCell.Int(10)), Row("b", CLedgerCell.Int(9)));
		page.Sort(0, ascending: true);
		Assert.Equal(new[] { "b", "a" }, page.Rows.Select(row => row.Key));
		page.Sort(0, ascending: false);
		Assert.Equal(new[] { "a", "b" }, page.Rows.Select(row => row.Key));
	}

	[Fact]
	public void FiguresSortAsFigures()
	{
		CLedgerPage page = Table(Row("a", CLedgerCell.Float(10.5f)), Row("b", CLedgerCell.Float(9.5f)));
		page.Sort(0, ascending: true);
		Assert.Equal("b", page.Rows[0].Key);
	}

	[Fact]
	public void EqualCellsKeepTheOrderTheyStoodIn()
	{
		CLedgerPage page = Table(Row("a", CLedgerCell.Int(1)), Row("b", CLedgerCell.Int(1)));
		page.Sort(0, ascending: false);
		Assert.Equal(new[] { "a", "b" }, page.Rows.Select(row => row.Key));
	}

	[Fact]
	public void AFigureIsWrittenToOnePlaceAndAShareAsAWholePercent()
	{
		Assert.Equal("2.5", CLedgerCell.Float(2.5f).Text);
		Assert.Equal("45%", CLedgerCell.Percent(0.455f).Text);
	}

	[Fact]
	public void TheShipsSunkPageHasItsOwnColumnsGapsAndAll()
	{
		Assert.Equal(new[] { (0, 150), (150, 375), (385, 450), (500, 700), (700, 800), (800, 900) }, CLedgerColumns.Of(5, 6));
	}

	[Fact]
	public void TheFirstPageTakesTheFilesTwoWidths()
	{
		Assert.Equal(new[] { (0, 130), (130, 205), (205, 280) }, CLedgerColumns.Of(0, 3));
	}

	[Fact]
	public void TheStrategicPagesShareTheirRoomAndStopTwelveShort()
	{
		IReadOnlyList<(int Left, int Right)> spans = CLedgerColumns.Of(9, 9);
		Assert.Equal((0, 98), spans[0]);
		Assert.Equal((110, 208), spans[1]);
		Assert.Equal(880, spans[8].Left);
	}

	[Fact]
	public void TheBrigadeFiguresStand43Apart()
	{
		IReadOnlyList<(int Left, int Right)> spans = CLedgerColumns.Of(16, 19);
		Assert.Equal((275, 318), spans[3]);
		Assert.Equal(19, spans.Count);
	}

	[Fact]
	public void TheShipFiguresLastThreeAre42Wide()
	{
		IReadOnlyList<(int Left, int Right)> spans = CLedgerColumns.Of(17, 19);
		Assert.Equal((287, 327), spans[3]);
		Assert.Equal((820, 862), spans[16]);
		Assert.Equal((863, 905), spans[17]);
	}

	[Fact]
	public void TheAlliedComparisonsStepFromTheirFirstColumn()
	{
		Assert.Equal(new[] { (-12, 72), (73, 102), (101, 130) }, CLedgerColumns.Of(2, 3));
		Assert.Equal((158, 218), CLedgerColumns.Of(3, 2)[1]);
		Assert.Equal((193, 253), CLedgerColumns.Of(4, 2)[1]);
	}

	[Fact]
	public void APageNeverHasFewerColumnsThanItsTable()
	{
		Assert.Equal(9, CLedgerColumns.Of(1, 9).Count);
	}

	[Fact]
	public void EveryPagesTitleIsTheTitleItIsBuiltWith()
	{
		CGameState state = World();
		var pages = new CLedgerPages(state, state.Country(new CCountryTag("GER"))!, key => key);
		for (int page = 0; page < CLedgerPages.Count; page++)
		{
			Assert.Equal(pages.Build(page).Title, pages.Title(page));
		}
	}

	private static CGameState World()
	{
		var germany = new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "", Capital = 1 };
		var nobody = new CCountry { Tag = new CCountryTag("XXX"), Name = "Nobody", DefinitionFile = "", Capital = 2 };
		var provinces = new[]
		{
			new CProvince(0, "p0", isSea: false),
			new CProvince(1, "Berlin", isSea: false) { Owner = germany.Tag, Controller = germany.Tag, Points = 7 },
			new CProvince(2, "p2", isSea: false),
		};
		return new CGameState(new CDate(1936, 1, 1), provinces, new[] { germany, nobody });
	}

	[Fact]
	public void TheFirstPageListsOnlyCountriesWithLandAndWhatTheyHold()
	{
		CGameState state = World();
		CLedgerPage page = new CLedgerPages(state, state.Country(new CCountryTag("GER"))!, key => key).Build(0);
		CLedgerRow row = Assert.Single(page.Rows);
		Assert.Equal("Germany", row.Cells[0].Text);
		Assert.Equal("7.0", row.Cells[2].Text);
	}

	[Fact]
	public void UsedByIndustryIsWhatADayOfTheCountrysIcWouldCostInResources()
	{
		CGameState state = World();
		CCountry germany = state.Country(new CCountryTag("GER"))!;
		CIndustrialCapacity.FillResourcesNeeded(germany, 201);
		germany.Usage[EGoods.Metal] = CFixedPoint.FromInt(3);

		CLedgerPage page = new CLedgerPages(state, germany, key => key).Build(CLedgerPages.Economy + 2);

		CLedgerRow industry = page.Rows.Single(row => row.Cells[0].Text == "LEDGER_USED_INDUSTRY");
		string Cell(CLedgerRow row, EGoods goods) => row.Cells[1 + (int)goods].Text;
		Assert.Equal("201.0", Cell(industry, EGoods.Metal));
		Assert.Equal("402.0", Cell(industry, EGoods.Energy));
		Assert.Equal("100.5", Cell(industry, EGoods.RareMaterials));
		Assert.Equal("0.0", Cell(industry, EGoods.Supplies));
		// What left the stockpile is the row beside it, and not a share of this one.
		Assert.Equal("3.0", Cell(page.Rows.Single(row => row.Cells[0].Text == "LEDGER_USED_TROOPS"), EGoods.Metal));
	}

	[Fact]
	public void TheTributeRowsAreWhatCameFromPuppetsAndWentToTheOverlordToday()
	{
		CGameState state = World();
		CCountry germany = state.Country(new CCountryTag("GER"))!;
		germany.TributeReceived[EGoods.Money] = CFixedPoint.Parse("1.5");
		germany.TributeSent[EGoods.Supplies] = CFixedPoint.Parse("-2.25");

		CLedgerPage page = new CLedgerPages(state, germany, key => key).Build(CLedgerPages.Economy + 2);

		string Cell(string key, EGoods goods) => page.Rows.Single(row => row.Cells[0].Text == key).Cells[1 + (int)goods].Text;
		Assert.Equal("1.5", Cell("LEDGER_PUPPET_FROM", EGoods.Money));
		Assert.Equal("0.0", Cell("LEDGER_PUPPET_FROM", EGoods.Supplies));
		// Sent is held below nought, and shown so.
		Assert.Equal("-2.3", Cell("LEDGER_PUPPET_TO", EGoods.Supplies));
	}

	[Fact]
	public void WithNoUnitsThePiesOfAllKeepTheirThreeSlicesAndTheNeedHasNone()
	{
		CGameState state = World();
		CLedgerPage page = new CLedgerPages(state, state.Country(new CCountryTag("GER"))!, key => key).Build(22);
		Assert.Equal(4, page.Pies!.Count);
		// Land, air and sea always, a kind with nothing among them; nothing to draw, a total of nought giving no percent.
		Assert.Equal(new[] { "LEDGER_LAND - 0 LEDGER_BRIGADE_TITLE", "LEDGER_AIR - 0 AIRWINGS", "LEDGER_NAVAL - 0 LEDGER_SHIP_TITLE" },
			page.Pies[0].Slices.Select(slice => slice.Label));
		Assert.Equal("LEDGER_LAND - 0 LE_SUPPLIES", page.Pies[1].Slices[0].Label);
		Assert.Equal("LEDGER_NAVAL - 0 LE_FUEL", page.Pies[2].Slices[2].Label);
		Assert.All(page.Pies.Take(3), pie => Assert.All(pie.Slices, slice => Assert.True(slice.Percent < 1)));
		// What reinforcement needs has slices only above a tenth.
		Assert.Empty(page.Pies[3].Slices);
	}

	[Fact]
	public void TheShipsSunkPageNamesTheShipOrWingThatSankEachAndNotItsFleet()
	{
		(CGameState state, CCountry germany) = WorldWithForces();
		CSubUnit wing = germany.Units.Single(unit => unit.Kind == EUnitKind.Air).SubUnits[0];
		(wing.Id, wing.Name) = (501, "I./JG 1");
		var enemy = new CCountryTag("XXX");
		CSubUnit Ship(int id, string name, int by) => new(wing.Type) { Id = id, Name = name, SunkById = by };
		CSunkShips.Add(state, enemy, Ship(601, "Alpha", by: 501));
		// Sunk itself since, and found among the sunk; and one whose sinker is gone from the game.
		CSunkShips.Add(state, germany.Tag, Ship(602, "Beta", by: 601));
		CSunkShips.Add(state, enemy, Ship(603, "Gamma", by: 999));

		CLedgerPage page = new CLedgerPages(state, germany, key => key).Build(5);

		string[] By(string ship) => page.Rows.Single(row => row.Key == ship).Cells.Skip(3).Select(cell => cell.Text).ToArray();
		Assert.Equal(new[] { "I./JG 1", "interceptor", "Germany" }, By("Alpha"));
		Assert.Equal(new[] { "Alpha", "interceptor", "Nobody" }, By("Beta"));
		Assert.Equal(new[] { "", "", "" }, By("Gamma"));
	}

	[Fact]
	public void RowsWithNoNameStandLastWhereADeclaredWindowAsks()
	{
		CLedgerPage page = Table(Row("", CLedgerCell.Int(1)), Row("b", CLedgerCell.Int(2)), Row("a", CLedgerCell.Int(3)));
		page.BlankLast();
		Assert.Equal(new[] { "a", "b", "" }, page.Rows.Select(row => row.Key));
		page = Table(Row("a", CLedgerCell.Of("")), Row("b", CLedgerCell.Of("x")), Row("c", CLedgerCell.Of("y")));
		page.Sort(0, ascending: true);
		page.BlankLast(0);
		Assert.Equal(new[] { "b", "c", "a" }, page.Rows.Select(row => row.Key));
	}

	[Theory]
	[InlineData(627f, 0.703, "627", "70%")]
	[InlineData(1.3f, 0.09, "1.3", "9.0%")]
	[InlineData(0.02f, 0.0002, "<0.1", "<0.1%")]
	[InlineData(0f, 0, "0", "0%")]
	[InlineData(23.6f, 0.108, "23.6", "11%")]
	public void ADeclaredWindowsLegendWritesNoFigureAsNoughtThatIsNone(float figure, double share, string figureText, string shareText)
	{
		var slice = new CLedgerSlice("", 0, new CColor(1f, 1f, 1f)) { Figure = figure, Share = share };
		Assert.Equal(figureText, slice.FigureText);
		Assert.Equal(shareText, slice.ShareText);
	}

	[Fact]
	public void WithNoBrigadeOfTheKindAPageByTypeHasNoSlices()
	{
		CGameState state = World();
		CLedgerPage page = new CLedgerPages(state, state.Country(new CCountryTag("GER"))!, key => key).Build(23);
		Assert.Equal(4, page.Pies!.Count);
		Assert.All(page.Pies, pie => Assert.Empty(pie.Slices));
	}

	private static CSubUnitType BrigadeType(string key, EUnitBranch branch, int place, string supplies, string fuel)
	{
		var type = new CSubUnitType(key, branch) { DatabaseIndex = place };
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.Parse("10"));
		type.Stats.Values.Set("supply_consumption", CFixedPoint.Parse(supplies));
		type.Stats.Values.Set("fuel_consumption", CFixedPoint.Parse(fuel));
		return type;
	}

	private static void AddUnit(CGameState state, CCountry owner, EUnitKind kind, CSubUnitType type, int brigades, string strength = "10")
	{
		var unit = new CUnit(kind, owner.Tag) { Id = ++state.LastUnitId, Location = 1, Name = "unit " + state.LastUnitId };
		for (int brigade = 0; brigade < brigades; brigade++)
		{
			unit.SubUnits.Add(new CSubUnit(type) { Unit = unit, Strength = CFixedPoint.Parse(strength) });
		}
		owner.Units.Add(unit);
	}

	/// <summary>Four infantry and two armour on land, a wing and three ships; the armour's four brigades at half strength.</summary>
	private static (CGameState State, CCountry Germany) WorldWithForces()
	{
		CGameState state = World();
		CCountry germany = state.Country(new CCountryTag("GER"))!;
		AddUnit(state, germany, EUnitKind.Division, BrigadeType("infantry_brigade", EUnitBranch.Land, 0, supplies: "1", fuel: "0"), brigades: 4);
		AddUnit(state, germany, EUnitKind.Division, BrigadeType("armor_brigade", EUnitBranch.Land, 3, supplies: "2", fuel: "3"), brigades: 2);
		AddUnit(state, germany, EUnitKind.Air, BrigadeType("interceptor", EUnitBranch.Air, 5, supplies: "7", fuel: "5"), brigades: 1);
		AddUnit(state, germany, EUnitKind.Navy, BrigadeType("destroyer", EUnitBranch.Naval, 9, supplies: "1", fuel: "2"), brigades: 3);
		return (state, germany);
	}

	[Fact]
	public void TheFirstPieOfAllCountsBrigadesByKindAndCutsEachShareToAWholePercent()
	{
		(CGameState state, CCountry germany) = WorldWithForces();
		CLedgerPie split = new CLedgerPages(state, germany, key => key).Build(22).Pies![0];

		Assert.Equal(new[] { "LEDGER_LAND - 6 LEDGER_BRIGADE_TITLE", "LEDGER_AIR - 1 AIRWINGS", "LEDGER_NAVAL - 3 LEDGER_SHIP_TITLE" },
			split.Slices.Select(slice => slice.Label));
		// Of ten: 60, 10 and 30.
		Assert.Equal(new[] { 60, 10, 30 }, split.Slices.Select(slice => slice.Percent));
		Assert.Equal(new CColor(1f, 0f, 0f), split.Slices[0].Colour);
		Assert.Equal(new CColor(0f, 1f, 0f), split.Slices[1].Colour);
		Assert.Equal(new CColor(0f, 0f, 1f), split.Slices[2].Colour);
	}

	[Fact]
	public void InThePiesOfWhatIsUsedTheAirAndTheNavyStandUnderEachOthersNames()
	{
		(CGameState state, CCountry germany) = WorldWithForces();
		IReadOnlyList<CLedgerPie> pies = new CLedgerPages(state, germany, key => key).Build(22).Pies!;

		// Land uses 4 x 1 + 2 x 2 = 8, the wing 7, the three ships 3: the original writes the ships' under the air's name.
		Assert.Equal(new[] { "LEDGER_LAND - 8 LE_SUPPLIES", "LEDGER_AIR - 3 LE_SUPPLIES", "LEDGER_NAVAL - 7 LE_SUPPLIES" },
			pies[1].Slices.Select(slice => slice.Label));
		// Of 18: 44.4, 16.6 and 38.8, each cut off, so six hundredths are left undrawn.
		Assert.Equal(new[] { 44, 16, 38 }, pies[1].Slices.Select(slice => slice.Percent));
		// Fuel: land 6, the wing 5, the ships 6.
		Assert.Equal(new[] { "LEDGER_LAND - 6 LE_FUEL", "LEDGER_AIR - 6 LE_FUEL", "LEDGER_NAVAL - 5 LE_FUEL" },
			pies[2].Slices.Select(slice => slice.Label));
	}

	/// <summary>The forces, and a second wing at half strength whose reinforcement costs 100 IC a day; nothing else needs any.</summary>
	private static (CGameState State, CCountry Germany) WorldWithAWingShort()
	{
		(CGameState state, CCountry germany) = WorldWithForces();
		CSubUnitType bomber = BrigadeType("tactical_bomber", EUnitBranch.Air, 6, supplies: "0", fuel: "0");
		bomber.Stats.Values.Set(CSubUnitStats.BuildCostIc, CFixedPoint.Parse("100"));
		bomber.Stats.Values.Set(CSubUnitStats.BuildCostManpower, CFixedPoint.Parse("1"));
		bomber.Stats.Values.Set(CSubUnitStats.RepairCostMultiplier, CFixedPoint.Parse("1"));
		AddUnit(state, germany, EUnitKind.Air, bomber, brigades: 1, strength: "5");
		return (state, germany);
	}

	[Fact]
	public void AnEnhancedGamesFixPutsTheAirsAndTheNavysFiguresUnderTheirOwnNames()
	{
		(CGameState state, CCountry germany) = WorldWithAWingShort();
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		IReadOnlyList<CLedgerPie> pies = new CLedgerPages(state, germany, key => key).Build(22).Pies!;

		// The wing's 7 supplies and 5 fuel under the air's name, the ships' 3 and 6 under the navy's.
		Assert.Equal(new[] { "LEDGER_LAND - 8 LE_SUPPLIES", "LEDGER_AIR - 7 LE_SUPPLIES", "LEDGER_NAVAL - 3 LE_SUPPLIES" },
			pies[1].Slices.Select(slice => slice.Label));
		Assert.Equal(new[] { 44, 38, 16 }, pies[1].Slices.Select(slice => slice.Percent));
		Assert.Equal(new[] { "LEDGER_LAND - 6 LE_FUEL", "LEDGER_AIR - 5 LE_FUEL", "LEDGER_NAVAL - 6 LE_FUEL" },
			pies[2].Slices.Select(slice => slice.Label));
		// What the short wing needs is the air's, drawn in the air's green.
		Assert.Equal(new[] { "LEDGER_LAND - 0 IC_MOD_TECH", "LEDGER_AIR - 100 IC_MOD_TECH", "LEDGER_NAVAL - 0 IC_MOD_TECH" },
			pies[3].Slices.Select(slice => slice.Label));
		Assert.Equal(new[] { 0, 100, 0 }, pies[3].Slices.Select(slice => slice.Percent));
		Assert.Equal(new CColor(0f, 1f, 0f), pies[3].Slices[1].Colour);
		// The first pie was right and is as it was.
		Assert.Equal("LEDGER_AIR - 2 AIRWINGS", pies[0].Slices[1].Label);
	}

	[Fact]
	public void WithoutTheFixAnEnhancedGameAndAFaithfulOneWriteTheWingsNeedUnderTheNavysName()
	{
		string[] original = { "LEDGER_LAND - 0 IC_MOD_TECH", "LEDGER_AIR - 0 IC_MOD_TECH", "LEDGER_NAVAL - 100 IC_MOD_TECH" };

		(CGameState faithful, CCountry germany) = WorldWithAWingShort();
		Assert.Equal(original, new CLedgerPages(faithful, germany, key => key).Build(22).Pies![3].Slices.Select(slice => slice.Label));

		(CGameState without, CCountry other) = WorldWithAWingShort();
		without.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(new[] { OpenHOI3.Sim.Rules.EFix.ShownFigures }));
		IReadOnlyList<CLedgerPie> pies = new CLedgerPages(without, other, key => key).Build(22).Pies!;
		Assert.Equal(original, pies[3].Slices.Select(slice => slice.Label));
		Assert.Equal(new[] { "LEDGER_LAND - 8 LE_SUPPLIES", "LEDGER_AIR - 3 LE_SUPPLIES", "LEDGER_NAVAL - 7 LE_SUPPLIES" },
			pies[1].Slices.Select(slice => slice.Label));
	}

	[Fact]
	public void APageByTypeHasASliceForEachTypeMetInTheDatabasesOrderInTheOriginalsColours()
	{
		(CGameState state, CCountry germany) = WorldWithForces();
		IReadOnlyList<CLedgerPie> pies = new CLedgerPages(state, germany, key => key).Build(23).Pies!;

		Assert.Equal(new[] { "infantry_brigade - 4 LEDGER_BRIGADE_TITLE", "armor_brigade - 2 LEDGER_BRIGADE_TITLE" },
			pies[0].Slices.Select(slice => slice.Label));
		// Of six: 66.6 and 33.3.
		Assert.Equal(new[] { 66, 33 }, pies[0].Slices.Select(slice => slice.Percent));
		// The first type met is white and the second red.
		Assert.Equal(new CColor(1f, 1f, 1f), pies[0].Slices[0].Colour);
		Assert.Equal(new CColor(1f, 0f, 0f), pies[0].Slices[1].Colour);
		Assert.Equal(new[] { "infantry_brigade - 4 LE_SUPPLIES", "armor_brigade - 4 LE_SUPPLIES" }, pies[1].Slices.Select(slice => slice.Label));
		Assert.Equal(new[] { 50, 50 }, pies[1].Slices.Select(slice => slice.Percent));
	}

	[Theory]
	[InlineData(144f, 172f, 83)]
	[InlineData(11f, 172f, 6)]
	[InlineData(17f, 172f, 9)]
	[InlineData(1f, 1f, 100)]
	public void ASlicesPercentIsCutOffAndNotRounded(float figure, float total, int percent)
	{
		Assert.Equal(percent, CLedgerPages.Percent(figure, total));
	}

	[Fact]
	public void ATotalOfNoughtGivesAPercentBelowOne()
	{
		Assert.True(CLedgerPages.Percent(0f, 0f) < 1);
		Assert.True(CLedgerPages.Percent(3f, 0f) < 1);
	}

	[Fact]
	public void APieIsAHundredWedgesFromThreeOClockAgainstTheClock()
	{
		IReadOnlyList<CLedgerPieFan> fans = CLedgerPieShape.Fans(new[] { 25, 0, 50 }, 70f, 70f);

		// A slice of nothing has no fan and takes no wedge.
		Assert.Equal(new[] { 0, 2 }, fans.Select(fan => fan.Slice));
		// A quarter: from the rim at three o'clock, 25 wedges up to twelve - up the screen is the smaller y.
		Assert.Equal(26, fans[0].Rim.Count);
		Assert.Equal(new System.Numerics.Vector2(70f, 0f), fans[0].Rim[0]);
		Assert.Equal(0f, fans[0].Rim[25].X, 3);
		Assert.Equal(-70f, fans[0].Rim[25].Y, 3);
		// The next begins where that ended and goes on round by nine o'clock to six.
		Assert.Equal(fans[0].Rim[25], fans[1].Rim[0]);
		Assert.Equal(-70f, fans[1].Rim[25].X, 3);
		Assert.Equal(0f, fans[1].Rim[50].X, 3);
		Assert.Equal(70f, fans[1].Rim[50].Y, 3);
	}

	[Fact]
	public void APieStandsFromTheScreensMiddleLessItsOffsetAndHangsUnderThatPoint()
	{
		// The shipped file's figures: the window's corner 555 left and 344 above the screen's middle.
		var middle = new System.Numerics.Vector2(555f, 344f);
		var size = new System.Numerics.Vector2(70f, 70f);
		System.Numerics.Vector2 point = CLedgerPiePlacement.Point(middle, new System.Numerics.Vector2(220f, 180f));

		Assert.Equal(new System.Numerics.Vector2(335f, 164f), point);
		Assert.Equal(new System.Numerics.Vector2(335f, 234f), CLedgerPiePlacement.Middle(point, size));
		Assert.Equal(new System.Numerics.Vector2(293f, 140f), CLedgerPiePlacement.Heading(point, new System.Numerics.Vector2(-42f, -24f)));
		// The second label: back by the pie's size, down by the first's height.
		Assert.Equal(new System.Numerics.Vector2(425f, 200f),
			CLedgerPiePlacement.Label(point, size, new System.Numerics.Vector2(160f, 20f), run: 16f));
		// The block of colour: from 151 to 155, both ends at the second position's height.
		(System.Numerics.Vector2 from, System.Numerics.Vector2 to) = CLedgerPiePlacement.Bar(point, size,
			new System.Numerics.Vector2(151f, 99f), new System.Numerics.Vector2(155f, 25f), run: 0f);
		Assert.Equal(new System.Numerics.Vector2(416f, 189f), from);
		Assert.Equal(new System.Numerics.Vector2(420f, 189f), to);
	}

	[Fact]
	public void APositionTheFilesLackHasTheOriginalsOwnFigure()
	{
		var point = new System.Numerics.Vector2(335f, 164f);
		var size = new System.Numerics.Vector2(70f, 70f);
		Assert.Equal(new System.Numerics.Vector2(265f, -6f), CLedgerPiePlacement.Heading(point, null));
		Assert.Equal(new System.Numerics.Vector2(295f, 24f), CLedgerPiePlacement.Label(point, size, null, run: 0f));
		(System.Numerics.Vector2 from, System.Numerics.Vector2 to) = CLedgerPiePlacement.Bar(point, size, null, null, run: 0f);
		Assert.Equal(new System.Numerics.Vector2(275f, 32f), from);
		Assert.Equal(new System.Numerics.Vector2(280f, 32f), to);
	}

	[Fact]
	public void EveryPageCanBeBuilt()
	{
		CGameState state = World();
		var pages = new CLedgerPages(state, state.Country(new CCountryTag("GER"))!, key => key);
		for (int page = 0; page < CLedgerPages.Count; page++)
		{
			Assert.NotNull(pages.Build(page));
		}
	}
}

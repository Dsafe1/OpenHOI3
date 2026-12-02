using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What the playthrough record keeps of a war's end and the home front (<c>docs/mechanics/playthrough.md</c>): how each
/// country left a war and how it ended - a peace, an annexation, a capitulation, none said - a province's change of owner
/// and how, a surrender and what brought it, a country's month of unity, threat, officers and IC by use and its parties'
/// popularity, and an older save's block of fewer columns read with nought in those it lacks.
/// </summary>
public class PlaythroughSettlementTests
{
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Fra = new("FRA");

	private static CGameState Enhanced(CGameState state)
	{
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		return state;
	}

	private static string Text(CGameState state, CPlaythroughTable table, int row, string column) =>
		state.Playthrough.Texts.Text(table[row, table.ColumnOf(column)]);

	private static int Figure(CPlaythroughTable table, int row, string column) => table[row, table.ColumnOf(column)];

	private static CPlaythroughTable T(CGameState state, string name) => state.Playthrough.TableNamed(name)!;

	/// <summary>Poland attacking France, the two alone, on <see cref="WarTests.World"/>.</summary>
	private static (CGameState State, CWar War) PolandAgainstFrance()
	{
		CGameState state = WarTests.World();
		state.Alliances.Clear();
		state.Guarantees.Clear();
		state.Country(new CCountryTag("LIT"))!.Overlord = null;
		var war = new CWar("test");
		state.Wars.Add(war);
		CWarSides.Join(state, war, Pol, attacking: true);
		CWarSides.Join(state, war, Fra, attacking: false);
		return (Enhanced(state), war);
	}

	[Fact]
	public void A_war_ended_by_an_annexation_tells_who_was_annexed_by_whom_and_the_land_that_changed_owner()
	{
		CGameState state = Enhanced(ScriptWorld.State(atWar: true));

		CAnnexation.Annex(state, state.Country(ScriptWorld.Ger)!, state.Country(ScriptWorld.Pol)!);

		CPlaythroughTable sides = T(state, "war_side"), ended = T(state, "war_ended"), owners = T(state, "province_owner");
		Assert.Equal(1, sides.Count);
		Assert.Equal(("POL", 0, (int)ESettlement.Annexation, "GER"), (Text(state, sides, 0, "country"), Figure(sides, 0, "joined"),
			Figure(sides, 0, "how"), Text(state, sides, 0, "by")));
		Assert.Equal(1, ended.Count);
		Assert.Equal((1, (int)ESettlement.Annexation, "POL", "GER"), (Figure(ended, 0, "war"), Figure(ended, 0, "how"),
			Text(state, ended, 0, "country"), Text(state, ended, 0, "by")));
		// Warsaw, held by its owner, goes to the annexer.
		Assert.Equal(1, owners.Count);
		Assert.Equal((4, "POL", "GER", (int)ESettlement.Annexation), (Figure(owners, 0, "province"), Text(state, owners, 0, "from"),
			Text(state, owners, 0, "to"), Figure(owners, 0, "how")));

		// The hour's look tells nothing again: the leaving and the end were told as they happened.
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
		Assert.Equal((1, 1), (sides.Count, ended.Count));
	}

	[Fact]
	public void A_peace_tells_each_side_leaving_to_the_other_and_the_land_it_gave()
	{
		(CGameState state, CWar _) = PolandAgainstFrance();
		CProvince paris = state.Province(4);
		paris.Controller = Pol;
		paris.Cores.Add(Pol);

		CPeace.Apply(state, new COffer(EOfferKind.Peace, Pol, Fra, EOfferStage.Accepted, true, state.TotalHours), state.Country(Pol)!, state.Country(Fra)!);

		CPlaythroughTable sides = T(state, "war_side"), ended = T(state, "war_ended"), owners = T(state, "province_owner");
		// Poland, the lone attacker, leaves first and so ends the war; France leaves after it. Each left to the other.
		Assert.Equal(new[] { ("POL", "FRA"), ("FRA", "POL") },
			Enumerable.Range(0, sides.Count).Select(row => (Text(state, sides, row, "country"), Text(state, sides, row, "by"))));
		Assert.All(Enumerable.Range(0, sides.Count), row => Assert.Equal((int)ESettlement.Peace, Figure(sides, row, "how")));
		Assert.Equal(((int)ESettlement.Peace, "POL", "FRA"), (Figure(ended, 0, "how"), Text(state, ended, 0, "country"), Text(state, ended, 0, "by")));
		Assert.Equal((4, "FRA", "POL", (int)ESettlement.Peace), (Figure(owners, 0, "province"), Text(state, owners, 0, "from"),
			Text(state, owners, 0, "to"), Figure(owners, 0, "how")));
	}

	[Fact]
	public void A_surrender_is_told_with_its_war_and_what_brought_it_and_the_capitulation_after_it()
	{
		(CGameState state, CWar _) = PolandAgainstFrance();
		CCountry france = state.Country(Fra)!;
		france.NationalUnity = CFixedPoint.FromInt(50);
		CProvince paris = state.Province(4);
		paris.Cores.Add(Fra);
		paris.Points = 3;
		paris.Controller = Pol;
		CSurrender.CountVictoryPoints(state);

		Assert.True(CSurrender.RunDaily(state, france));

		CPlaythroughTable surrender = T(state, "surrender");
		Assert.Equal(1, surrender.Count);
		Assert.Equal(("FRA", "POL", 1, 1000, 50_000), (Text(state, surrender, 0, "country"), Text(state, surrender, 0, "to"),
			Figure(surrender, 0, "war"), Figure(surrender, 0, "occupied"), Figure(surrender, 0, "unity")));
		CPlaythroughTable sides = T(state, "war_side");
		int left = Enumerable.Range(0, sides.Count).Single(row => Text(state, sides, row, "country") == "FRA");
		Assert.Equal(((int)ESettlement.Capitulation, "POL"), (Figure(sides, left, "how"), Text(state, sides, left, "by")));
	}

	[Fact]
	public void A_scripts_end_war_run_inside_a_capitulation_is_the_capitulation_and_alone_is_the_scripts()
	{
		(CGameState state, CWar war) = PolandAgainstFrance();
		using (state.Playthrough.Settling(state, ESettlement.Capitulation, Pol, Fra))
		using (state.Playthrough.Settling(state, ESettlement.Script, Pol, Fra))
		{
			CWarSides.Leave(state, war, Fra);
		}
		using (state.Playthrough.Settling(state, ESettlement.Script, Fra, Pol))
		{
			CWarSides.Leave(state, war, Pol);
		}
		CPlaythroughTable sides = T(state, "war_side");
		Assert.Equal(new[] { ("FRA", (int)ESettlement.Capitulation, "POL"), ("POL", (int)ESettlement.Script, "FRA") },
			Enumerable.Range(0, sides.Count).Select(row => (Text(state, sides, row, "country"), Figure(sides, row, "how"), Text(state, sides, row, "by"))));
	}

	[Fact]
	public void A_war_left_with_nothing_said_of_how_is_told_unknown_and_a_faithful_game_keeps_no_settling()
	{
		(CGameState state, CWar war) = PolandAgainstFrance();
		CWarSides.Leave(state, war, Fra);
		CPlaythroughTable ended = T(state, "war_ended");
		Assert.Equal(((int)ESettlement.Unknown, "FRA", ""), (Figure(ended, 0, "how"), Text(state, ended, 0, "country"), Text(state, ended, 0, "by")));

		CGameState faithful = WarTests.World();
		using (faithful.Playthrough.Settling(faithful, ESettlement.Peace, Pol, Fra))
		{
			Assert.Equal(0, faithful.Playthrough.Rows);
		}
	}

	[Fact]
	public void A_countrys_month_keeps_its_home_front_and_its_parties_popularity()
	{
		var group = new CIdeologyGroup("right", 0, 0);
		group.Ideologies.Add("fascistic");
		group.IdeologyOrder.Add("fascistic");
		group.Ideologies.Add("paternal_autocrat");
		group.IdeologyOrder.Add("paternal_autocrat");
		CGameState state = ScriptWorld.State(groups: new[] { group });
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		germany.NationalUnity = CFixedPoint.FromInt(70);
		germany.Dissent = CFixedPoint.Parse("2.5");
		germany.WarExhaustion = CFixedPoint.Parse("1.25");
		germany.Neutrality = CFixedPoint.FromInt(60);
		germany.OfficerRatio = CFixedPoint.Parse("0.9");
		germany.ProductionShares[1] = CFixed15.FromThousandths(new CFixedPoint(250));
		germany.ProductionShares[2] = CFixed15.FromThousandths(new CFixedPoint(500));
		germany.Popularity = new OpenHOI3.Sim.Politics.CPartyFigures(state.Ideologies.Count);
		germany.Popularity.Values[1] = 45_000;
		Enhanced(state);

		CDate before = state.Date;
		state.SetClock(new CDate(1936, 7, 1).DayNumber * (long)CGameState.HoursPerDay);
		state.Playthrough.RunHour(state, before);

		CPlaythroughTable months = T(state, "country_month");
		int row = Enumerable.Range(0, months.Count).Single(r => Text(state, months, r, "country") == "GER");
		Assert.Equal((70_000, 2_500, 1_250, 60_000, 900), (Figure(months, row, "unity"), Figure(months, row, "dissent"),
			Figure(months, row, "war_exhaustion"), Figure(months, row, "neutrality"), Figure(months, row, "officers")));
		Assert.Equal((250, 500), (Figure(months, row, "ic_consumer"), Figure(months, row, "ic_production")));
		CPlaythroughTable parties = T(state, "party_month");
		// A party of none has no row.
		int party = Enumerable.Range(0, parties.Count).Single(r => Text(state, parties, r, "country") == "GER");
		Assert.Equal(("fascistic", 45_000), (Text(state, parties, party, "party"), Figure(parties, party, "popularity")));
	}

	[Fact]
	public void An_older_saves_block_of_fewer_columns_is_read_with_nought_in_those_it_lacks()
	{
		var texts = new CPlaythroughTexts();
		var older = new CPlaythroughTable("war_ended", "*war");
		older.Add(100, 3);
		byte[] block = CPlaythroughBlock.Pack(older, 0, 1, texts);

		var now = new CPlaythroughTable("war_ended", "*war how *$country *$by");
		Assert.True(CPlaythroughBlock.Unpack(block, now, texts));
		Assert.Equal((100, 3, 0, 0, 0), (now.Hours[0], now[0, 0], now[0, 1], now[0, 2], now[0, 3]));
		Assert.Equal(new[] { 0 }, now.Where(0, 3));

		// A row of the first columns' figures alone has nought in the rest, as an older block's.
		now.Add(200, 4);
		Assert.Equal((4, 0, 0, 0), (now[1, 0], now[1, 1], now[1, 2], now[1, 3]));
		Assert.Throws<ArgumentException>(() => now.Add(200, 1, 2, 3, 4, 5));

		// A newer engine's, of more columns than the table, is not read.
		var wider = new CPlaythroughTable("war_ended", "*war how *$country *$by extra");
		wider.Add(100, 3, 1, texts.Of("POL"), texts.Of("GER"), 9);
		Assert.False(CPlaythroughBlock.Unpack(CPlaythroughBlock.Pack(wider, 0, 1, texts), new CPlaythroughTable("war_ended", "*war how *$country *$by"), texts));
	}
}

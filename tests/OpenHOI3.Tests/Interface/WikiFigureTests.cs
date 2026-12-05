using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Figures the Wiki states that must hold as the game holds them, and agree from one page to another
/// (<c>docs/mechanics/wiki.md</c>): how far a unit went, the map wrapping east to west; a war's attrition and men lost, a
/// country's while it was in it and on land.
/// </summary>
public class WikiFigureTests
{
	private static readonly CCountryTag Eng = new("ENG");

	private static string Localise(string key) => key;

	/// <summary>A map 5,616 pixels across with a province near each edge and one in the middle, all on one line.</summary>
	private static CGameState Map(int mapWidth) => new(new CDate(1936, 1, 1),
		new[]
		{
			new CProvince(0, "", isSea: false),
			new CProvince(1, "East", isSea: false) { CentreX = 5580, CentreY = 1000 },
			new CProvince(2, "West", isSea: false) { CentreX = 22, CentreY = 1000 },
			new CProvince(3, "Middle", isSea: false) { CentreX = 2800, CentreY = 1000 },
		},
		new[] { new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "" } })
	{ MapWidth = mapWidth };

	[Fact]
	public void A_step_across_the_maps_edge_is_measured_the_short_way_round_in_the_games_kilometres()
	{
		var record = new CWikiRecord(Map(5616), new CWikiWords(Localise));
		// The game's kilometres: four to a pixel, as the original measures how far apart two provinces are.
		const double KmPerPixel = 4;

		// 5,580 to 22 is 58 pixels round the back, not 5,558 across the front.
		Assert.Equal(58 * KmPerPixel, record.Km(1, 2), 6);
		Assert.Equal(58 * KmPerPixel, record.Km(2, 1), 6);
		Assert.Equal(2780 * KmPerPixel, record.Km(1, 3), 6);
		Assert.Equal(2778 * KmPerPixel, record.Km(2, 3), 6);

		// A road east, across the edge and back: four steps, none of them the long way.
		var road = new List<(long Hour, int Province)> { (0, 3), (24, 1), (48, 2), (72, 1) };
		Assert.Equal((2780 + 58 + 58) * KmPerPixel, record.RoadKm(road), 6);
	}

	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Fall Weiss declared on 1 August 1939, the United Kingdom joining Poland on 15 September. Both lose men to attrition in
	/// August and in September; a German division attacks at Mlawa every other day from 1 August, 13:00, to 9 August, noon;
	/// German bombers strike the Polish division there on 20 August; and on 25 August a day's battle at Warsaw costs
	/// 3,200 men. The war's month rows written at 1 September and 1 October.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Poland()
	{
		var state = new CGameState(new CDate(1939, 8, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Warsaw", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(3, "London", isSea: false) { Owner = Eng, Controller = Eng },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
				new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var bomber = new CSubUnitType("tactical_bomber", EUnitBranch.Air);
		CUnit Unit(EUnitKind kind, CSubUnitType type, CCountryTag owner, int id, int at)
		{
			var unit = new CUnit(kind, owner) { Id = id, Location = at, Name = $"{owner.Value} {id}" };
			unit.SubUnits.Add(new CSubUnit(type) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(100) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Unit(EUnitKind.Division, infantry, Ger, 1, 1), polish = Unit(EUnitKind.Division, infantry, Pol, 2, 1);
		CUnit british = Unit(EUnitKind.Division, infantry, Eng, 3, 3), wing = Unit(EUnitKind.Air, bomber, Ger, 4, 2);
		CUnit warsaw = Unit(EUnitKind.Division, infantry, Pol, 5, 2);
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		void Hour(long at, CDate before)
		{
			state.SetClock(start + at);
			state.Playthrough.RunHour(state, before);
		}
		void Fight(ECombatKind kind, int province, CUnit attacker, CUnit defender, long from, long to, long attackerLost, long defenderLost)
		{
			state.SetClock(start + from);
			var battle = new CCombat(province, kind);
			battle.Attacker.Add(attacker);
			battle.Defender.Add(defender);
			state.Combats.Add(battle);
			CStrengthTrace.Lost(state, attacker.SubUnits[0], attackerLost, ELossCause.Combat, battle);
			CStrengthTrace.Lost(state, defender.SubUnits[0], defenderLost, kind == ECombatKind.Land ? ELossCause.Combat : ELossCause.Bombing, battle);
			state.SetClock(start + to);
			battle.IsConcluded = true;
			battle.AttackerLost = false;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}

		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);

		for (int i = 0; i < 5; i++)
		{
			Fight(ECombatKind.Land, 1, german, polish, i * 48 + 13, i == 4 ? 8 * 24 + 12 : i * 48 + 20, 100, 100);
		}
		state.SetClock(start + 14 * 24);
		CStrengthTrace.Lost(state, british.SubUnits[0], 5_000, ELossCause.Attrition);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 2_000, ELossCause.Attrition);
		Fight(ECombatKind.GroundBombing, 1, wing, polish, 19 * 24 + 10, 19 * 24 + 14, 0, 4_000);
		Fight(ECombatKind.Land, 2, german, warsaw, 24 * 24 + 6, 24 * 24 + 18, 12_000, 20_000);
		Hour(31 * 24, new CDate(1939, 8, 31));

		state.SetClock(start + 45 * 24);
		war.Defenders.Add(Eng);
		state.Playthrough.RunHour(state, state.Date);
		state.SetClock(start + 50 * 24);
		CStrengthTrace.Lost(state, british.SubUnits[0], 3_000, ELossCause.Attrition);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 1_000, ELossCause.Attrition);
		Hour(61 * 24, new CDate(1939, 9, 30));
		return (state, new CWiki(WarWords));
	}

	private static string WarWords(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ENG" => "United Kingdom",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"ENG_ADJ" => "British",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	private static CWikiTable Casualties(CWikiPage page) =>
		page.Sections.Single(s => s.Heading == "Casualties").Blocks.Single(b => b.Table is not null).Table!;

	private static string Cell(CWikiTable table, string country, string column) =>
		Says(table.Rows.Single(row => Says(row.Cells[0]) == country).Cells[table.Columns.FindIndex(c => c.Header == column)]);

	[Fact]
	public void A_wars_page_says_nothing_of_attrition_which_is_its_countries_own()
	{
		(CGameState state, CWiki wiki) = Poland();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiTable casualties = Casualties(page);

		// The record keeps a country's attrition by the month, not by the war it was fighting: no column, no sentence, no
		// infobox line of it on the war's page.
		Assert.DoesNotContain(casualties.Columns, c => c.Header == "Attrition");
		Assert.DoesNotContain(Texts(page).Append(Says(page.Lead)), text => text.Contains("attrition", StringComparison.OrdinalIgnoreCase));
		Assert.DoesNotContain(page.Infobox, row => (row.Left is { } l && Says(l).Contains("attrition")) || (row.Right is { } r && Says(r).Contains("attrition")));

		// Its whole game's attrition is the country's own, both months', on its page.
		var record = new CWikiRecord(state, new CWikiWords(WarWords));
		Assert.Equal(8_000, record.LossesByCause(new[] { "ENG" }, 0, state.TotalHours, record.IsDivision)[ELossCause.Attrition]);
	}

	[Fact]
	public void A_wars_men_lost_in_land_battles_are_its_list_of_battles_men_lost_on_land()
	{
		(CGameState state, CWiki wiki) = Poland();
		CWikiTable casualties = Casualties(wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!);
		CWikiPage list = wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-1"))!;

		// Mlawa's five engagements cost each side 50 men, Warsaw Germany 1,200 and Poland 2,000; the 400 Poland lost to the
		// bombers on 20 August are the air attack's. The United Kingdom lost nothing in them, so Poland's side is one row.
		Assert.Equal("1,250", Cell(casualties, "Germany", "Men"));
		Assert.Equal("2,050", Cell(casualties, "Poland and allies", "Men"));
		Assert.Equal("3,300", Says(casualties.Rows[^1].Cells[1]));
		Assert.Equal("3,300", Says(list.Infobox.Single(row => row.Label == "Men lost on land").Value!));

		// The country's own page says the same, in its battles on land.
		CWikiPage poland = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!;
		Assert.Contains("losing 2,050 men in its battles on land", Says(poland.Sections.Single(s => s.Heading == "Wars").Blocks[0].Paragraph!));
	}

	private static IEnumerable<string> Texts(CWikiPage page) => page.Sections.SelectMany(s => s.Blocks).SelectMany(b =>
		(b.Paragraph is { } p ? new[] { Says(p) } : Array.Empty<string>()).Concat(b.List?.Items.Select(Says) ?? Enumerable.Empty<string>()));

	[Fact]
	public void A_battles_days_are_its_dates_days_on_every_page()
	{
		(CGameState state, CWiki wiki) = Poland();
		var record = new CWikiRecord(state, new CWikiWords(WarWords));

		// Mlawa: from 1 August, 13:00, to 9 August, noon - 191 hours, but "1–9 August", nine days.
		Assert.Equal(9, record.BattleDays(1));
		CWikiPage battle = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"))!;
		Assert.Contains(Texts(battle), t => t.EndsWith("The battle ended on 9 August 1939, after nine days."));

		CWikiPage main = wiki.Page(state, CWikiAddress.Main)!;
		Assert.Contains(Texts(main), t => t == "… that the Battle of Mlawa lasted nine days, the longest since 1 August 1939?");

		CWikiTable land = wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-1"))!.Sections
			.Single(s => s.Heading.StartsWith("Land battles")).Blocks.Single().Table!;
		Assert.Equal("9", Cell(land, "Battle of Mlawa", "Days"));
		Assert.Equal("1", Cell(land, "Battle of Warsaw", "Days"));
	}

	[Fact]
	public void A_state_with_no_maps_width_does_not_wrap()
	{
		var record = new CWikiRecord(Map(0), new CWikiWords(Localise));
		Assert.Equal(5558 * 4.0, record.Km(1, 2), 6);
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What the Wiki's unit, commander, country and war pages tell of who inflicted what on whom
/// (<c>docs/mechanics/wiki.md</c>, section 4): a unit's losses inflicted beside its own, a commander's record by
/// circumstance, a country's enemies, and how a war turned.
/// </summary>
public class WikiContentTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>
	/// Fall Weiss from 1 September 1939: a German division led by a general attacks a Polish one on the plains of Mlawa
	/// twenty times, ten days apart - winning the first twelve and losing the rest, every other one by night, the last ten
	/// on frozen ground, the first eight in autumn - each time losing half a point of strength, taking two off the Poles and
	/// dealing them those two, taking half a point back. Germany takes eleven Polish provinces, one every ten days from the
	/// 6th of September, and Poland retakes six of them from the 9th of January. The record is read on 19 March 1940.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Campaign(int engagements = 20)
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int id = 1; id <= 12; id++)
		{
			provinces.Add(new CProvince(id, id == 1 ? "Mlawa" : $"Province {id}", isSea: false) { Owner = Pol, Controller = Pol });
		}
		provinces.Add(new CProvince(13, "Berlin", isSea: false) { Owner = Ger, Controller = Ger });
		provinces[1].Terrain = new CTerrain("plains", false, default);
		var state = new CGameState(new CDate(1939, 9, 1), provinces,
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			var leader = new CLeader(100 + id) { Country = owner, Rank = 2, Type = ELeaderType.Land, Name = $"leader {id}", Skill = 2, Unit = unit };
			unit.Leader = leader;
			state.Leaders[leader.Id] = leader;
			return unit;
		}
		CUnit german = Division(Ger, 1, "1. Infanterie-Division"), polish = Division(Pol, 2, "8 Dywizja Piechoty");
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);

		// What happens, in the order of its hours: the engagements, and the provinces changing hands.
		var steps = new List<(long Hour, Action Step)>();
		for (int i = 0; i < engagements; i++)
		{
			int n = i;
			steps.Add((start + n * 240 + 1, () =>
			{
				CProvince mlawa = state.Province(1);
				mlawa.IsNight = n % 2 == 0;
				mlawa.Climate = n < 8 ? 4 : 5;
				mlawa.Weather.Frozen = n >= 10 ? CFixedPoint.FromInt(1) : CFixedPoint.Zero;
				var battle = new CCombat(1, ECombatKind.Land);
				battle.Attacker.Add(german);
				battle.Defender.Add(polish);
				state.Combats.Add(battle);
				state.SetClock(start + n * 240 + 6);
				CStrengthTrace.Lost(state, german.SubUnits[0], 500, ELossCause.Combat, battle);
				CStrengthTrace.Lost(state, polish.SubUnits[0], 2_000, ELossCause.Combat, battle);
				// Each side's fire on the other, and what settling took (the record's own count since 2026-12-04).
				CDamageTrace.ShotAtUnit(state, battle, german, polish, 2_000, 0);
				CDamageTrace.ShotAtUnit(state, battle, polish, german, 500, 0);
				CDamageTrace.SettledUnit(state, battle, polish, 2_000, 0, 10_000, 0, 8_000, 0);
				CDamageTrace.SettledUnit(state, battle, german, 500, 0, 10_000, 0, 9_500, 0);
				state.SetClock(start + n * 240 + 12);
				battle.IsConcluded = true;
				battle.AttackerLost = n >= 12;
				state.Playthrough.BattleEnded(state, battle);
				state.Combats.Remove(battle);
			}));
		}
		void Hand(CProvince province, CCountryTag from, CCountryTag to)
		{
			state.Playthrough.ControllerChanged(state, province, from, to);
			province.Controller = to;
		}
		for (int k = 0; k < 11; k++)
		{
			CProvince taken = state.Province(2 + k);
			steps.Add((start + (5 + 10 * k) * 24 + 3, () => Hand(taken, Pol, Ger)));
		}
		for (int k = 0; k < 6; k++)
		{
			CProvince retaken = state.Province(2 + k);
			steps.Add((start + (130 + 10 * k) * 24 + 3, () => Hand(retaken, Ger, Pol)));
		}
		foreach ((long hour, Action step) in steps.OrderBy(s => s.Hour))
		{
			state.SetClock(hour);
			step();
		}
		state.SetClock(start + 200 * 24);
		return (state, new CWiki(Localise));
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Info(CWikiPage page, string label) => Says(page.Infobox.Single(row => row.Label == label).Value!);

	[Fact]
	public void A_divisions_page_sets_what_it_inflicted_beside_what_it_lost()
	{
		(CGameState state, CWiki wiki) = Campaign();
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		// Dealt is kept a thousand times finer; two points a battle are 200 men, twenty battles 4,000.
		Assert.Equal((40_000L, 10_000L), record.Inflicted(1));
		Assert.Equal(20, record.InflictedByBattle(1).Count);

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "1"))!;
		Assert.Contains("It fought in 20 battles, losing 1,000 men in them. On land it cost the enemy 4,000 men, 4 times what it lost there.", Says(page.Lead));
		// On land, as the lead says it: the ratio is against its land losses.
		Assert.Equal("4,000 men on land, 4 times what it lost there", Info(page, "Inflicted"));
		CWikiBlock block = page.Sections.Single(s => s.Heading == "Battles").Blocks.Single();
		CWikiTable battles = block.Table!;
		Assert.Equal(new[] { "Battle", "Dates", "Side", "Result", "Inflicted", "Men lost" }, battles.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "200", "50" }, battles.Rows[0].Cells.Skip(4).Select(Says));
		Assert.Equal(new[] { "4,000", "1,000" }, battles.Rows[^1].Cells.Skip(4).Select(Says));
		Assert.Equal(battles.Rows.Count, battles.Keys.Count);
		Assert.Contains("Inflicted", block.Hint);
		Assert.Null(block.Note);

		// The Poles' division inflicted a quarter of what it lost.
		CWikiPage polish = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "2"))!;
		Assert.Contains("On land it cost the enemy 1,000 men, 25% of what it lost there.", Says(polish.Lead));
	}

	[Fact]
	public void A_ratio_is_said_in_words_and_not_past_twenty_to_one()
	{
		(CGameState state, _) = Campaign();
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("3.2 times what it lost", record.Ratio(320, 100));
		Assert.Equal("12 times what it lost", record.Ratio(1_200, 100));
		Assert.Equal("about as much as it lost", record.Ratio(102, 100));
		Assert.Equal("40% of what it lost", record.Ratio(40, 100));
		Assert.Null(record.Ratio(222, 1));
		Assert.Null(record.Ratio(100, 0));
	}

	[Fact]
	public void A_commanders_record_is_told_by_ground_weather_and_season_with_what_his_side_inflicted()
	{
		(CGameState state, CWiki wiki) = Campaign();
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal((40_000L, 10_000L), record.LeaderInflicted(101));
		var rows = record.LeaderRecordBy(101);
		CWikiCircumstance Row(string label) => rows.Single(x => x.Label == label);
		Assert.Equal((20, 12, 8), (Row("On open plains").Battles, Row("On open plains").Won, Row("On open plains").Lost));
		Assert.Equal((10, 6, 4), (Row("At night").Battles, Row("At night").Won, Row("At night").Lost));
		Assert.Equal((10, 2, 8), (Row("On frozen ground").Battles, Row("On frozen ground").Won, Row("On frozen ground").Lost));
		Assert.Equal((8, 8, 0), (Row("Autumn").Battles, Row("Autumn").Won, Row("Autumn").Lost));
		Assert.Equal((12, 4, 8), (Row("Winter").Battles, Row("Winter").Won, Row("Winter").Lost));
		Assert.DoesNotContain(rows, x => x.Label is "In mud" or "Spring" or "Summer");
		// The ground first, then the weather, then the seasons in the year's order.
		Assert.Equal(CWikiCircumstance.Ground, rows[0].Group);
		Assert.True(rows.IndexOf(Row("Autumn")) < rows.IndexOf(Row("Winter")));

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "101"))!;
		Assert.Equal("In battles on land, the side leader 1 fought on cost the enemy 4,000 men and lost 1,000: it inflicted 4 times what it lost.",
			Says(page.Sections.Single(s => s.Heading == "Battles").Blocks[0].Paragraph!));
		CWikiSection stat = page.Statistics.Single(s => s.Heading == "Record by circumstance");
		var tables = stat.Blocks.Where(b => b.Table is not null).Select(b => b.Table!).ToList();
		Assert.Equal(new[] { "Ground", "Weather", "Season" }, tables.Select(t => t.Columns[0].Header));
		Assert.Equal(new[] { "On open plains", "20", "12", "8", "60%" }, tables[0].Rows.Single().Cells.Select(Says));
		Assert.Equal(new[] { "Autumn", "8", "8", "–", "100%" }, tables[2].Rows[0].Cells.Select(Says));
		Assert.All(tables, t => Assert.True(t.Fit));
	}

	[Fact]
	public void A_countrys_enemies_are_tabled_with_battles_men_and_provinces_each_way()
	{
		(CGameState state, CWiki wiki) = Campaign();
		var record = new CWikiRecord(state, new CWikiWords(Localise));
		CWikiEnemy poland = record.Enemies("GER").Single();
		Assert.Equal("POL", poland.Country);
		Assert.Equal((20, 12, 8), (poland.Battles, poland.Won, poland.Lost));
		Assert.Equal((1_000L, 4_000L), (poland.MenLost, poland.EnemyMenLost));
		Assert.Equal((11, 6), (poland.ProvincesTaken, poland.ProvincesLost));

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		List<string> headings = page.Sections.Select(s => s.Heading).ToList();
		Assert.Equal(headings.IndexOf("Wars") + 1, headings.IndexOf("Enemies"));
		CWikiSection enemies = page.Sections.Single(s => s.Heading == "Enemies");
		Assert.Equal("Germany has fought one country.", Says(enemies.Blocks[0].Paragraph!));
		CWikiTable table = enemies.Blocks[1].Table!;
		// A column of nothing - convoy ships, here - is left out.
		Assert.Equal(new[] { "Country", "Battles", "Won–lost", "Men lost", "Enemy men lost", "Provinces taken", "Provinces lost" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "Poland", "20", "12–8", "1,000", "4,000", "11", "6" }, table.Rows.Single().Cells.Select(Says));
		Assert.Equal("POL", table.Rows.Single().Cells[0][0].Flag);
		Assert.True(table.Sortable);
		Assert.Equal(CWikiCountryPage.EnemiesShown, table.Cap);

		// From the other side, each way the other way round.
		CWikiEnemy germany = record.Enemies("POL").Single();
		Assert.Equal((20, 8, 12, 4_000L, 1_000L, 6, 11), (germany.Battles, germany.Won, germany.Lost, germany.MenLost, germany.EnemyMenLost, germany.ProvincesTaken, germany.ProvincesLost));
	}

	[Fact]
	public void A_wars_page_tells_how_it_turned_from_the_ground_each_side_held()
	{
		(CGameState state, CWiki wiki) = Campaign();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		List<string> headings = page.Sections.Select(s => s.Heading).ToList();
		Assert.Equal(headings.IndexOf("Course of the war") + 1, headings.IndexOf("How the war turned"));
		CWikiSection turn = page.Sections.Single(s => s.Heading == "How the war turned");
		Assert.Equal("Germany held most ground in January 1940; since then it has lost an average of two provinces a month. "
			+ "Today Germany holds five and Poland six of the 11 provinces that have passed between the sides.", Says(turn.Blocks[0].Paragraph!));

		CWikiChart ground = turn.Blocks.First(b => b.Chart?.Unit == "Provinces").Chart!;
		Assert.Equal(new[] { "Germany", "Poland" }, ground.Lines.Select(l => l.Label));
		// The war's first day, the first of each month after, and the day the record was read.
		Assert.Equal(new CDate(1939, 9, 1).DayNumber, ground.Points[0].Day);
		Assert.Equal(new long[] { 0, 11 }, ground.Points[0].Values);
		Assert.Equal(new long[] { 11, 0 }, ground.Points.Single(p => p.Day == new CDate(1940, 1, 1).DayNumber).Values);
		Assert.Equal(new long[] { 5, 6 }, ground.Points[^1].Values);
		Assert.Equal(8, ground.Points.Count);

		CWikiChart won = turn.Blocks.First(b => b.Chart?.Unit == "Battles won").Chart!;
		Assert.Equal(20, won.Points.Sum(p => p.Values[0] + p.Values[1]));
		Assert.Equal(12, won.Points.Sum(p => p.Values[0]));
		Assert.Equal(new CDate(1939, 9, 1).DayNumber, won.Points[0].Day);
	}

	[Fact]
	public void A_war_of_too_few_battles_has_no_turn_to_tell()
	{
		// The same months and provinces, with 19 battles on land: one short of what a turn is told for.
		(CGameState state, CWiki wiki) = Campaign(CWikiWarPage.TurnBattles - 1);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		Assert.DoesNotContain(page.Sections, s => s.Heading == "How the war turned");

		// And a commander of fewer than five battles decided has no record by circumstance.
		(state, wiki) = Campaign(CWikiLeaderPage.CircumstanceBattles - 1);
		Assert.DoesNotContain(wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "101"))!.Statistics, s => s.Heading == "Record by circumstance");
	}
}

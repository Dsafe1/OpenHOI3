using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A past page's fallback where the record cut at its day holds no change of a figure (<c>docs/mechanics/wiki.md</c>,
/// section 9): what the first change after the day changed from, read from the whole record - "not recorded" where that
/// change keeps none - and never the game's value now. A war's sides, a commander's career, laws and offices, who held a
/// province, and a country in the record's first month.
/// </summary>
public class WikiAsOfFallbackTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Eth = new("ETH");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"ITA" => "Italy",
		"ETH" => "Ethiopia",
		"head_of_state" => "Head of State",
		"head_of_government" => "Head of Government",
		"armament_minister" => "Armament Minister",
		"economic_law" => "Economic Laws",
		"basic_mobilisation" => "Basic Mobilisation",
		"war_economy" => "War Economy",
		"total_economic_mobilisation" => "Total Economic Mobilisation",
		_ => key,
	};

	private static long Hour(int year, int month, int day) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CWikiRecord AsOf(CGameState state, int year, int month, int day) =>
		new(state, new CWikiWords(Localise), CWikiAsOf.Hour(new CDate(year, month, day).DayNumber));

	private static CWikiAddress On(string address, int year, int month, int day) =>
		CWikiAddress.Parse(address)!.Value with { AsOfDay = new CDate(year, month, day).DayNumber };

	/// <summary>
	/// From 1 January 1936, read on 1 January 1938. Italy's war on Ethiopia under way as the record began; Ethiopia leaves
	/// it, annexed, on 1 May 1936, and is no longer among the game's defenders. Dessie passes from Ethiopia to Italy on 1 April
	/// 1936, Addis Abeba on 1 May. Germany's head of government changes from Hess to Göring on 1 January 1937, its Armament
	/// Minister to Todt that day in a row that keeps no "from", as a record begun before the column; its economy goes from
	/// Basic Mobilisation to War Economy on 1 June 1937, Italy's to Total Economic Mobilisation in a row with no "from".
	/// Rommel, a German commander, earns Desert Fox on 1 March 1937. No month has been counted.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		var economy = new CLawGroup("economic_law", 0);
		foreach (string law in new[] { "basic_mobilisation", "war_economy", "total_economic_mobilisation" })
		{
			economy.Laws.Add(new CLaw("economic_law", new CModifier(law)) { Index = economy.Laws.Count });
		}
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Roma", isSea: false) { Owner = Ita, Controller = Ita },
				new CProvince(3, "Dessie", isSea: false) { Owner = Ita, Controller = Ita },
				new CProvince(4, "Addis Abeba", isSea: false) { Owner = Ita, Controller = Ita },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Eth, Name = "Ethiopia", DefinitionFile = "", Capital = 4 },
			})
		{
			GovernmentPositions = new[] { new CGovernmentPosition("head_of_state", 1, false), new CGovernmentPosition("head_of_government", 2, false),
				new CGovernmentPosition("armament_minister", 3, true) },
			LawGroups = new[] { economy },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Second Italo-Abyssinian War", new CDate(1935, 10, 3));
		war.Attackers.Add(Ita);
		war.Defenders.Add(Eth);
		state.Wars.Add(war);
		CCountry germany = state.Country(Ger)!;
		foreach (var (id, name) in new[] { (1, "Adolf Hitler"), (2, "Rudolf Hess"), (3, "Hermann Göring"), (4, "Hjalmar Schacht"), (5, "Fritz Todt") })
		{
			germany.Ministers[id] = new CMinister(id, name) { Ideology = "national_socialist" };
		}
		germany.Government["head_of_state"] = germany.Ministers[1];
		germany.Government["head_of_government"] = germany.Ministers[3];
		germany.Government["armament_minister"] = germany.Ministers[5];
		germany.Laws["economic_law"] = economy.Laws[1];
		state.Country(Ita)!.Laws["economic_law"] = economy.Laws[2];
		var rommel = new CLeader(7) { Name = "Rommel", Country = Ger, Type = ELeaderType.Land, Rank = 2, Skill = 3 };
		rommel.Traits.Add(new CTrait("desert_fox"));
		state.Leaders[7] = rommel;
		state.Playthrough.Start(state);
		// Ethiopia gone from the war: the game no longer has it on a side.
		war.Defenders.Remove(Eth);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), ita = Of("ITA"), eth = Of("ETH");
		// The record's first row, its first day.
		Row("decision", Hour(1936, 1, 1), ger, Of("rhineland"));
		Row("province_controller", Hour(1936, 4, 1), 3, eth, ita);
		Row("province_owner", Hour(1936, 4, 1), 3, eth, ita, 0);
		Row("war_side", Hour(1936, 5, 1), 1, eth, 0, 0, 0, 0);
		Row("province_controller", Hour(1936, 5, 1), 4, eth, ita);
		Row("province_owner", Hour(1936, 5, 1), 4, eth, ita, 0);
		Row("annexed", Hour(1936, 5, 1), eth, ita);
		Row("minister", Hour(1937, 1, 1), ger, Of("head_of_government"), 3, 2);
		Row("minister", Hour(1937, 1, 1), ger, Of("armament_minister"), 5, 0);
		Row("leader_trait", Hour(1937, 3, 1), 7, Of("desert_fox"));
		Row("law", Hour(1937, 6, 1), ger, Of("economic_law"), Of("war_economy"), Of("basic_mobilisation"));
		Row("law", Hour(1937, 6, 1), ita, Of("economic_law"), Of("total_economic_mobilisation"), 0);
		state.SetClock(Hour(1938, 1, 1));
		return (state, new CWiki(Localise));
	}

	[Fact]
	public void A_past_war_keeps_a_country_there_from_its_start_that_left_after_the_day()
	{
		(CGameState state, _) = World();
		CWikiRecord then = AsOf(state, 1936, 2, 1);
		Assert.Equal(new Dictionary<string, int> { ["ITA"] = 1, ["ETH"] = 2 }, then.WarSides(1));
		Assert.Equal((2, -1L, -1L), then.WarMembers(1)["ETH"]);
		Assert.Equal(2, then.WarSpans(1)["ETH"].Side);
		Assert.Equal(new[] { (1, 2, -1L, -1L) }, then.CountryWars("ETH"));
		// After its leaving the cut record holds the row itself; as the record stands, so does the whole.
		Assert.Equal((2, -1L, Hour(1936, 5, 1)), AsOf(state, 1936, 6, 1).WarMembers(1)["ETH"]);
		Assert.Equal(2, new CWikiRecord(state, new CWikiWords(Localise)).WarSides(1)["ETH"]);
	}

	[Fact]
	public void A_past_war_page_names_both_sides()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, On("wiki://war/1", 1936, 2, 1))!;
		Assert.Contains("between Italy and Ethiopia", Says(page.Lead));
	}

	[Fact]
	public void A_past_country_reads_its_laws_and_offices_from_the_first_change_after_the_day()
	{
		(CGameState state, _) = World();
		CCountry germany = state.Country(Ger)!, italy = state.Country(Ita)!;
		CWikiRecord then = AsOf(state, 1936, 3, 1);
		// The law the first adoption after the day replaced; where it keeps none, not known - never the law now.
		Assert.Equal(new[] { new CWikiLaws.CSpan("basic_mobilisation", -1, -1) }, CWikiLaws.Spans(then, germany, "economic_law"));
		Assert.Equal(new[] { new CWikiLaws.CSpan("", -1, -1) }, CWikiLaws.Spans(then, italy, "economic_law"));
		// The holder the first taking after the day replaced; where it keeps none, no term.
		Assert.Equal(new[] { 2 }, CWikiOffices.Holders(then, germany, "head_of_government").Select(t => t.Minister));
		Assert.Empty(CWikiOffices.Holders(then, germany, "armament_minister"));
		var government = CWikiAsOf.Government(then, germany);
		Assert.Equal(new[] { "head_of_state", "head_of_government" }, government.Keys);
		Assert.Equal(2, government["head_of_government"].Id);
		Assert.Equal(new[] { "armament_minister" }, CWikiAsOf.Unrecorded(then, germany));
		// As the record stands, each as the game holds it, the record's changes before it.
		var now = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(new[] { "basic_mobilisation", "war_economy" }, CWikiLaws.Spans(now, germany, "economic_law").Select(s => s.Law));
		Assert.Equal(new[] { 2, 3 }, CWikiOffices.Holders(now, germany, "head_of_government").Select(t => t.Minister));
		Assert.Empty(CWikiAsOf.Unrecorded(now, germany));
	}

	[Fact]
	public void A_past_country_page_says_a_holder_or_law_not_recorded_where_the_record_keeps_none()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage germany = wiki.Page(state, On("wiki://country/GER", 1936, 3, 1))!;
		var cabinet = germany.Sections.Single(s => s.Heading == "Government").Blocks[0];
		Assert.Equal(new[] { "Head of State|Adolf Hitler", "Head of Government|Rudolf Hess", "Armament Minister|Not recorded" },
			cabinet.Table!.Rows.Select(row => Says(row.Cells[0]) + "|" + Says(row.Cells[1])));
		Assert.NotNull(cabinet.Note);
		var laws = germany.Sections.Single(s => s.Heading == "Laws").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal("Basic Mobilisation", Says(Assert.Single(laws.Rows).Cells[1]));

		CWikiPage italy = wiki.Page(state, On("wiki://country/ITA", 1936, 3, 1))!;
		var block = italy.Sections.Single(s => s.Heading == "Laws").Blocks.Single(b => b.Table is not null);
		Assert.Equal("Not recorded", Says(Assert.Single(block.Table!.Rows).Cells[1]));
		Assert.NotNull(block.Note);
	}

	[Fact]
	public void A_past_province_is_held_by_whom_the_first_change_after_the_day_took_it_from()
	{
		(CGameState state, _) = World();
		CWikiRecord then = AsOf(state, 1936, 2, 1);
		Assert.Equal("ETH", CWikiPocketMap.HolderAt(then, 3, then.Now));
		Assert.Equal("ETH", CWikiPocketMap.HolderAt(then, 4, then.Now));
		// One the record never changed is the game's; after the change, its taker.
		Assert.Equal("GER", CWikiPocketMap.HolderAt(then, 1, then.Now));
		Assert.Equal("ITA", CWikiPocketMap.HolderAt(AsOf(state, 1936, 6, 1), 4, Hour(1936, 6, 1)));
		Assert.Equal("ITA", CWikiPocketMap.HolderAt(new CWikiRecord(state, new CWikiWords(Localise)), 3, Hour(1937, 1, 1)));
		// The battle page's aftermath and the maps' land at the start ask the same.
		Assert.Equal("ETH", then.FirstHolder(3));
	}

	[Fact]
	public void In_the_records_first_month_a_country_holding_land_exists()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage germany = wiki.Page(state, On("wiki://country/GER", 1936, 1, 15))!;
		Assert.DoesNotContain(germany.Infobox, row => row.Label == "Status");
		Assert.StartsWith("Germany is governed from Berlin with Adolf Hitler as head of state and Rudolf Hess as head of government.", Says(germany.Lead));
		// No month counted yet: no industry told.
		Assert.DoesNotContain(germany.Infobox, row => row.Label == "Industry");

		// Ethiopia, annexed since, held its land then; after its annexation it is gone.
		Assert.True(CWikiAsOf.Existed(AsOf(state, 1936, 3, 1), "ETH"));
		Assert.False(CWikiAsOf.Existed(AsOf(state, 1936, 6, 1), "ETH"));
		Assert.StartsWith("Ethiopia is governed from Addis Abeba", Says(wiki.Page(state, On("wiki://country/ETH", 1936, 3, 1))!.Lead));
		// Its paper ran on the day, though it owns no land now.
		Assert.NotNull(OpenHOI3.Interface.Wiki.Paper.CWikiPaperPage.Run(AsOf(state, 1936, 3, 1), "ETH"));
	}

	[Fact]
	public void A_past_commanders_traits_and_categories_leave_out_one_earned_after_the_day()
	{
		(CGameState state, _) = World();
		CLeader rommel = state.Leaders[7];
		CWikiRecord then = AsOf(state, 1936, 6, 1);
		Assert.Empty(CWikiAsOf.Traits(then, rommel));
		Assert.Single(CWikiAsOf.Traits(AsOf(state, 1937, 6, 1), rommel));
		var address = new CWikiAddress(EWikiKind.Leader, "7");
		Assert.DoesNotContain("traits-desert_fox", new CWikiCategories(then).Line(address).Select(run => run.Link?.Id ?? ""));
		Assert.Contains("traits-desert_fox", new CWikiCategories(new CWikiRecord(state, new CWikiWords(Localise))).Line(address).Select(run => run.Link?.Id ?? ""));
	}

	/// <summary>
	/// A commander's career as of a past day: one battle on 11 September 1939, his skill raised from 2 to 3 on 20 October;
	/// read as of 20 September his year's line has the skill he had then, never his now.
	/// </summary>
	[Fact]
	public void A_past_commanders_career_has_his_skill_then()
	{
		var pol = new CCountryTag("POL");
		var provinces = new List<CProvince> { new(0, "", isSea: false), new(1, "Mlawa", isSea: false) { Owner = pol, Controller = pol } };
		provinces[1].Terrain = new CTerrain("plains", false, default);
		var state = new CGameState(new CDate(1939, 9, 1), provinces,
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = pol, Name = "Poland", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, int skill)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = $"Division {id}" };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			var leader = new CLeader(100 + id) { Country = owner, Rank = 2, Type = ELeaderType.Land, Name = $"leader {id}", Skill = skill, Unit = unit };
			unit.Leader = leader;
			state.Leaders[leader.Id] = leader;
			return unit;
		}
		CUnit german = Division(Ger, 1, 3), polish = Division(pol, 2, 2);
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		state.SetClock(start + 10 * 24 + 1);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		state.SetClock(start + 10 * 24 + 12);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
		state.Playthrough.TableNamed("leader_skill")!.Add(Hour(1939, 10, 20), 101, 2, 3);
		state.SetClock(start + 60 * 24);
		var wiki = new CWiki(Localise);

		string SkillIn1939(CWikiPage page) => Says(page.Statistics.SelectMany(s => s.Blocks).Select(b => b.Table).First(t => t is not null)!.Rows[0].Cells[2]);
		CWikiPage then = wiki.Page(state, On("wiki://leader/101", 1939, 9, 20))!;
		Assert.Equal("2", SkillIn1939(then));
		Assert.Equal("2", Says(then.Infobox.Single(row => row.Label == "Skill").Value!));
		Assert.Equal("3", SkillIn1939(wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "101"))!));
	}
}

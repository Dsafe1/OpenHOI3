using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A unit's page in the Wiki (<c>docs/mechanics/wiki.md</c>, section 4): its headquarters, record, wars and make-up in the
/// infobox; a raider's convoy ships apart from the warships it sank; a wing's battles by kind, bases and what it sank; a
/// division's theatres, names, commanders, brigades, the provinces it took and the pocket it was lost in; a fleet's home
/// ports and the unit it was merged into; a headquarters' battles under its command and its theatre - and the units the
/// AI makes holding nothing, and a convoy's ships, kept out of every list.
/// </summary>
public class WikiUnitPageTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CCountryTag Fra = new("FRA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"ENG" => "United Kingdom",
		"FRA" => "France",
		"GER_ADJ" => "German",
		"ENG_ADJ" => "British",
		"FRA_ADJ" => "French",
		"BATTLE_OF" => "Battle of",
		"cas" => "Close Air Support",
		"interceptor" => "Interceptor",
		"convoy_raider" => "Convoy Raider",
		"destroyer" => "Destroyer",
		"armor_brigade" => "Armor",
		"infantry_brigade" => "Infantry",
		"Iron_Cross" => "Iron Cross",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Info(CWikiPage page, string label) => Says(page.Infobox.Single(row => row.Label == label).Value!);

	private static IEnumerable<string> Texts(CWikiPage page) => page.Sections.SelectMany(s => s.Blocks)
		.Where(b => b.Paragraph is not null).Select(b => Says(b.Paragraph!));

	private static CWikiTable Table(CWikiPage page, string heading) => page.Sections.Concat(page.Statistics).Single(s => s.Heading == heading).Blocks.First(b => b.Table is not null).Table!;

	private static List<string> Column(CWikiTable table, int column) => table.Rows.Where(r => !r.Total).Select(r => Says(r.Cells[column])).ToList();

	/// <summary>An hour of 1940, a day of the year from 1 January - the game's year of 365 days, no 29 February.</summary>
	private static long Day(int day, int hour = 0) => ((long)new CDate(1940, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// Germany against France and the United Kingdom from 1 January 1940, read on 1 January 1941. Germany's high command
	/// (1) over a corps (2) over the 1. Panzer-Division (3), made under it, renamed on day 60, led by Guderian and from day
	/// 100 by Rommel, a third brigade made in it on day 10; it wins two battles at Haguenau and Strasbourg - its fire's
	/// figures rounding a battle at a time - taking both, and stands in the high command's theatre on the front against
	/// France. A raider (4) sails from Wilhelmshaven and Brest with the Thor, and the Komet moved in from the Kriegsmarine
	/// (5) on day 20; it raids British convoys - twice struck, once beaten off - sinking a convoy's destroyer made for the
	/// raid and, with the Komet, a British destroyer out of any battle. A wing (6) flies from Berlin and Wilhelmshaven - an
	/// attack on shipping sinking HMS Exmouth and an air battle - a close air support group made in it on day 30 standing
	/// first in it now. The AI's fleet (7), made and gone in an hour holding nothing; a division detached on day 5 (8); a
	/// fleet merged into the Kriegsmarine (9); a division lost in the Haguenau pocket (11); one moved in and out of the
	/// high command each day for ten days and then for good (12), another three days under it (13); and the headquarters'
	/// own brigade, losing men to attrition alone.
	/// </summary>
	private static (CGameState State, CWiki Wiki, CWikiRecord Record) Game()
	{
		var state = new CGameState(new CDate(1940, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Wilhelmshaven", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Brest", isSea: false) { Owner = Fra, Controller = Ger },
				new CProvince(3, "North Atlantic", isSea: true),
				new CProvince(4, "Dogger Bank", isSea: true),
				new CProvince(5, "Haguenau", isSea: false) { Owner = Fra, Controller = Ger },
				new CProvince(6, "Strasbourg", isSea: false) { Owner = Fra, Controller = Ger },
				new CProvince(7, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 7 },
				new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "" },
				new CCountry { Tag = Fra, Name = "France", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Westfeldzug");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Fra);
		war.Defenders.Add(Eng);
		state.Wars.Add(war);
		foreach ((int id, string name) in new[] { (300, "Guderian"), (301, "Rommel") })
		{
			state.Leaders[id] = new CLeader(id) { Country = Ger, Rank = 2, Type = ELeaderType.Land, Name = name, Skill = 3 };
		}
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), eng = Of("ENG"), fra = Of("FRA");
		void Unit(long hour, int id, int owner, EUnitKind kind, int province, string type, string name, int parent) =>
			Row("unit_created", hour, id, owner, (int)kind, province, Of(type), Of(name), parent);
		void Brigade(long hour, int id, int unit, int owner, string type, string name) => Row("brigade_created", hour, id, unit, owner, Of(type), Of(name));

		// In service at the start.
		Unit(Day(0), 1, ger, EUnitKind.Theatre, 7, "hq_brigade", "OKH", 0);
		Brigade(Day(0), 10, 1, ger, "hq_brigade", "Stab OKH");
		Unit(Day(0), 2, ger, EUnitKind.Corps, 7, "hq_brigade", "XIX. Armeekorps", 1);
		Brigade(Day(0), 20, 2, ger, "hq_brigade", "Stab XIX");
		Unit(Day(0), 3, ger, EUnitKind.Division, 7, "armor_brigade", "1. leichte Division", 2);
		Brigade(Day(0), 30, 3, ger, "armor_brigade", "Panzer-Regiment 1");
		Brigade(Day(0), 31, 3, ger, "infantry_brigade", "Schützen-Regiment 1");
		Row("unit_leader", Day(0), 3, 0, 300);
		Unit(Day(0), 4, ger, EUnitKind.Navy, 1, "convoy_raider", "Thor (HSK-4)", 1);
		Brigade(Day(0), 40, 4, ger, "convoy_raider", "'Thor' HSK-4");
		Unit(Day(0), 5, ger, EUnitKind.Navy, 1, "destroyer", "Kriegsmarine", 1);
		Brigade(Day(0), 41, 5, ger, "convoy_raider", "'Komet' HSK-7");
		Brigade(Day(0), 50, 5, ger, "destroyer", "Z1 Leberecht Maass");
		Unit(Day(0), 6, ger, EUnitKind.Air, 7, "interceptor", "9th CAS Air wing", 1);
		Brigade(Day(0), 60, 6, ger, "interceptor", "I./JG 1");
		Unit(Day(0), 8, ger, EUnitKind.Division, 7, "infantry_brigade", "Grenzwacht", 2);
		Brigade(Day(0), 80, 8, ger, "infantry_brigade", "Grenzwacht-Regiment");
		Unit(Day(0), 9, ger, EUnitKind.Navy, 1, "destroyer", "Schlachtflotte", 1);
		Brigade(Day(0), 90, 9, ger, "destroyer", "Z2 Georg Thiele");
		Unit(Day(0), 11, ger, EUnitKind.Division, 5, "infantry_brigade", "7. Infanterie-Division", 2);
		Brigade(Day(0), 110, 11, ger, "infantry_brigade", "IR 19");
		Unit(Day(0), 12, ger, EUnitKind.Division, 7, "infantry_brigade", "Wachtruppe", 0);
		Brigade(Day(0), 120, 12, ger, "infantry_brigade", "Wachregiment");
		Unit(Day(0), 13, ger, EUnitKind.Division, 7, "infantry_brigade", "Lehr-Brigade", 0);
		Brigade(Day(0), 130, 13, ger, "infantry_brigade", "Lehr-Regiment");
		Unit(Day(0), 20, fra, EUnitKind.Division, 5, "infantry_brigade", "1re Division", 0);
		Brigade(Day(0), 200, 20, fra, "infantry_brigade", "1er RI");
		Unit(Day(0), 21, eng, EUnitKind.Navy, 3, "destroyer", "Home Fleet", 0);
		Brigade(Day(0), 210, 21, eng, "destroyer", "HMS Exmouth");
		Brigade(Day(0), 211, 21, eng, "destroyer", "HMS Esk");
		Unit(Day(0), 22, eng, EUnitKind.Air, 5, "interceptor", "No. 11 Group", 0);
		Brigade(Day(0), 220, 22, eng, "interceptor", "No. 54 Squadron");

		// The AI's fleet of nothing, made and gone in an hour.
		Unit(Day(1, 5), 7, ger, EUnitKind.Navy, 1, "Navy", "", 1);
		Row("unit_removed", Day(1, 5), 7, ger, 1, (int)EUnitRemoval.Disbanded, 0);
		// The Grenzwacht detached.
		Row("unit_parent", Day(5), 8, 2, 0);
		// The Wachtruppe in and out of the high command each day for ten days, then in for good from day 20.
		for (int d = 2; d < 12; d += 2)
		{
			Row("unit_parent", Day(d), 12, 0, 1);
			Row("unit_parent", Day(d + 1), 12, 1, 0);
		}
		Row("unit_parent", Day(14), 12, 0, 1);
		Row("unit_parent", Day(40), 13, 0, 1);
		Row("unit_parent", Day(43), 13, 1, 0);
		// A third brigade made in the division on day 10; the Komet into the Thor's fleet on day 20.
		Brigade(Day(10), 32, 3, ger, "infantry_brigade", "Kradschützen-Bataillon 1");
		Row("brigade_moved", Day(20), 41, 5, 4);
		// A close air support group made in the wing on day 30.
		Brigade(Day(30), 61, 6, ger, "cas", "I./StG 2");

		// The raider's road: Wilhelmshaven ten days, the North Atlantic, Brest a month, the Dogger Bank.
		Row("unit_moved", Day(10), 4, 3);
		Row("unit_moved", Day(12), 4, 2);
		Row("unit_moved", Day(60), 4, 4);
		// The wing: Berlin, a flight over the North Atlantic of hours, Berlin again, Wilhelmshaven ten days, Berlin.
		Row("unit_moved", Day(2), 6, 3);
		Row("unit_moved", Day(2, 4), 6, 7);
		Row("unit_moved", Day(5), 6, 1);
		Row("unit_moved", Day(15), 6, 7);

		// Its raids on British convoys: struck twice, beaten off once; the convoy's destroyer, made for the raid, sunk.
		Row("convoy_raid", Day(25), 4, ger, eng, 3, 1, 2, 4, 3, 10, 7, 0, 0, 1);
		Row("ship_sunk", Day(25), 9001, eng, Of("destroyer_ai"), 40, 0);
		Row("convoy_raid", Day(70), 4, ger, eng, 3, 1, 2, 2, 2, 5, 4, 0, 0, 1);
		Row("convoy_raid", Day(80), 4, ger, eng, 3, 1, 2, 6, 6, 8, 8, 0, 1, 1);
		// The Komet sinks HMS Esk out of any battle.
		Row("ship_sunk", Day(90), 211, eng, Of("destroyer"), 41, 0);

		// The division's battles: Haguenau on day 100 and Strasbourg on day 110, each won, each its fire's 155.5 men.
		foreach ((int number, int province, long from, long to) in new[] { (101, 5, Day(100), Day(102)), (102, 6, Day(110), Day(112)) })
		{
			Row("battle_started", from, number, (int)ECombatKind.Land, province, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 100, 100);
			Row("battle_country", to, number, ger, 1);
			Row("battle_country", to, number, fra, 2);
			Row("battle_unit", to, number, 3, ger, 1, 300, 1_555_000, 0, 30_000_000, 0, 500);
			Row("battle_unit", to, number, 20, fra, 2, 0, 500_000, 0, 0, 0, 1_555);
			Row("battle_ended", to, number, (int)ECombatKind.Land, province, 0, 0, 1, 0, 0, 1, 0, 0, 0);
			// The division moves in as the province passes to Germany.
			Row("province_controller", to + 30, province, fra, ger);
			Row("unit_moved", to + 30, 3, province);
		}
		// The wing's attack on shipping, sinking HMS Exmouth, and an air battle; the enemy's wing losing five points.
		Row("battle_started", Day(120), 201, (int)ECombatKind.NavalBombing, 3, 1_000, 3_000, 0, 0, 0, 0, 0, 0, 100, 100);
		Row("battle_country", Day(121), 201, ger, 1);
		Row("battle_country", Day(121), 201, eng, 2);
		Row("battle_unit", Day(121), 201, 6, ger, 1, 0, 0, 0, 0, 0, 200);
		Row("battle_unit", Day(121), 201, 21, eng, 2, 0, 0, 0, 0, 0, 1_000);
		Row("ship_sunk", Day(121), 210, eng, Of("destroyer"), 60, 201);
		Row("battle_ended", Day(121), 201, (int)ECombatKind.NavalBombing, 3, 0, 0, 0, 0, 0, 1, 0, 0, 0);
		Row("battle_started", Day(130), 202, (int)ECombatKind.Air, 7, 1_000, 3_000, 0, 0, 0, 0, 0, 0, 100, 100);
		Row("battle_country", Day(131), 202, eng, 1);
		Row("battle_country", Day(131), 202, ger, 2);
		Row("battle_unit", Day(131), 202, 6, ger, 2, 0, 0, 0, 0, 0, 1_000);
		Row("battle_unit", Day(131), 202, 22, eng, 1, 0, 0, 0, 0, 0, 5_000);
		Row("battle_ended", Day(131), 202, (int)ECombatKind.Air, 7, 0, 0, 2, 0, 0, 1, 0, 0, 0);

		// Renamed on day 60; Rommel from day 100.
		Row("unit_renamed", Day(60), 3, Of("1. Panzer-Division"));
		Row("unit_leader", Day(100), 3, 300, 301);

		// The Schlachtflotte merged into the Kriegsmarine at Wilhelmshaven, its destroyer moved in the hour it went.
		Row("brigade_moved", Day(50), 90, 9, 5);
		Row("unit_removed", Day(50), 9, ger, 1, (int)EUnitRemoval.Merged, 0);
		// The 7. Infanterie-Division lost in the Haguenau pocket.
		Row("pocket_started", Day(140), 1, ger, fra, 1, 5, 1, 1, 10_000, 0, (int)Day(133));
		Row("pocket_unit", Day(141), 1, 11, ger, (int)EUnitRemoval.NoRetreat, (int)Day(141));
		Row("unit_removed", Day(141), 11, ger, 5, (int)EUnitRemoval.NoRetreat, 0);

		// The first of two months: the division in the high command's theatre, on its front against France, and the theatre.
		foreach ((long hour, int provinces) in new[] { (Day(152), 40), (Day(182), 30) })
		{
			Row("unit_month", hour, 3, ger, 120_000, 5, 100, 0);
			Row("theatre_month", hour, ger, 100, provinces, 1, 7, 1);
			Row("front_month", hour, ger, 100, 0, fra, 1, 5);
		}
		// The high command's own brigade, losing men to attrition alone.
		Row("losses", Day(152), 1, ger, (int)ELossCause.Attrition, 3_000);

		// Now: the wing holds its close air support group first.
		var cas = new CSubUnitType("cas", EUnitBranch.Air);
		var interceptor = new CSubUnitType("interceptor", EUnitBranch.Air);
		var wing = new CUnit(EUnitKind.Air, Ger) { Id = 6, Location = 7, Name = "9th CAS Air wing" };
		wing.SubUnits.Add(new CSubUnit(cas) { Id = 61, Unit = wing });
		wing.SubUnits.Add(new CSubUnit(interceptor) { Id = 60, Unit = wing });
		state.Country(Ger)!.Units.Add(wing);
		var raiderType = new CSubUnitType("convoy_raider", EUnitBranch.Naval);
		var raider = new CUnit(EUnitKind.Navy, Ger) { Id = 4, Location = 4, Name = "Thor (HSK-4)" };
		raider.SubUnits.Add(new CSubUnit(raiderType) { Id = 40, Unit = raider });
		raider.SubUnits.Add(new CSubUnit(raiderType) { Id = 41, Unit = raider });
		state.Country(Ger)!.Units.Add(raider);
		state.SetClock(Day(366));
		var wiki = new CWiki(Localise);
		return (state, wiki, new CWikiRecord(state, new CWikiWords(Localise)));
	}

	private static CWikiPage Unit(CGameState state, CWiki wiki, int id) => wiki.Page(state, new CWikiAddress(EWikiKind.Unit, id.ToString()))!;

	[Fact]
	public void Part_of_is_the_headquarters_a_unit_was_made_under_and_none_once_detached()
	{
		(CGameState state, CWiki wiki, _) = Game();
		Assert.Equal("XIX. Armeekorps", Info(Unit(state, wiki, 3), "Part of"));
		Assert.DoesNotContain(Unit(state, wiki, 8).Infobox, row => row.Label == "Part of");
	}

	[Fact]
	public void A_headquarters_that_never_fought_lost_its_men_to_attrition_not_another_and_its_theatre_is_told()
	{
		(CGameState state, CWiki wiki, _) = Game();
		CWikiPage okh = Unit(state, wiki, 1);
		Assert.Contains("Attrition cost it 300 men.", Says(okh.Lead));
		Assert.DoesNotContain("another", Says(okh.Lead));
		// Its theatre: 30 provinces at the last count, 40 at its largest, its front facing France.
		Assert.Contains(Texts(okh), t => t.StartsWith("Its theatre held 30 provinces, around Berlin, at the last count, in July 1940; at its largest, in June 1940, 40. Its fronts then faced France.", StringComparison.Ordinal));
		Assert.Contains(okh.Statistics, s => s.Heading == "Its theatre");
	}

	[Fact]
	public void A_headquarters_tells_the_battles_of_the_divisions_under_it_at_any_depth()
	{
		(CGameState state, CWiki wiki, CWikiRecord record) = Game();
		// The division's two battle rows are under the corps and the high command both.
		Assert.Equal(2, record.CommandRows(1).Count);
		Assert.Equal(2, record.CommandRows(2).Count);
		Assert.Equal(12_000L, record.CommandStrength(1).Values.First() / 10);
		CWikiPage okh = Unit(state, wiki, 1);
		// The exact figures added and rounded once (2026-12-04): 155.5 men a battle, 311 in all.
		Assert.Contains("Under its command one division fought two battles on land, losing 100 men and costing the enemy 311 men.", Texts(okh));
		Assert.Equal(new[] { "Battle of Haguenau", "Battle of Strasbourg" }, Column(Table(okh, "Under its command"), 0).OrderBy(x => x));
		Assert.Contains(okh.Statistics, s => s.Heading == "Men under its command");
	}

	[Fact]
	public void The_subordinate_table_joins_returns_within_a_week_and_leaves_out_short_stays_and_units_of_nothing()
	{
		(CGameState state, CWiki wiki, CWikiRecord record) = Game();
		Assert.False(record.HeldAny(7));
		var stays = CWikiUnitPage.Subordinates(record, 1);
		// Wachtruppe: in and out each day from day 2, in for good from day 14 - one stay; the Lehr-Brigade's three days none.
		Assert.Contains(stays, s => s.Unit == 12 && s.From == Day(2) && s.To < 0);
		Assert.DoesNotContain(stays, s => s.Unit is 7 or 13);
		Assert.Single(stays, s => s.Unit == 12);
	}

	[Fact]
	public void A_divisions_page_tells_its_names_commanders_brigades_theatres_and_the_provinces_it_took()
	{
		(CGameState state, CWiki wiki, _) = Game();
		CWikiPage page = Unit(state, wiki, 3);
		string history = string.Join("\n", Texts(page));
		Assert.Contains("It was led by Guderian until 11 April 1940, then by Rommel. ", history);
		Assert.Contains("It was formerly the 1. leichte Division (until 2 March 1940). ", history);
		// Made with two brigades, a third made in it after: what it held over its service, and a table.
		Assert.Contains("and over its service held", history);
		Assert.Equal(new[] { "Panzer-Regiment 1", "Schützen-Regiment 1", "Kradschützen-Bataillon 1" }, Column(Table(page, "Brigades"), 0));
		Assert.Contains("It has taken two provinces from France, the first Haguenau on 14 April 1940 and the latest Strasbourg on 24 April 1940.", history);
		Assert.Equal("2", Info(page, "Provinces taken"));
		CWikiTable theatres = Table(page, "Theatres and fronts");
		Assert.Equal(new[] { "OKH" }, Column(theatres, 0));
		Assert.Equal(new[] { "France" }, Column(theatres, 1));
		Assert.Equal("two battles: 2 won, 0 lost", Info(page, "Record"));
		Assert.Single(page.Infobox, row => row.Label == "Wars");
		Assert.Contains("Its fire took 60 points of organisation off the units it fought.", Says(page.Lead));
	}

	[Fact]
	public void The_order_of_merit_totals_a_units_battles_as_its_page_does()
	{
		(CGameState state, CWiki wiki, CWikiRecord record) = Game();
		// 155.5 men a battle: 155 and 155 in its battles' rows, but 311 in all, the exact figures added and rounded once
		// (2026-12-04) - in the order of merit as on its page.
		CWikiPage page = Unit(state, wiki, 3);
		Assert.StartsWith("311 men", Info(page, "Inflicted"));
		var merit = new CWikiCategories(record).Ranked("order-of-merit");
		Assert.Equal(311, merit.Single(m => m.Member.Id == "3").Figure);
	}

	[Fact]
	public void A_raiders_convoy_ships_are_its_raids_and_not_warships_sunk()
	{
		(CGameState state, CWiki wiki, CWikiRecord record) = Game();
		CWikiPage page = Unit(state, wiki, 4);
		Assert.Equal("Fleet (Convoy Raider ×2)", Info(page, "Type"));
		Assert.Equal("5", Info(page, "Convoy ships sunk"));
		Assert.Equal("1", Info(page, "Ships sunk"));
		// It fought no battle: what it sank is told on its own.
		Assert.Contains("It sank one ship, HMS Esk, on 1 April 1940. ", Says(page.Lead));
		Assert.Contains("As a raider it has struck at convoys twice, sinking five convoy ships: one escort and four transports. Convoys' escorts have beaten it off once.", Says(page.Lead));
		CWikiTable raids = Table(page, "Convoy raiding");
		Assert.Equal(new[] { "United Kingdom" }, Column(raids, 0));
		Assert.Equal(new[] { "Convoys of", "Raids", "Escorts sunk", "Transports sunk", "Beaten off" }, raids.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "2", "1", "4", "1" }, raids.Rows[0].Cells.Skip(1).Select(Says));
		// HMS Esk, sunk by the Komet out of any battle while it sailed with the Thor; the convoy's destroyer is no ship sunk.
		CWikiTable sunk = Table(page, "Ships sunk");
		Assert.Equal(new[] { "HMS Esk" }, Column(sunk, 0));
		Assert.Equal(new[] { "'Komet' HSK-7" }, Column(sunk, 5));
		Assert.Contains(page.Statistics, s => s.Heading == "Convoy ships sunk");
		// Its ports: Brest, then Wilhelmshaven.
		Assert.Contains(Texts(page), t => t.Contains("Its home ports were Brest and Wilhelmshaven.", StringComparison.Ordinal));
		// The convoy's destroyer: no page, in no category; the record knows it a convoy's.
		Assert.True(record.IsConvoyShip(9001));
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Ship, "9001")));
		Assert.DoesNotContain(new CWikiCategories(record).Members("sunk-1940", CWikiAccess.Open(record.State, record)), m => m.Id == "9001");
		Assert.Contains(new CWikiCategories(record).Members("sunk-1940", CWikiAccess.Open(record.State, record)), m => m.Id == "211");
		// The raiders' list says convoy ships.
		Assert.Equal("List of raiders by convoy ships sunk", new CWikiCategories(record).ListTitle("raiders-by-ships-sunk"));
		Assert.Equal("Convoy ships sunk", new CWikiCategories(record).ListFigure("raiders-by-ships-sunk"));
	}

	[Fact]
	public void A_wings_page_tells_its_battles_by_kind_what_it_sank_and_its_bases()
	{
		(CGameState state, CWiki wiki, _) = Game();
		CWikiPage page = Unit(state, wiki, 6);
		// Its counter and make-up are what it holds now, the close air support group first.
		Assert.Equal("GFX_counter_cas", page.Picture);
		Assert.Equal("Air wing (Close Air Support, Interceptor)", Info(page, "Type"));
		Assert.Contains("It flew in two battles: one air battle and one attack on shipping. ", Says(page.Lead));
		Assert.Contains("It sank one ship, HMS Exmouth, on 2 May 1940. ", Says(page.Lead));
		Assert.Equal("1", Info(page, "Ships sunk"));
		// The ship's page names the group that sank it and its wing, the wing a link: a group has no page.
		CWikiPage exmouth = wiki.Page(state, new CWikiAddress(EWikiKind.Ship, "210"))!;
		Assert.Contains("by I./JG 1 of the 9th CAS Air wing.", Says(exmouth.Lead));
		Assert.Equal(new CWikiAddress(EWikiKind.Unit, "6"), exmouth.Lead.Single(r => r.Text == "9th CAS Air wing").Link);
		// A wing named as its group is: the wing alone, not "I./JG 1 of the I./JG 1".
		CPlaythrough playthrough = state.Playthrough;
		playthrough.TableNamed("unit_renamed")!.Add(Day(200), 6, playthrough.Texts.Of("I./JG 1"));
		var renamed = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("the I./JG 1", Says(CWikiShipPage.Firer(renamed, 60, Day(121))));
		Assert.Equal(new CWikiAddress(EWikiKind.Unit, "6"), CWikiShipPage.Firer(renamed, 60, Day(121))[^1].Link);
		Assert.Equal(new[] { "Berlin", "Wilhelmshaven" }, Column(Table(page, "Bases"), 0));
		// No column of what the whole other side lost: not this wing's figure.
		Assert.DoesNotContain(Table(page, "Battles").Columns, c => c.Header == "Enemy losses");
		// A wing's losses on its attacks are not air attacks on it.
		Assert.Equal("on its air attacks", new CWikiRecord(state, new CWikiWords(Localise)).UnitCausePhrase(ELossCause.Bombing, EUnitKind.Air));
		Assert.Equal("to air attack", new CWikiRecord(state, new CWikiWords(Localise)).UnitCausePhrase(ELossCause.Bombing, EUnitKind.Division));
	}

	[Fact]
	public void A_merged_unit_names_the_unit_it_went_into_and_a_unit_lost_in_a_pocket_names_the_pocket()
	{
		(CGameState state, CWiki wiki, _) = Game();
		CWikiPage merged = Unit(state, wiki, 9);
		Assert.Contains("It was merged into the Kriegsmarine at Wilhelmshaven on 20 February 1940.", Says(merged.Lead));
		Assert.Equal("Merged into the Kriegsmarine, 20 February 1940", Info(merged, "Fate"));
		CWikiPage lost = Unit(state, wiki, 11);
		Assert.Contains("It was destroyed with no way to retreat in the Haguenau pocket on 22 May 1940.", Says(lost.Lead));
	}

	[Fact]
	public void The_ai_units_of_nothing_are_in_no_category()
	{
		(_, _, CWikiRecord record) = Game();
		var fleets = new CWikiCategories(record).Members("fleets-GER", CWikiAccess.Open(record.State, record));
		Assert.DoesNotContain(fleets, m => m.Id == "7");
		Assert.Contains(fleets, m => m.Id == "4");
	}

	[Fact]
	public void A_trait_the_localisation_lacks_is_named_by_its_key_as_the_game_shows_it()
	{
		var w = new CWikiWords(Localise);
		Assert.Equal("GER_tag", w.TraitName("GER_tag"));
		Assert.Equal("Iron Cross", w.TraitName("Iron_Cross"));
		Assert.Equal("Desert_fox", w.TraitName("Desert_fox"));
	}

	[Fact]
	public void Made_up_of_is_what_a_unit_was_made_with_and_what_it_held_once_that_changed()
	{
		(CGameState state, CWiki wiki, _) = Game();
		// The Grenzwacht, never changed: made up of its brigade, named in the sentence by its own name and its type's.
		Assert.Contains(Texts(Unit(state, wiki, 8)), t => t.Contains("made up of one brigade, Grenzwacht-Regiment (Infantry).", StringComparison.Ordinal));
		// The 1. leichte Division's, one more moved in later: a list, each by its own name and its type's, in the order it came.
		CWikiSection history = Unit(state, wiki, 3).Sections.Single(s => s.Heading == "History");
		Assert.EndsWith("and over its service held three brigades:", Says(history.Blocks[0].Paragraph!));
		Assert.Equal(new[] { "Panzer-Regiment 1 (Armor)", "Schützen-Regiment 1 (Infantry)" }, history.Blocks[1].List!.Items.Take(2).Select(Says));
		// The wing, a group made in it on day 30: what it held over its service.
		Assert.Contains(Texts(Unit(state, wiki, 6)), t => t.Contains("and over its service held", StringComparison.Ordinal));
	}
}

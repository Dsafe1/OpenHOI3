using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A war's battles at sea in campaigns (<c>docs/mechanics/wiki.md</c>, section 2, <i>Campaigns at sea</i>): one beside an
/// island's campaign of ten battles joins it, one beside a front with no landing does not, a landing on another country's
/// land changes nothing and one on the campaign's own land makes it amphibious from its hour; the rest chain into
/// campaigns at sea by reach and time, a year at most; convoy raids are counted and never group; their names by the sea
/// region, the coast or the zone, two alike told apart by years and zone; their result by the warships sunk; one listed by
/// the quarter rule has three battles; no campaign on land changes for them; and all of it the same on the record cut at
/// any hour.
/// </summary>
public class WikiSeaCampaignTests
{
	private static string Localise(string key) => key switch
	{
		"GRE" => "Greece", "ITA" => "Italy", "ENG" => "United Kingdom", "FRA" => "France",
		"GRE_ADJ" => "Greek", "ITA_ADJ" => "Italian", "ENG_ADJ" => "British", "FRA_ADJ" => "French",
		"aegean_sea" => "Aegean Sea", "axis" => "Axis",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>An hour of a day counted from 1 January 1939, noon by default.</summary>
	private static long Day(int day, int hour = 12) => ((long)new CDate(1939, 1, 1).DayNumber + day) * CGameState.HoursPerDay + hour;

	/// <summary>
	/// A world on a map 1,000 pixels wide, four kilometres a pixel. Greece's island, 1 to 10, ten pixels apart from x 100 at
	/// y 100; Italy's mainland, 20 to 69, from x 400 at y 500, a piece of land with France's 70 beside 20; London, 71. The
	/// sea: the Northern Gulf (100) touching the island; the Open Deep (102) and the Southern Gulf (104) south of it, no coast
	/// of theirs - the three the region Aegean Sea; the Gulf of Taranto (101) touching 20 to 24, the Gulf of Venice (106)
	/// touching 60 to 64, 1,600 km apart; the Far Sea (103), far from all. Wars from 1 January 1939: Italy on Greece (1), the
	/// United Kingdom on Italy (2), Italy on the United Kingdom (3), Greece on France (4).
	/// </summary>
	private sealed class CWorld
	{
		public CGameState State { get; }
		private readonly List<(long Hour, int Order, string Table, int[] Figures)> _rows = new();
		private int _next = 1;
		private int _order;

		public CWorld()
		{
			var provinces = Enumerable.Range(0, 110).Select(id => new CProvince(id, "", isSea: false)).ToList();
			var neighbours = new Dictionary<int, List<int>>();
			void Touch(int a, int b)
			{
				(neighbours.TryGetValue(a, out var x) ? x : neighbours[a] = new List<int>()).Add(b);
				(neighbours.TryGetValue(b, out var y) ? y : neighbours[b] = new List<int>()).Add(a);
			}
			void Land(int id, string name, string owner, int x, int y)
			{
				var p = new CProvince(id, name, isSea: false) { Owner = new CCountryTag(owner), Controller = new CCountryTag(owner), CentreX = x, CentreY = y, Continent = "europe" };
				p.Cores.Add(new CCountryTag(owner));
				provinces[id] = p;
			}
			void Sea(int id, string name, int x, int y) => provinces[id] = new CProvince(id, name, isSea: true) { CentreX = x, CentreY = y };
			for (int id = 1; id <= 10; id++)
			{
				Land(id, id == 1 ? "Iraklio" : $"Island{id}", "GRE", 100 + 10 * (id - 1), 100);
				if (id > 1)
				{
					Touch(id - 1, id);
				}
			}
			for (int id = 20; id <= 69; id++)
			{
				Land(id, id == 20 ? "Roma" : $"Italy{id}", "ITA", 400 + 10 * (id - 20), 500);
				if (id > 20)
				{
					Touch(id - 1, id);
				}
			}
			Land(70, "Nice", "FRA", 380, 500);
			Touch(70, 20);
			Land(71, "London", "ENG", 50, 50);
			Sea(100, "Northern Gulf", 120, 130);
			Sea(102, "Open Deep", 120, 300);
			Sea(104, "Southern Gulf", 200, 300);
			Sea(101, "Gulf of Taranto", 420, 530);
			Sea(106, "Gulf of Venice", 820, 530);
			Sea(103, "Far Sea", 700, 900);
			for (int id = 1; id <= 10; id++)
			{
				Touch(100, id);
			}
			for (int i = 0; i < 5; i++)
			{
				Touch(101, 20 + i);
				Touch(106, 60 + i);
			}
			foreach ((int id, List<int> list) in neighbours)
			{
				provinces[id].Neighbours = list.Distinct().OrderBy(n => n).ToList();
			}
			foreach (int zone in new[] { 100, 102, 104 })
			{
				provinces[zone].Regions.Add(0);
			}
			var countries = new[] { ("GRE", 1), ("ITA", 20), ("FRA", 70), ("ENG", 71) }
				.Select(c => new CCountry { Tag = new CCountryTag(c.Item1), Name = Localise(c.Item1), DefinitionFile = "", Capital = c.Item2 }).ToArray();
			State = new CGameState(new CDate(1939, 1, 1), provinces, countries)
			{
				MapWidth = 1000,
				Regions = new[] { new CRegion("aegean_sea", new List<int> { 100, 102, 104 }, false) },
			};
			State.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
			foreach ((string attacker, string defender) in new[] { ("ITA", "GRE"), ("ENG", "ITA"), ("ITA", "ENG"), ("GRE", "FRA") })
			{
				var war = new CWar($"{attacker} on {defender}");
				war.Attackers.Add(new CCountryTag(attacker));
				war.Defenders.Add(new CCountryTag(defender));
				State.Wars.Add(war);
			}
			State.Playthrough.Start(State);
			for (int war = 1; war <= State.Wars.Count; war++)
			{
				string attacker = State.Wars[war - 1].Attackers[0].Value, defender = State.Wars[war - 1].Defenders[0].Value;
				Row("war_started", Day(0, 0), war, Of(attacker), Of(defender));
				Row("war_side", Day(0, 0), war, Of(attacker), 1, 1, 0, 0);
				Row("war_side", Day(0, 0), war, Of(defender), 0, 1, 0, 0);
			}
		}

		public int Of(string text) => State.Playthrough.Texts.Of(text);

		public void Row(string table, long hour, params int[] figures) => _rows.Add((hour, _order++, table, figures));

		/// <summary>A battle of one engagement of a kind at a province, begun on a day at noon and lasting a day; its number.</summary>
		public int Battle(ECombatKind kind, int war, int province, int day, string attacker, string defender, int winner = 2)
		{
			int number = _next++;
			Row("battle_started", Day(day), number, (int)kind, province, 10_000, 8_000, 0, 0, 0, 0, 0, 0, 0, 0);
			Row("battle_country", Day(day + 1), number, Of(attacker), 1);
			Row("battle_country", Day(day + 1), number, Of(defender), 2);
			Row("battle_ended", Day(day + 1), number, (int)kind, province, 0, 0, winner, 0, 0, war, 0, 0, 0);
			return number;
		}

		public int Land(int war, int province, int day, string attacker, string defender) => Battle(ECombatKind.Land, war, province, day, attacker, defender);

		public int Naval(int war, int zone, int day, string attacker, string defender, int winner = 1) => Battle(ECombatKind.Naval, war, zone, day, attacker, defender, winner);

		/// <summary>A warship of a country sunk in a battle.</summary>
		public void Sunk(int battle, string owner, int day) => Row("ship_sunk", Day(day + 1), 1_000 + _order, Of(owner), Of("destroyer"), 0, battle);

		/// <summary>A unit landed on a province, from the sea onto an enemy's ground.</summary>
		public void Landing(int province, int day) => Row("unit_carried", Day(day), 5_000 + _order, 6_000, 0, province, 1);

		/// <summary>A convoy of a country raided in a zone, losing so many escorts and transports.</summary>
		public void Raid(int war, int zone, int day, string raider, string convoy, int escorts, int transports) =>
			Row("convoy_raid", Day(day), 7_000 + _order, Of(raider), Of(convoy), zone, 0, 0, 4, 4 - escorts, 10, 10 - transports, 0, 0, war);

		/// <summary>The rows written in the order of their hours, and the game read on a day.</summary>
		public CGameState Read(int day)
		{
			foreach (var row in _rows.OrderBy(r => r.Hour).ThenBy(r => r.Order))
			{
				State.Playthrough.TableNamed(row.Table)!.Add(row.Hour, row.Figures);
			}
			_rows.Clear();
			State.SetClock(Day(day, 0));
			return State;
		}
	}

	/// <summary>The battles of the world's scenario, by name.</summary>
	private sealed class CScenario
	{
		public int Island, S1, S2, S3, S4, S5, Front, N0, N1, N2, N3, M1, M2, M3, Far, Late, Pair1, Pair2, Joined, Far2, Far3;
	}

	/// <summary>
	/// The scenario, its battles on land first so that their numbers are the same with or without the sea's. War 1: ten
	/// battles over Greece's island (days 1 to 10); at sea, the Northern Gulf on day 5 - five battles on land by then - the
	/// Open Deep on day 6 and the Southern Gulf on day 7, then the Northern Gulf again on day 15; a raid in the Southern Gulf
	/// on day 8 and one in the Far Sea, one in the Open Deep on day 90, and a battle there on day 100. War 2: ten battles on
	/// Italy's mainland (days 1 to 10); the Gulf of Taranto on days 11, 20 and 29, the Gulf of Venice on days 12, 21 and 30;
	/// a landing on France's Nice on day 14, on Italy's own land on day 35, and the Gulf of Taranto again on day 40. War 3:
	/// the Far Sea every thirty days from day 100 to day 490. War 4: the Gulf of Taranto on days 50 and 60. With
	/// <paramref name="sunkBeside"/>, a Greek warship sunk in the Northern Gulf on day 15, the island campaign's battle at sea.
	/// With <paramref name="twoWars"/>, war 4 in the Far Sea too, last: on day 103 - an engagement of war 3's battle of day
	/// 100, fought within the week - and on days 120 and 140, a French warship sunk in each of the last two and one in war
	/// 3's engagement of day 100.
	/// </summary>
	private static (CGameState State, CScenario Battles) Scenario(bool sea = true, bool sunkBeside = false, bool twoWars = false)
	{
		var world = new CWorld();
		var b = new CScenario();
		for (int day = 1; day <= 10; day++)
		{
			int island = world.Land(1, day, day, "ITA", "GRE");
			b.Island = day == 1 ? island : b.Island;
			int front = world.Land(2, 19 + day, day, "ENG", "ITA");
			b.Front = day == 1 ? front : b.Front;
		}
		if (sea)
		{
			b.S1 = world.Naval(1, 100, 5, "ITA", "GRE");
			b.S2 = world.Naval(1, 102, 6, "ITA", "GRE");
			b.S3 = world.Naval(1, 104, 7, "ITA", "GRE");
			b.S4 = world.Naval(1, 100, 15, "ITA", "GRE");
			if (sunkBeside)
			{
				world.Sunk(b.S4, "GRE", 15);
			}
			b.S5 = world.Naval(1, 102, 100, "ITA", "GRE");
			world.Sunk(b.S2, "GRE", 6);
			world.Sunk(b.S2, "GRE", 6);
			world.Sunk(b.S3, "GRE", 7);
			world.Raid(1, 104, 8, "ITA", "GRE", 1, 2);
			world.Raid(1, 103, 8, "ITA", "GRE", 1, 1);
			world.Raid(1, 102, 90, "ITA", "GRE", 1, 1);
			b.N0 = world.Naval(2, 101, 11, "ENG", "ITA");
			b.N1 = world.Naval(2, 101, 20, "ENG", "ITA");
			b.N2 = world.Naval(2, 101, 29, "ENG", "ITA");
			b.M1 = world.Naval(2, 106, 12, "ENG", "ITA");
			b.M2 = world.Naval(2, 106, 21, "ENG", "ITA");
			b.M3 = world.Naval(2, 106, 30, "ENG", "ITA");
			world.Sunk(b.N0, "ITA", 11);
			world.Sunk(b.N1, "ENG", 20);
			world.Landing(70, 14);
			world.Landing(22, 35);
			b.N3 = world.Naval(2, 101, 40, "ENG", "ITA");
			for (int day = 100; day <= 490; day += 30)
			{
				int at = world.Naval(3, 103, day, "ITA", "ENG");
				b.Far = day == 100 ? at : b.Far;
				b.Late = day == 490 ? at : b.Late;
			}
			b.Pair1 = world.Naval(4, 101, 50, "GRE", "FRA");
			b.Pair2 = world.Naval(4, 101, 60, "GRE", "FRA");
		}
		if (sea && twoWars)
		{
			b.Joined = world.Naval(4, 103, 103, "GRE", "FRA");
			b.Far2 = world.Naval(4, 103, 120, "GRE", "FRA");
			b.Far3 = world.Naval(4, 103, 140, "GRE", "FRA");
			world.Sunk(b.Far, "FRA", 100);
			world.Sunk(b.Far2, "FRA", 120);
			world.Sunk(b.Far3, "FRA", 140);
		}
		return (world.Read(700), b);
	}

	[Fact]
	public void A_battle_at_sea_beside_an_islands_campaign_of_ten_battles_joins_it_and_is_in_no_campaign_at_sea()
	{
		(CGameState state, CScenario b) = Scenario();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		CWikiCampaign island = Assert.Single(r.Campaigns(1, out _));
		// The Northern Gulf on day 15: the island's ten battles begun by then. On day 5, with five, it did not.
		Assert.Equal(new[] { b.S4 }, island.SeaBattles);
		Assert.Same(island, r.CampaignOf(b.S4));
		Assert.DoesNotContain(r.CampaignsAtSea(1, out _), c => c.Battles.Contains(b.S4));
		Assert.Equal(Enumerable.Range(b.Island, 10).Select(n => b.Island + 2 * (n - b.Island)).ToArray(), island.Battles);
		Assert.Contains(b.S1, r.CampaignsAtSea(1, out _).Single().Battles);
	}

	[Fact]
	public void A_front_is_amphibious_only_from_a_landing_on_its_own_land()
	{
		(CGameState state, CScenario b) = Scenario();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		CWikiCampaign front = Assert.Single(r.Campaigns(2, out _));
		// The Gulf of Taranto touches the front, but before the landing on Italy's own land - France's Nice taken on day 14
		// is another land - none of its battles joined it; on day 40, after the landing of day 35, it did.
		Assert.Equal(new[] { b.N3 }, front.SeaBattles);
		var atSea = r.CampaignsAtSea(2, out _);
		Assert.Contains(atSea, c => c.Battles.SequenceEqual(new[] { b.N0, b.N1, b.N2 }));
	}

	[Fact]
	public void Battles_at_sea_chain_by_reach_and_time_and_a_campaign_at_sea_takes_none_a_year_after_it_opened()
	{
		(CGameState state, CScenario b) = Scenario();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		// War 1: the Northern Gulf, the Open Deep 680 km south and the Southern Gulf 320 km east of it, within days: one.
		Assert.Equal(new[] { b.S1, b.S2, b.S3 }, r.CampaignsAtSea(1, out int smaller).Single().Battles);
		// The Open Deep on day 100 opens its own, more than sixty days on; alone, it is not listed.
		Assert.Equal(1, smaller);
		// War 2: the Gulfs of Taranto and of Venice, 1,600 km apart, two.
		Assert.Equal(2, r.CampaignsAtSea(2, out _).Count);
		// War 3: the Far Sea every thirty days - the battle of day 490, 390 days after the first, opens a second.
		var engagements = r.EngagementsOfWar(3).Select(r.Eng).ToList();
		var grouped = CWikiSeaCampaignGrouping.Of(r, 3, new List<CWikiCampaignGrouping.CGroup>(), engagements);
		Assert.Equal(new[] { b.Far, b.Late }, grouped.AtSea.Select(g => g.Id).ToArray());
		Assert.Equal(13, grouped.AtSea[0].Battles.Count);
	}

	[Fact]
	public void Convoy_raids_are_counted_in_the_nearest_campaign_at_sea_and_never_open_or_extend_one()
	{
		(CGameState state, CScenario b) = Scenario();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		CWikiCampaign aegean = r.CampaignsAtSea(1, out _).Single();
		// The raid in the Southern Gulf on day 8 is the Aegean campaign's; the one in the Far Sea, 3,100 km off, is none's;
		// the one in the Open Deep on day 90 is none's, its battles over more than sixty days before.
		var raids = r.T("convoy_raid");
		Assert.Equal(new[] { 104 }, aegean.Raids.Select(row => raids[row, CWikiRecord.C(raids, "province")]).ToArray());
		Assert.Equal((0, 3), CWikiCampaignResult.ConvoyLost(r, aegean));
		// And the battle of day 100 in the Open Deep opened a group of its own, the raid ten days before notwithstanding.
		var grouped = CWikiSeaCampaignGrouping.Of(r, 1, CWikiCampaignGrouping.Of(r, 1, r.EngagementsOfWar(1).Select(r.Eng).Where(e => e.Kind == ECombatKind.Land).ToList()),
			r.EngagementsOfWar(1).Select(r.Eng).Where(e => e.Kind != ECombatKind.Land).ToList());
		Assert.Contains(grouped.AtSea, g => g.Id == b.S5 && g.Battles.Count == 1);
	}

	[Fact]
	public void A_campaign_at_sea_is_named_by_its_sea_region_else_its_coast_else_its_zone_two_alike_by_years_and_zone()
	{
		(CGameState state, _) = Scenario();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("Aegean Sea campaign", r.CampaignsAtSea(1, out _).Single().Display);
		Assert.Equal("Aegean Sea", r.CampaignsAtSea(1, out _).Single().Sea);
		// Off Italy's coast twice in 1939: told apart by the zone fought over most.
		Assert.Equal(new[] { "Naval campaign off Italy (1939, Gulf of Taranto)", "Naval campaign off Italy (1939, Gulf of Venice)" },
			r.CampaignsAtSea(2, out _).Select(c => c.Display).ToArray());
		// No region and no coast: the zone.
		Assert.Equal("Naval campaign in the Far Sea", r.CampaignsAtSea(3, out _).Single().Display);
	}

	[Fact]
	public void A_campaign_at_seas_result_is_the_warships_sunk_by_a_clear_margin()
	{
		(CGameState state, _) = Scenario();
		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(state, wiki.Words);
		// Greece lost three warships, Italy none: Italy's side won.
		CWikiCampaign aegean = r.CampaignsAtSea(1, out _).Single();
		CWikiCampaignResult.COutcome won = CWikiCampaignResult.Judge(r, aegean);
		Assert.Equal((EWikiCampaignResult.Sunk, 1, 3, 3, 0), (won.Kind, won.Winner, won.Fought, won.Gained1, won.Gained2));
		// One each: inconclusive.
		CWikiCampaignResult.COutcome even = CWikiCampaignResult.Judge(r, r.CampaignsAtSea(2, out _)[0]);
		Assert.Equal((EWikiCampaignResult.Inconclusive, 0, 2), (even.Kind, even.Winner, even.Fought));

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, aegean.Id.ToString()))!;
		Assert.StartsWith("Italian victory", Says(page.Infobox.Single(row => row.Label == "Result").Value!));
		Assert.Equal("Aegean Sea", Says(page.Infobox.Single(row => row.Label == "Location").Value!));
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Strength");
		Assert.Contains("was fought at sea", Says(page.Lead));
		Assert.EndsWith("It ended in an Italian victory, Italy having sunk three warships for none of its own.", Says(page.Lead));
		// Its losses in the infobox in figures, as an encyclopedia's infobox gives them.
		int band = page.Infobox.FindIndex(row => row.Band && row.Label == "Losses");
		Assert.Equal(("no warships sunk\nno convoy ships lost", "3 warships sunk\n3 convoy ships lost"), (Says(page.Infobox[band + 1].Left!), Says(page.Infobox[band + 1].Right!)));
		// And the convoy attacks counted in it, so called in its infobox and its lead.
		Assert.Equal("1", Says(page.Infobox.Single(row => row.Label == "Convoy attacks").Value!));
		Assert.Contains("It comprised three battles at sea, and one convoy attack is counted in it.", Says(page.Lead));
	}

	[Fact]
	public void A_campaigns_losses_are_headed_by_what_they_tell_men_alone_ships_alone_or_both()
	{
		(CGameState state, _) = Scenario();
		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(state, wiki.Words);
		string[] headings = { "Casualties and losses", "Casualties", "Losses" };
		string Heading(CWikiCampaign c) => wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, c.Id.ToString()))!.Infobox
			.Single(row => row.Band && headings.Contains(row.Label)).Label!;
		// At sea, with no division lost: its warships alone.
		Assert.Equal("Losses", Heading(r.CampaignsAtSea(1, out _).Single()));
		// The island's campaign on land, its battle at sea sinking no ship: its men alone.
		Assert.Equal("Casualties", Heading(r.Campaigns(1, out _).Single()));

		// A warship sunk in that battle at sea: men and ships.
		(CGameState sunk, _) = Scenario(sunkBeside: true);
		var island = new CWikiRecord(sunk, wiki.Words).Campaigns(1, out _).Single();
		CWikiPage page = wiki.Page(sunk, new CWikiAddress(EWikiKind.Campaign, island.Id.ToString()))!;
		int band = page.Infobox.FindIndex(row => row.Band && row.Label == "Casualties and losses");
		Assert.Equal("0 men\nno warships sunk", Says(page.Infobox[band + 1].Left!));
		// In figures, as an infobox gives them: "1 warship sunk", not "one".
		Assert.Equal("0 men\n1 warship sunk", Says(page.Infobox[band + 1].Right!));
	}

	[Fact]
	public void A_campaigns_sides_are_named_by_their_faction_where_every_country_of_one_was_in_it()
	{
		(CGameState state, _) = Scenario();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		long hour = Day(20);
		var italy = new List<string> { "ITA", "FRA" };
		var greece = new List<string> { "GRE" };
		// Neither in a faction: a coalition by its leader, a country alone by its name.
		var plain = new CWikiCampaignSides(r, italy, "ITA", greece, "GRE", hour);
		Assert.Equal(("Italy's side", "Italy and allies", "Italy and allies"), (plain.Text(1), plain.Label(1), plain.Noun(1)));
		Assert.Equal(("Greece", "Greece", "Greece"), (plain.Text(2), plain.Label(2), plain.Noun(2)));
		// Both in the Axis: "Axis", as the Result names the winner "Axis victory".
		state.Country(new CCountryTag("ITA"))!.Faction = "axis";
		state.Country(new CCountryTag("FRA"))!.Faction = "axis";
		var axis = new CWikiCampaignSides(r, italy, "ITA", greece, "GRE", hour);
		Assert.Equal(("The Axis' side", "the Axis' side", "Axis", "the Axis"), (Says(axis.Name(1, capital: true)), axis.Text(1), axis.Label(1), axis.Noun(1)));
		// A country of the other side in it too: neither named by it.
		state.Country(new CCountryTag("GRE"))!.Faction = "axis";
		var both = new CWikiCampaignSides(r, italy, "ITA", new List<string> { "GRE", "ENG" }, "GRE", hour);
		Assert.Equal(("Italy and allies", "Greece and allies"), (both.Label(1), both.Label(2)));
	}

	[Fact]
	public void A_campaign_at_sea_listed_as_a_quarter_of_its_wars_has_three_battles()
	{
		(CGameState state, _) = Scenario();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		// War 4's two battles are all its battles at sea, but two are no campaign.
		Assert.Empty(r.CampaignsAtSea(4, out int smaller));
		Assert.Equal(1, smaller);
		Assert.False(CWikiSeaCampaignGrouping.Listed(2, 2));
		Assert.True(CWikiSeaCampaignGrouping.Listed(3, 12));
		Assert.False(CWikiSeaCampaignGrouping.Listed(3, 13));
		Assert.True(CWikiSeaCampaignGrouping.Listed(10, 1_000));
	}

	[Fact]
	public void A_campaign_opened_by_a_battle_of_two_wars_has_an_address_of_its_own_and_counts_its_own_wars_fighting()
	{
		(CGameState state, CScenario b) = Scenario(twoWars: true);
		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(state, wiki.Words);
		// War 4's fight in the Far Sea on day 103 is an engagement of war 3's battle of day 100, and opens war 4's campaign
		// there: the battle's number is war 3's campaign's, so war 4's is told by its own engagement.
		Assert.Equal(b.Far, r.BattleOf(b.Joined));
		CWikiCampaign three = r.CampaignsAtSea(3, out _).Single(), four = r.CampaignsAtSea(4, out _).Single();
		Assert.Equal(new[] { b.Far, b.Far2, b.Far3 }, four.Battles);
		Assert.Equal((b.Far, b.Joined), (three.Id, four.Id));
		Assert.Same(three, r.Campaign(b.Far));
		Assert.Same(four, r.Campaign(b.Joined));
		// Each address opens its own campaign's page and list.
		Assert.Equal(three.Display, wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, b.Far.ToString()))!.Title);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, b.Joined.ToString()))!;
		Assert.Equal((new CWikiAddress(EWikiKind.Campaign, b.Joined.ToString()), four.Display), (page.Address, page.Title));
		Assert.Equal(new CWikiAddress(EWikiKind.Battles, $"campaign-{b.Joined}"), wiki.Page(state, new CWikiAddress(EWikiKind.Battles, $"campaign-{b.Joined}"))!.Address);

		// War 4's result counts the two French warships sunk in its own engagements, not the one sunk in war 3's engagement of
		// the battle they share: the same two in its result, its lead, its infobox, its casualties, its battles and its war's
		// page.
		CWikiCampaignResult.COutcome won = CWikiCampaignResult.Judge(r, four);
		Assert.Equal((EWikiCampaignResult.Sunk, 1, 2, 2, 0, 0), (won.Kind, won.Winner, won.Fought, won.Gained1, won.Gained2, won.Neither));
		Assert.Equal((0, 2), CWikiCampaignResult.ShipsLost(r, four, four.Battles));
		Assert.Equal("Judged by the warships sunk in its battles: of the two sunk, Greece sank two and France none. A side wins where it sank more than the other by a quarter of them, and by two at least; else the campaign is inconclusive. Convoy ships lost to convoy attacks are not counted.",
			page.Infobox.Single(row => row.Label == "Result").Value!.Single(x => x.Hint is not null).Hint);
		Assert.EndsWith("Greece having sunk two warships for none of its own.", Says(page.Lead));
		int band = page.Infobox.FindIndex(row => row.Band && row.Label == "Losses");
		Assert.Equal(("no warships sunk", "2 warships sunk"), (Says(page.Infobox[band + 1].Left!), Says(page.Infobox[band + 1].Right!)));
		CWikiTable battles = page.Sections.Single(s => s.Heading == "Battles").Blocks.Single().Table!;
		Assert.Equal(new[] { "0", "1", "1" }, battles.Rows.Select(row => Says(row.Cells[3])).ToArray());
		Assert.NotNull(page.Sections.Single(s => s.Heading == "Battles").Blocks.Single().Hint);
		CWikiTable atSea = wiki.Page(state, new CWikiAddress(EWikiKind.War, "4"))!.Sections.Single(s => s.Heading == "Campaigns").Blocks.Last(x => x.Table is not null).Table!;
		Assert.Equal("0–2", Says(atSea.Rows.Single().Cells[5]));

		// War 3's campaign sank none of either side's: said so - never "of the none sunk" - and the French warship sunk in its
		// battle, of a country on neither of its sides, told apart.
		CWikiPage far = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, three.Id.ToString()))!;
		Assert.Equal("Judged by the warships sunk in its battles, and no warship of either side was sunk in them. A side wins where it sank more than the other by a quarter of them, and by two at least; else the campaign is inconclusive. Convoy ships lost to convoy attacks are not counted. Besides, one warship was sunk of countries on neither side of the war, counted for neither.",
			far.Infobox.Single(row => row.Label == "Result").Value!.Single(x => x.Hint is not null).Hint);
		Assert.EndsWith("It ended inconclusively, with no warship of either side sunk.", Says(far.Lead));
	}

	[Fact]
	public void A_campaign_too_small_to_list_for_a_while_keeps_its_notes()
	{
		var world = new CWorld();
		var words = new CWikiWords(Localise);
		// Three battles on Greece's island: all the war's, a campaign listed by the quarter rule.
		int island = world.Land(1, 1, 1, "ITA", "GRE");
		world.Land(1, 2, 2, "ITA", "GRE");
		world.Land(1, 3, 3, "ITA", "GRE");
		CGameState state = world.Read(5);
		Assert.NotNull(new CWikiRecord(state, words).Campaign(island));
		state.Notes.Write($"wiki://campaign/{island}", "", "The island.", false, 1);
		state.Notes.Write($"wiki://battles/campaign-{island}", "", "Its battles.", false, 1);
		void Kept()
		{
			var r = new CWikiRecord(state, words);
			Assert.Equal(0, CWikiFormerCampaigns.MoveNotes(r));
			Assert.Equal("The island.", state.Notes.Get($"wiki://campaign/{island}")!.Text);
			Assert.Equal("Its battles.", state.Notes.Get($"wiki://battles/campaign-{island}")!.Text);
			Assert.Null(state.Notes.Get("wiki://war/1"));
		}
		Kept();

		// Ten on Italy's mainland: three of thirteen are under a quarter, and it is not listed - but it may yet be.
		for (int day = 4; day <= 13; day++)
		{
			world.Land(1, 16 + day, day, "ITA", "GRE");
		}
		state = world.Read(15);
		var r = new CWikiRecord(state, words);
		Assert.Null(r.Campaign(island));
		Assert.True(r.MayYetBeListed(island));
		Kept();

		// Seven more on the island: ten, listed again, its notes on it throughout.
		for (int day = 16; day <= 22; day++)
		{
			world.Land(1, day - 12, day, "ITA", "GRE");
		}
		state = world.Read(25);
		Assert.Equal(10, new CWikiRecord(state, words).Campaign(island)!.Battles.Count);
		Kept();
	}

	[Fact]
	public void No_campaign_on_land_changes_for_the_battles_at_sea()
	{
		(CGameState withSea, _) = Scenario();
		(CGameState without, _) = Scenario(sea: false);
		var words = new CWikiWords(Localise);
		var a = new CWikiRecord(withSea, words);
		var b = new CWikiRecord(without, words);
		foreach (int war in new[] { 1, 2 })
		{
			List<CWikiCampaign> seen = a.Campaigns(war, out int smallerA), before = b.Campaigns(war, out int smallerB);
			Assert.Equal(smallerB, smallerA);
			Assert.Equal(before.Select(c => (c.Id, c.Display, c.Land, c.Continent, c.First, c.Second, c.Engagements.Count, string.Join(",", c.Battles))),
				seen.Select(c => (c.Id, c.Display, c.Land, c.Continent, c.First, c.Second, c.Engagements.Count, string.Join(",", c.Battles))));
			for (int i = 0; i < seen.Count; i++)
			{
				Assert.Equal(CWikiCampaignResult.Judge(b, before[i]), CWikiCampaignResult.Judge(a, seen[i]));
				Assert.Equal(b.CampaignDates(before[i]), a.CampaignDates(seen[i]));
			}
		}
	}

	[Fact]
	public void The_pages_name_a_battle_at_seas_campaign_and_a_campaign_on_land_lists_its_battles_at_sea_apart()
	{
		(CGameState state, CScenario b) = Scenario();
		var wiki = new CWiki(Localise);
		// The battle at sea of the island's campaign is part of it.
		CWikiPage battle = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, b.S4.ToString()))!;
		Assert.Equal("Part of the Greek campaign of the ITA on GRE", Says(battle.Infobox[0].Left!));
		// The campaign's page counts it apart, lists it under its own heading, and its box splits land and sea.
		var r = new CWikiRecord(state, wiki.Words);
		CWikiPage land = wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, r.Campaigns(1, out _).Single().Id.ToString()))!;
		Assert.Equal("1", Says(land.Infobox.Single(row => row.Label == "Battles at sea").Value!));
		Assert.Equal("10", Says(land.Infobox.Single(row => row.Label == "Battles").Value!));
		Assert.Contains(land.Sections, s => s.Heading == "Naval battles");
		CWikiTable box = land.Footer.First(f => f.Fold is not null).Fold!.Blocks.Single().Table!;
		Assert.Equal(new[] { "Land", "Naval", "War" }, box.Rows.Select(row => Says(row.Cells[0])).ToArray());
		// The war's page lists its campaigns at sea under their own heading.
		CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiSection campaigns = war.Sections.Single(s => s.Heading == "Campaigns");
		Assert.Contains(campaigns.Blocks, block => block.Subheading == "At sea");
	}

	[Fact]
	public void The_grouping_at_sea_is_the_same_on_the_record_cut_at_any_hour()
	{
		// The scenario, and a year of battles at sea at zones drawn at random in wars 1 and 2, and on land beside them.
		var world = new CWorld();
		var random = new Random(11);
		int[] zones = { 100, 101, 102, 104, 106 };
		var lastAt = new Dictionary<int, int>();
		for (int day = 0; day < 400; day += random.Next(1, 4))
		{
			int war = random.Next(1, 3);
			world.Land(war, war == 1 ? 1 + random.Next(10) : 20 + random.Next(10), day, war == 1 ? "ITA" : "ENG", war == 1 ? "GRE" : "ITA");
			int zone = zones[random.Next(zones.Length)];
			world.Naval(war, zone, day, war == 1 ? "ITA" : "ENG", war == 1 ? "GRE" : "ITA");
			if (random.Next(20) == 0)
			{
				world.Landing(20 + random.Next(10), day);
			}
		}
		CGameState state = world.Read(420);
		var words = new CWikiWords(Localise);

		// Each battle in each war: two wars' fights in one zone within a week are one battle, its engagements of each war
		// grouped in that war's.
		Dictionary<(int War, int Battle), string> Placed(CWikiRecord r)
		{
			var of = new Dictionary<(int War, int Battle), string>();
			foreach (int war in new[] { 1, 2 })
			{
				var engagements = r.EngagementsOfWar(war).Select(r.Eng).ToList();
				var land = CWikiCampaignGrouping.Of(r, war, engagements.Where(e => e.Kind == ECombatKind.Land).ToList());
				var grouped = CWikiSeaCampaignGrouping.Of(r, war, land, engagements.Where(e => CWikiSeaCampaignGrouping.IsAtSea(e.Kind)).ToList());
				foreach ((int id, List<int> battles) in grouped.Joined)
				{
					battles.ForEach(battle => of[(war, battle)] = $"land {id}");
				}
				foreach (CWikiSeaCampaignGrouping.CSeaGroup g in grouped.AtSea)
				{
					g.Battles.ForEach(battle => of[(war, battle)] = $"sea {g.Id}");
				}
			}
			return of;
		}
		Dictionary<(int War, int Battle), string> whole = Placed(new CWikiRecord(state, words));
		Assert.Contains(whole.Values, v => v.StartsWith("land", StringComparison.Ordinal));
		Assert.True(whole.Values.Distinct().Count() >= 4);
		int compared = 0;
		for (int cut = 20; cut < 400; cut += 37)
		{
			foreach (((int War, int Battle) battle, string placed) in Placed(new CWikiRecord(state, words, Day(cut, 0))))
			{
				Assert.Equal(whole[battle], placed);
				compared++;
			}
		}
		Assert.True(compared > 300);
	}
}
